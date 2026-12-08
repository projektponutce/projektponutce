using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Networking;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Text;
using System.IO;
using UnityEngine.TextCore.LowLevel;

public partial class MusicPlayer
{
    // =========================================================================
    // DEKORACJE ŚWIĄTECZNE (LAMPKI, ŚNIEG, SPADAJĄCA GWIAZDA)
    // =========================================================================

    private bool IsChristmasPlaylist(string playlistName)
    {
        if (!enableChristmasDecorations || string.IsNullOrWhiteSpace(playlistName))
            return false;

        string norm = NormalizeForComparison(playlistName);
        return norm.Contains("swiateczn") ||
               norm.Contains("christmas") ||
               norm.Contains("xmas") ||
               norm.Contains("koled") ||
               norm.Contains("zimow") ||
               norm.Contains("mikolaj") ||
               norm.Contains("santa");
    }

    private void UpdateChristmasThemeState(bool instant)
    {
        bool active = IsChristmasPlaylist(targetPlaylistName);
        christmasDecorTargetAlpha = active ? 1f : 0f;

        if (active && !won && !lost)
        {
            targetAmbientColor = new Color(0.92f, 0.34f, 0.38f, 1f);
        }

        if (christmasDecorCanvasGroup != null && instant)
        {
            christmasDecorCanvasGroup.alpha = christmasDecorTargetAlpha;
        }
    }

    private Sprite CreateFairyWireSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color clear = new Color(1f, 1f, 1f, 0f);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                tex.SetPixel(x, y, clear);

        for (int x = 0; x < width; x++)
        {
            float t = (float)x / (width - 1);
            float dropY = 6f + Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f)) * 22f;
            float centerY = (height - 1) - dropY;

            int yMin = Mathf.Max(0, Mathf.FloorToInt(centerY - 2f));
            int yMax = Mathf.Min(height - 1, Mathf.CeilToInt(centerY + 2f));

            for (int y = yMin; y <= yMax; y++)
            {
                float dist = Mathf.Abs(y - centerY);
                float alpha = Mathf.Clamp01(1.1f - dist * 0.75f) * 0.24f;
                tex.SetPixel(x, y, new Color(0.75f, 0.80f, 0.92f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreateShootingStarSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float headX = width * 0.88f;
        float midY = height * 0.5f;

        for (int y = 0; y < height; y++)
        {
            float dy = Mathf.Abs((y + 0.5f) - midY) / (height * 0.5f);
            float verticalFalloff = Mathf.Pow(Mathf.Clamp01(1f - dy), 2.2f);

            for (int x = 0; x < width; x++)
            {
                float px = x + 0.5f;
                float horizontalAlpha;

                if (px <= headX)
                {
                    float t = px / headX;
                    horizontalAlpha = Mathf.Pow(t, 2.6f);
                }
                else
                {
                    float t = 1f - (px - headX) / (width - headX);
                    horizontalAlpha = Mathf.Pow(Mathf.Clamp01(t), 1.6f);
                }

                float headBoost = Mathf.Exp(-Mathf.Pow((px - headX) / 5.5f, 2f)) * 0.45f;
                float alpha = Mathf.Clamp01(horizontalAlpha * verticalFalloff + headBoost * verticalFalloff);
                tex.SetPixel(x, y, new Color(1f, 0.98f, 0.92f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }

    private void BuildChristmasDecorations(Canvas rootCanvas)
    {
        if (rootCanvas == null || christmasDecorRootRt != null) return;

        GameObject rootObj = new GameObject("ChristmasDecorationsLayer", typeof(RectTransform), typeof(CanvasGroup));
        rootObj.transform.SetParent(rootCanvas.transform, false);

        if (backgroundImage != null && backgroundImage.parent == rootCanvas.transform)
        {
            rootObj.transform.SetSiblingIndex(backgroundImage.GetSiblingIndex() + 1);
        }
        else
        {
            rootObj.transform.SetAsFirstSibling();
        }

        christmasDecorRootRt = rootObj.GetComponent<RectTransform>();
        christmasDecorRootRt.anchorMin = Vector2.zero;
        christmasDecorRootRt.anchorMax = Vector2.one;
        christmasDecorRootRt.offsetMin = Vector2.zero;
        christmasDecorRootRt.offsetMax = Vector2.zero;

        christmasDecorCanvasGroup = rootObj.GetComponent<CanvasGroup>();
        christmasDecorCanvasGroup.alpha = 0f;
        christmasDecorCanvasGroup.blocksRaycasts = false;
        christmasDecorCanvasGroup.interactable = false;

        // 1. Padający śnieg (2 warstwy głębi)
        snowflakes.Clear();
        GameObject snowLayer = new GameObject("SnowLayer", typeof(RectTransform));
        snowLayer.transform.SetParent(christmasDecorRootRt, false);
        RectTransform snowLayerRt = snowLayer.GetComponent<RectTransform>();
        snowLayerRt.anchorMin = Vector2.zero;
        snowLayerRt.anchorMax = Vector2.one;
        snowLayerRt.offsetMin = Vector2.zero;
        snowLayerRt.offsetMax = Vector2.zero;

        int totalFlakes = 52;
        for (int i = 0; i < totalFlakes; i++)
        {
            bool isSoftForeground = i >= 36;
            GameObject flakeObj = new GameObject($"Snowflake_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            flakeObj.transform.SetParent(snowLayerRt, false);

            RectTransform fRt = flakeObj.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.5f, 0.5f);
            fRt.anchorMax = new Vector2(0.5f, 0.5f);
            float size = isSoftForeground ? Random.Range(8.5f, 13.5f) : Random.Range(3.5f, 6.2f);
            fRt.sizeDelta = new Vector2(size, size);

            float startX = Random.Range(-1050f, 1050f);
            float startY = Random.Range(-580f, 580f);
            fRt.anchoredPosition = new Vector2(startX, startY);

            Image fImg = flakeObj.GetComponent<Image>();
            fImg.sprite = isSoftForeground ? radialGlowSprite : circleFillSprite;
            float alpha = isSoftForeground ? Random.Range(0.14f, 0.26f) : Random.Range(0.26f, 0.48f);
            fImg.color = new Color(0.92f, 0.96f, 1.00f, alpha);
            fImg.raycastTarget = false;

            snowflakes.Add(new SnowflakeParticle
            {
                rt = fRt,
                img = fImg,
                x = startX,
                y = startY,
                fallSpeed = isSoftForeground ? Random.Range(52f, 78f) : Random.Range(28f, 50f),
                swayAmp = Random.Range(14f, 34f),
                swayFreq = Random.Range(0.6f, 1.35f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                baseAlpha = alpha
            });
        }

        // 2. Spadająca gwiazda
        GameObject starObj = new GameObject("ShootingStar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        starObj.transform.SetParent(christmasDecorRootRt, false);
        shootingStarRt = starObj.GetComponent<RectTransform>();
        shootingStarRt.anchorMin = new Vector2(0.5f, 0.5f);
        shootingStarRt.anchorMax = new Vector2(0.5f, 0.5f);
        shootingStarRt.sizeDelta = new Vector2(170f, 18f);

        shootingStarImg = starObj.GetComponent<Image>();
        shootingStarImg.sprite = shootingStarSprite;
        shootingStarImg.color = new Color(1f, 0.98f, 0.90f, 0f);
        shootingStarImg.raycastTarget = false;
        shootingStarTimer = Random.Range(2.5f, 6.0f);

        // 3. Lampki choinkowe przy górnej krawędzi ekranu
        fairyBulbs.Clear();
        GameObject lightsRoot = new GameObject("FairyLightsTopBar", typeof(RectTransform));
        lightsRoot.transform.SetParent(christmasDecorRootRt, false);
        RectTransform lightsRt = lightsRoot.GetComponent<RectTransform>();
        lightsRt.anchorMin = new Vector2(0f, 1f);
        lightsRt.anchorMax = new Vector2(1f, 1f);
        lightsRt.pivot = new Vector2(0.5f, 1f);
        lightsRt.anchoredPosition = Vector2.zero;
        lightsRt.sizeDelta = new Vector2(0f, 52f);

        GameObject wireObj = new GameObject("FairyWire", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        wireObj.transform.SetParent(lightsRt, false);
        RectTransform wireRt = wireObj.GetComponent<RectTransform>();
        wireRt.anchorMin = Vector2.zero;
        wireRt.anchorMax = Vector2.one;
        wireRt.offsetMin = Vector2.zero;
        wireRt.offsetMax = Vector2.zero;

        Image wireImg = wireObj.GetComponent<Image>();
        wireImg.sprite = fairyWireSprite;
        wireImg.type = Image.Type.Simple;
        wireImg.color = Color.white;
        wireImg.raycastTarget = false;

        Color[] festivePalette = new Color[]
        {
            new Color(1.00f, 0.84f, 0.42f, 1f),
            new Color(1.00f, 0.38f, 0.46f, 1f),
            new Color(0.30f, 0.92f, 0.62f, 1f),
            new Color(0.42f, 0.82f, 1.00f, 1f),
            new Color(0.98f, 0.93f, 1.00f, 1f)
        };

        int bulbCount = 30;
        for (int i = 0; i < bulbCount; i++)
        {
            float t = Mathf.Lerp(0.02f, 0.98f, (float)i / (bulbCount - 1));
            float dropY = 6f + Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f)) * 22f;
            Color bulbCol = festivePalette[i % festivePalette.Length];

            GameObject bulbHolder = new GameObject($"FairyBulb_{i}", typeof(RectTransform));
            bulbHolder.transform.SetParent(lightsRt, false);
            RectTransform bRt = bulbHolder.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(t, 1f);
            bRt.anchorMax = new Vector2(t, 1f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.anchoredPosition = new Vector2(0f, -dropY);
            bRt.sizeDelta = new Vector2(28f, 28f);

            GameObject haloObj = new GameObject("Halo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            haloObj.transform.SetParent(bRt, false);
            RectTransform hRt = haloObj.GetComponent<RectTransform>();
            hRt.anchorMin = Vector2.zero;
            hRt.anchorMax = Vector2.one;
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;

            Image haloImg = haloObj.GetComponent<Image>();
            haloImg.sprite = radialGlowSprite;
            haloImg.color = new Color(bulbCol.r, bulbCol.g, bulbCol.b, 0.42f);
            haloImg.raycastTarget = false;

            GameObject coreObj = new GameObject("Core", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            coreObj.transform.SetParent(bRt, false);
            RectTransform cRt = coreObj.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(6.5f, 6.5f);

            Image coreImg = coreObj.GetComponent<Image>();
            coreImg.sprite = circleFillSprite;
            coreImg.color = Color.Lerp(bulbCol, Color.white, 0.35f);
            coreImg.raycastTarget = false;

            fairyBulbs.Add(new FairyLightBulb
            {
                coreImg = coreImg,
                haloImg = haloImg,
                baseColor = bulbCol,
                phase = i * 0.72f + Random.Range(0f, 1.2f),
                speed = Random.Range(1.8f, 3.1f)
            });
        }
    }

    private void UpdateChristmasDecorations()
    {
        if (christmasDecorCanvasGroup == null) return;

        float currentAlpha = christmasDecorCanvasGroup.alpha;
        if (!Mathf.Approximately(currentAlpha, christmasDecorTargetAlpha))
        {
            currentAlpha = Mathf.MoveTowards(currentAlpha, christmasDecorTargetAlpha, Time.deltaTime * 1.6f);
            christmasDecorCanvasGroup.alpha = currentAlpha;
        }

        if (currentAlpha <= 0.005f) return;

        for (int i = 0; i < fairyBulbs.Count; i++)
        {
            FairyLightBulb b = fairyBulbs[i];
            if (b.coreImg == null || b.haloImg == null) continue;

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * b.speed + b.phase);
            float haloAlpha = Mathf.Lerp(0.16f, 0.52f, wave);
            float coreAlpha = Mathf.Lerp(0.55f, 1.00f, wave);
            float haloScale = Mathf.Lerp(0.82f, 1.18f, wave);

            b.haloImg.color = new Color(b.baseColor.r, b.baseColor.g, b.baseColor.b, haloAlpha);
            b.haloImg.rectTransform.localScale = new Vector3(haloScale, haloScale, 1f);

            Color c = Color.Lerp(b.baseColor, Color.white, 0.25f + wave * 0.25f);
            c.a = coreAlpha;
            b.coreImg.color = c;
        }

        for (int i = 0; i < snowflakes.Count; i++)
        {
            SnowflakeParticle f = snowflakes[i];
            if (f.rt == null) continue;

            f.y -= f.fallSpeed * Time.deltaTime;
            if (f.y < -590f)
            {
                f.y = 590f;
                f.x = Random.Range(-1050f, 1050f);
            }

            float swayOffset = Mathf.Sin(Time.time * f.swayFreq + f.phase) * f.swayAmp;
            f.rt.anchoredPosition = new Vector2(f.x + swayOffset, f.y);
        }

        if (shootingStarRt != null && shootingStarImg != null)
        {
            if (!isShootingStarActive)
            {
                shootingStarTimer -= Time.deltaTime;
                if (shootingStarTimer <= 0f)
                {
                    isShootingStarActive = true;
                    shootingStarElapsed = 0f;
                    shootingStarDuration = Random.Range(0.85f, 1.15f);

                    bool leftToRight = Random.value > 0.35f;
                    float startX = leftToRight ? Random.Range(-780f, 120f) : Random.Range(-120f, 780f);
                    float startY = Random.Range(250f, 470f);
                    shootingStarStartPos = new Vector2(startX, startY);

                    float dirX = leftToRight ? Random.Range(620f, 820f) : Random.Range(-820f, -620f);
                    float dirY = Random.Range(-290f, -190f);
                    shootingStarVelocity = new Vector2(dirX, dirY);

                    float angle = Mathf.Atan2(dirY, dirX) * Mathf.Rad2Deg;
                    shootingStarRt.localRotation = Quaternion.Euler(0f, 0f, angle);
                    shootingStarRt.anchoredPosition = shootingStarStartPos;
                }
            }
            else
            {
                shootingStarElapsed += Time.deltaTime;
                float k = Mathf.Clamp01(shootingStarElapsed / shootingStarDuration);

                shootingStarRt.anchoredPosition = shootingStarStartPos + shootingStarVelocity * shootingStarElapsed;

                float fadeIn = Mathf.Clamp01(k / 0.22f);
                float fadeOut = Mathf.Clamp01((1f - k) / 0.38f);
                float starAlpha = fadeIn * fadeOut * 0.85f;

                shootingStarImg.color = new Color(1f, 0.98f, 0.90f, starAlpha);

                if (k >= 1f)
                {
                    isShootingStarActive = false;
                    shootingStarImg.color = new Color(1f, 0.98f, 0.90f, 0f);
                    shootingStarTimer = Random.Range(7f, 14f);
                }
            }
        }
    }
}
