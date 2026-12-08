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
    // PASEK POSTĘPU Z GRADIENTEM I OPISAMI CZASU POD BELKĄ
    // =========================================================================

    private void BuildPerfectProgressBar(Canvas rootCanvas, Vector2 barCanvasPos)
    {
        if ((playbackBar == null && unlockedBar == null) || rootCanvas == null) return;

        Slider refSlider = playbackBar != null ? playbackBar : unlockedBar;
        RectTransform refRt = refSlider.GetComponent<RectTransform>();

        if (playbackBar != null)
        {
            foreach (Graphic g in playbackBar.GetComponentsInChildren<Graphic>(true))
                g.enabled = false;
        }
        if (unlockedBar != null)
        {
            foreach (Graphic g in unlockedBar.GetComponentsInChildren<Graphic>(true))
                g.enabled = false;
        }

        if (customBarContainer != null) Destroy(customBarContainer.gameObject);
        barStageMarkers.Clear();
        barStageLabels.Clear();
        barSegmentUnlockedImgs.Clear();
        barSegmentPlaybackFillImgs.Clear();
        barSegmentBorderImgs.Clear();
        barSegmentStartNorms.Clear();
        barSegmentWidthNorms.Clear();

        GameObject containerObj = new GameObject("CustomProgressBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        containerObj.transform.SetParent(rootCanvas.transform, false);

        customBarContainer = containerObj.GetComponent<RectTransform>();
        customBarContainer.anchorMin = new Vector2(0.5f, 0.5f);
        customBarContainer.anchorMax = new Vector2(0.5f, 0.5f);
        customBarContainer.pivot = new Vector2(0.5f, 0.5f);

        RectTransform canvasRt = rootCanvas.GetComponent<RectTransform>();
        float canvasWidth = canvasRt != null ? canvasRt.rect.width : 1280f;
        float requestedWidth = refRt != null ? refRt.rect.width : 590f;
        float barWidth = Mathf.Min(Mathf.Max(requestedWidth, 590f), Mathf.Max(320f, canvasWidth - 96f));
        const float containerHeight = 36f;
        const float barHeight = 10f;
        float capsulePpu = 64f / barHeight;

        customBarContainer.sizeDelta = new Vector2(barWidth, containerHeight);
        customBarContainer.anchoredPosition = new Vector2(0f, barCanvasPos.y);
        customBarContainer.localScale = Vector3.one;

        Image transparentBg = containerObj.GetComponent<Image>();
        transparentBg.color = Color.clear;
        transparentBg.raycastTarget = false;

        // 1. Pasek z 5 fizycznie rozdzielonymi segmentami (przerwy między etapami)
        segmentedBarGroupObj = new GameObject("SegmentedProgressGroup", typeof(RectTransform));
        segmentedBarGroupObj.transform.SetParent(customBarContainer, false);
        RectTransform segGroupRt = segmentedBarGroupObj.GetComponent<RectTransform>();
        segGroupRt.anchorMin = new Vector2(0f, 1f);
        segGroupRt.anchorMax = new Vector2(1f, 1f);
        segGroupRt.pivot = new Vector2(0.5f, 1f);
        segGroupRt.anchoredPosition = new Vector2(0f, -3f);
        segGroupRt.sizeDelta = new Vector2(0f, barHeight);

        int segCount = playTimes.Length;
        const float gapPx = 6f;
        float totalGaps = gapPx * Mathf.Max(0, segCount - 1);
        float usableWidth = Mathf.Max(120f, barWidth - totalGaps);

        // Stopniowane wagi szerokości — każdy segment jest czytelny i mieści podpis
        float[] weights = new float[segCount];
        float weightSum = 0f;
        for (int i = 0; i < segCount; i++)
        {
            float t = segCount > 1 ? (float)i / (segCount - 1) : 0f;
            weights[i] = Mathf.Lerp(0.66f, 1.44f, t);
            weightSum += weights[i];
        }

        float cursorX = 0f;
        for (int i = 0; i < segCount; i++)
        {
            float segW = (weights[i] / weightSum) * usableWidth;
            float segStartNorm = Mathf.Clamp01(cursorX / barWidth);
            float segWidthNorm = Mathf.Clamp01(segW / barWidth);
            float segCenterNorm = Mathf.Clamp01((cursorX + segW * 0.5f) / barWidth);

            barSegmentStartNorms.Add(segStartNorm);
            barSegmentWidthNorms.Add(segWidthNorm);

            // Tło segmentu (gładka kapsuła)
            GameObject segObj = new GameObject($"ProgressSegment_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            segObj.transform.SetParent(segGroupRt, false);
            RectTransform segRt = segObj.GetComponent<RectTransform>();
            segRt.anchorMin = new Vector2(0f, 0.5f);
            segRt.anchorMax = new Vector2(0f, 0.5f);
            segRt.pivot = new Vector2(0f, 0.5f);
            segRt.anchoredPosition = new Vector2(cursorX, 0f);
            segRt.sizeDelta = new Vector2(segW, barHeight);

            Image segBgImg = segObj.GetComponent<Image>();
            segBgImg.sprite = capsuleFillSprite;
            segBgImg.type = Image.Type.Sliced;
            segBgImg.pixelsPerUnitMultiplier = capsulePpu;
            segBgImg.color = new Color(0.085f, 0.098f, 0.148f, 0.96f);
            segBgImg.raycastTarget = false;

            // Maska kształtu kapsuły (zaokrągla również lewy/prawy koniec wypełnienia)
            GameObject maskObj = new GameObject("CapsuleMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            maskObj.transform.SetParent(segRt, false);
            RectTransform maskRt = maskObj.GetComponent<RectTransform>();
            maskRt.anchorMin = Vector2.zero;
            maskRt.anchorMax = Vector2.one;
            maskRt.offsetMin = Vector2.zero;
            maskRt.offsetMax = Vector2.zero;

            Image maskImg = maskObj.GetComponent<Image>();
            maskImg.sprite = capsuleFillSprite;
            maskImg.type = Image.Type.Sliced;
            maskImg.pixelsPerUnitMultiplier = capsulePpu;
            maskImg.color = Color.white;
            maskImg.raycastTarget = false;

            Mask capsuleMask = maskObj.GetComponent<Mask>();
            capsuleMask.showMaskGraphic = false;

            // Poświata odblokowanego etapu
            GameObject unlockedSegObj = new GameObject("UnlockedTint", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            unlockedSegObj.transform.SetParent(maskRt, false);
            RectTransform uSegRt = unlockedSegObj.GetComponent<RectTransform>();
            uSegRt.anchorMin = Vector2.zero;
            uSegRt.anchorMax = Vector2.one;
            uSegRt.offsetMin = Vector2.zero;
            uSegRt.offsetMax = Vector2.zero;

            Image uSegImg = unlockedSegObj.GetComponent<Image>();
            uSegImg.sprite = capsuleFillSprite;
            uSegImg.type = Image.Type.Sliced;
            uSegImg.pixelsPerUnitMultiplier = capsulePpu;
            Color gradSample = SampleProgressGradientColor(segCenterNorm);
            uSegImg.color = new Color(gradSample.r, gradSample.g, gradSample.b, 0f);
            uSegImg.raycastTarget = false;
            barSegmentUnlockedImgs.Add(uSegImg);

            // Aktywne wypełnienie odtwarzania z ciągłym gradientem
            GameObject fillSegObj = new GameObject("PlaybackFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            fillSegObj.transform.SetParent(maskRt, false);
            RectTransform fSegRt = fillSegObj.GetComponent<RectTransform>();
            fSegRt.anchorMin = Vector2.zero;
            fSegRt.anchorMax = new Vector2(0f, 1f);
            fSegRt.offsetMin = Vector2.zero;
            fSegRt.offsetMax = Vector2.zero;

            RawImage fSegRaw = fillSegObj.GetComponent<RawImage>();
            if (vibrantBarGradientSprite != null) fSegRaw.texture = vibrantBarGradientSprite.texture;
            fSegRaw.uvRect = new Rect(segStartNorm, 0f, 0f, 1f);
            fSegRaw.color = Color.white;
            fSegRaw.raycastTarget = false;
            barSegmentPlaybackFillImgs.Add(fSegRaw);

            // Cienka obwódka kapsuły na wierzchu
            GameObject borderObj = new GameObject("SegmentBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            borderObj.transform.SetParent(segRt, false);
            RectTransform bRt = borderObj.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;

            Image bImg = borderObj.GetComponent<Image>();
            bImg.sprite = capsuleBorderSprite;
            bImg.type = Image.Type.Sliced;
            bImg.pixelsPerUnitMultiplier = capsulePpu;
            bImg.color = new Color(1f, 1f, 1f, 0.09f);
            bImg.raycastTarget = false;
            barSegmentBorderImgs.Add(bImg);

            // Etykieta sekund wyśrodkowana dokładnie pod segmentem
            GameObject lblObj = new GameObject($"StageTimeLabel_{i}", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(customBarContainer, false);

            RectTransform lblRt = lblObj.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(segCenterNorm, 0f);
            lblRt.anchorMax = new Vector2(segCenterNorm, 0f);
            lblRt.pivot = new Vector2(0.5f, 0f);
            lblRt.anchoredPosition = new Vector2(0f, 1f);
            lblRt.sizeDelta = new Vector2(segW, 14f);

            TextMeshProUGUI lblTmp = lblObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) lblTmp.font = runtimeCrispFont;
            lblTmp.text = $"{playTimes[i]:0.#}s";
            lblTmp.fontSize = 10.5f;
            lblTmp.fontStyle = FontStyles.Normal;
            lblTmp.color = new Color(0.54f, 0.58f, 0.68f, 0.84f);
            lblTmp.alignment = TextAlignmentOptions.Center;
            lblTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            lblTmp.textWrappingMode = TextWrappingModes.NoWrap;
            lblTmp.overflowMode = TextOverflowModes.Overflow;
            lblTmp.raycastTarget = false;
            SharpenSingleTMP(lblTmp);

            barStageMarkers.Add(lblObj);
            barStageLabels.Add(lblTmp);

            cursorX += segW + gapPx;
        }

        // 2. Ciągły gładki pasek dla pełnego odsłuchu 30s po zakończeniu rundy
        continuousBarTrackObj = new GameObject("ContinuousFullRoundTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        continuousBarTrackObj.transform.SetParent(customBarContainer, false);
        RectTransform cTrackRt = continuousBarTrackObj.GetComponent<RectTransform>();
        cTrackRt.anchorMin = new Vector2(0f, 1f);
        cTrackRt.anchorMax = new Vector2(1f, 1f);
        cTrackRt.pivot = new Vector2(0.5f, 1f);
        cTrackRt.anchoredPosition = new Vector2(0f, -3f);
        cTrackRt.sizeDelta = new Vector2(0f, barHeight);

        Image cTrackImg = continuousBarTrackObj.GetComponent<Image>();
        cTrackImg.sprite = capsuleFillSprite;
        cTrackImg.type = Image.Type.Sliced;
        cTrackImg.pixelsPerUnitMultiplier = capsulePpu;
        cTrackImg.color = new Color(0.085f, 0.098f, 0.148f, 0.96f);
        cTrackImg.raycastTarget = false;

        GameObject cMaskObj = new GameObject("ContinuousCapsuleMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
        cMaskObj.transform.SetParent(cTrackRt, false);
        RectTransform cMaskRt = cMaskObj.GetComponent<RectTransform>();
        cMaskRt.anchorMin = Vector2.zero;
        cMaskRt.anchorMax = Vector2.one;
        cMaskRt.offsetMin = Vector2.zero;
        cMaskRt.offsetMax = Vector2.zero;

        Image cMaskImg = cMaskObj.GetComponent<Image>();
        cMaskImg.sprite = capsuleFillSprite;
        cMaskImg.type = Image.Type.Sliced;
        cMaskImg.pixelsPerUnitMultiplier = capsulePpu;
        cMaskImg.color = Color.white;
        cMaskImg.raycastTarget = false;
        cMaskObj.GetComponent<Mask>().showMaskGraphic = false;

        GameObject unlockedFillObj = new GameObject("UnlockedFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        unlockedFillObj.transform.SetParent(cMaskRt, false);
        RectTransform uFillRt = unlockedFillObj.GetComponent<RectTransform>();
        uFillRt.anchorMin = Vector2.zero;
        uFillRt.anchorMax = Vector2.one;
        uFillRt.offsetMin = Vector2.zero;
        uFillRt.offsetMax = Vector2.zero;

        customUnlockedFillImg = unlockedFillObj.GetComponent<Image>();
        customUnlockedFillImg.sprite = vibrantBarGradientSprite;
        customUnlockedFillImg.type = Image.Type.Filled;
        customUnlockedFillImg.fillMethod = Image.FillMethod.Horizontal;
        customUnlockedFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        customUnlockedFillImg.fillAmount = 0f;
        customUnlockedFillImg.color = new Color(1f, 1f, 1f, 0.22f);
        customUnlockedFillImg.raycastTarget = false;

        GameObject playFillObj = new GameObject("PlaybackFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        playFillObj.transform.SetParent(cMaskRt, false);
        RectTransform pFillRt = playFillObj.GetComponent<RectTransform>();
        pFillRt.anchorMin = Vector2.zero;
        pFillRt.anchorMax = Vector2.one;
        pFillRt.offsetMin = Vector2.zero;
        pFillRt.offsetMax = Vector2.zero;

        customPlaybackFillImg = playFillObj.GetComponent<Image>();
        customPlaybackFillImg.sprite = vibrantBarGradientSprite;
        customPlaybackFillImg.type = Image.Type.Filled;
        customPlaybackFillImg.fillMethod = Image.FillMethod.Horizontal;
        customPlaybackFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        customPlaybackFillImg.fillAmount = 0f;
        customPlaybackFillImg.color = Color.white;
        customPlaybackFillImg.raycastTarget = false;

        GameObject cBorderObj = new GameObject("ContinuousBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cBorderObj.transform.SetParent(cTrackRt, false);
        RectTransform cbRt = cBorderObj.GetComponent<RectTransform>();
        cbRt.anchorMin = Vector2.zero;
        cbRt.anchorMax = Vector2.one;
        cbRt.offsetMin = Vector2.zero;
        cbRt.offsetMax = Vector2.zero;

        Image cbImg = cBorderObj.GetComponent<Image>();
        cbImg.sprite = capsuleBorderSprite;
        cbImg.type = Image.Type.Sliced;
        cbImg.pixelsPerUnitMultiplier = capsulePpu;
        cbImg.color = new Color(1f, 1f, 1f, 0.10f);
        cbImg.raycastTarget = false;

        continuousBarTrackObj.SetActive(false);
        barSegmentsModeActive = true;
    }

    private Color SampleProgressGradientColor(float t)
    {
        t = Mathf.Clamp01(t);
        Color cStart = new Color(0.18f, 0.82f, 1.00f, 1f);
        Color cMid = new Color(0.58f, 0.34f, 1.00f, 1f);
        Color cEnd = new Color(0.98f, 0.26f, 0.64f, 1f);
        return t < 0.5f
            ? Color.Lerp(cStart, cMid, t * 2f)
            : Color.Lerp(cMid, cEnd, (t - 0.5f) * 2f);
    }

    private void SetBarStageMarkersVisible(bool visible)
    {
        barSegmentsModeActive = visible;

        if (segmentedBarGroupObj != null)
            segmentedBarGroupObj.SetActive(visible);

        if (continuousBarTrackObj != null)
            continuousBarTrackObj.SetActive(!visible);

        for (int i = 0; i < barStageMarkers.Count; i++)
        {
            if (barStageMarkers[i] != null)
                barStageMarkers[i].SetActive(visible);
        }

        if (visible)
        {
            for (int i = 0; i < barStageLabels.Count; i++)
            {
                if (barStageLabels[i] == null) continue;
                bool isCurrent = (i == timeIndex);
                bool isUnlocked = (i < timeIndex);

                barStageLabels[i].fontStyle = isCurrent ? FontStyles.Bold : FontStyles.Normal;
                barStageLabels[i].color = isCurrent
                    ? new Color(0.96f, 0.97f, 1.00f, 1.00f)
                    : (isUnlocked
                        ? new Color(0.70f, 0.74f, 0.84f, 0.92f)
                        : new Color(0.45f, 0.49f, 0.59f, 0.76f));
            }
        }
    }

    private void StyleBottomAndTitleTexts()
    {
        if (timeBarLabel != null)
        {
            timeBarLabel.richText = true;
            timeBarLabel.color = colTextSecondary;
            timeBarLabel.fontStyle = FontStyles.Normal;
            if (timeBarLabel.fontSize > 16f) timeBarLabel.fontSize = 14.5f;
            SharpenSingleTMP(timeBarLabel);
        }

        if (songTitleDisplay != null)
        {
            songTitleDisplay.richText = true;
            songTitleDisplay.alignment = TextAlignmentOptions.Top;
            SharpenSingleTMP(songTitleDisplay);
        }

        if (loadingText != null)
        {
            loadingText.richText = true;
            loadingText.color = colTextSecondary;
            loadingText.fontStyle = FontStyles.Normal;
            SharpenSingleTMP(loadingText);
        }
    }

    // =========================================================================
    // OKŁADKA ALBUMU (SZKLANA RAMKA + AMBIENT GLOW + ODSŁANIANIE)
    // =========================================================================

    private void SetupAlbumCoverPresentation()
    {
        if (albumCover == null) return;

        RectTransform coverRt = albumCover.rectTransform;

        if (coverFrameObj == null)
        {
            coverFrameObj = new GameObject("AlbumCoverFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            coverFrameObj.transform.SetParent(coverRt.parent, false);
            coverFrameObj.transform.SetSiblingIndex(coverRt.GetSiblingIndex());

            RectTransform frameRt = coverFrameObj.GetComponent<RectTransform>();
            frameRt.anchorMin = coverRt.anchorMin;
            frameRt.anchorMax = coverRt.anchorMax;
            frameRt.pivot = coverRt.pivot;
            frameRt.anchoredPosition = coverRt.anchoredPosition;
            frameRt.localScale = coverRt.localScale;
            initialCoverFrameScale = coverRt.localScale;
            frameRt.sizeDelta = coverRt.sizeDelta + new Vector2(18f, 18f);

            GameObject glowObj = new GameObject("CoverAmbientGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            glowObj.transform.SetParent(frameRt, false);
            glowObj.transform.SetAsFirstSibling();
            RectTransform glowRt = glowObj.GetComponent<RectTransform>();
            glowRt.anchorMin = new Vector2(0.5f, 0.5f);
            glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.sizeDelta = frameRt.sizeDelta + new Vector2(140f, 140f);

            coverAmbientGlowImg = glowObj.GetComponent<Image>();
            coverAmbientGlowImg.sprite = radialGlowSprite;
            coverAmbientGlowImg.color = new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.16f);
            coverAmbientGlowImg.raycastTarget = false;

            coverFrameBorderImg = ApplyGlassSurface(coverFrameObj, colSurfaceDark, colBorderSubtle, false);

            coverRt.SetParent(frameRt, true);
            coverRt.anchorMin = new Vector2(0.5f, 0.5f);
            coverRt.anchorMax = new Vector2(0.5f, 0.5f);
            coverRt.pivot = new Vector2(0.5f, 0.5f);
            coverRt.anchoredPosition = Vector2.zero;
            coverRt.localScale = Vector3.one;

            GameObject qObj = new GameObject("MysteryQuestionMark", typeof(RectTransform), typeof(TextMeshProUGUI));
            qObj.transform.SetParent(coverRt, false);

            RectTransform qRt = qObj.GetComponent<RectTransform>();
            qRt.anchorMin = Vector2.zero;
            qRt.anchorMax = Vector2.one;
            qRt.offsetMin = Vector2.zero;
            qRt.offsetMax = Vector2.zero;

            coverMysteryQuestionText = qObj.GetComponent<TextMeshProUGUI>();
            coverMysteryQuestionText.text = "?";
            coverMysteryQuestionText.fontSize = Mathf.Clamp(coverRt.rect.height * 0.48f, 36f, 72f);
            coverMysteryQuestionText.fontStyle = FontStyles.Bold;
            coverMysteryQuestionText.color = new Color(0.95f, 0.96f, 0.99f, 0.88f);
            coverMysteryQuestionText.alignment = TextAlignmentOptions.Center;
            coverMysteryQuestionText.raycastTarget = false;
            SharpenSingleTMP(coverMysteryQuestionText);

            if (songTitleDisplay != null)
            {
                RectTransform titleRt = songTitleDisplay.rectTransform;
                titleRt.SetParent(frameRt, false);
                titleRt.anchorMin = new Vector2(0.5f, 0f);
                titleRt.anchorMax = new Vector2(0.5f, 0f);
                titleRt.pivot = new Vector2(0.5f, 1f);
                titleRt.anchoredPosition = new Vector2(0f, -16f);
                titleRt.sizeDelta = new Vector2(Mathf.Max(frameRt.rect.width + 110f, 320f), 96f);
                songTitleDisplay.alignment = TextAlignmentOptions.Top;
            }
        }
        else
        {
            RectTransform frameRt = coverFrameObj.GetComponent<RectTransform>();
            frameRt.sizeDelta = coverRt.sizeDelta + new Vector2(18f, 18f);
        }

        coverFrameObj.SetActive(true);
        albumCover.gameObject.SetActive(true);
    }

    private void UpdateCoverMysteryState()
    {
        if (albumCover == null) return;

        if (coverFrameObj != null) coverFrameObj.SetActive(true);
        albumCover.gameObject.SetActive(true);

        if (currentFullCoverTex == null)
        {
            albumCover.texture = null;
            albumCover.color = new Color(0.11f, 0.13f, 0.18f, 1f);
            if (coverMysteryQuestionText != null) coverMysteryQuestionText.gameObject.SetActive(true);
            return;
        }

        // Rozdzielczość siatki dla kolejnych prób: 0.1s -> 1s -> 3s -> 5s -> 10s
        int[] pixelSteps = { 4, 5, 6, 8, 14 };
        // Nasycenie kolorów (0 = czarno-białe, 1 = pełne kolory)
        float[] saturationSteps = { 0.0f, 0.22f, 0.45f, 0.70f, 0.90f };

        int clampedIdx = Mathf.Clamp(timeIndex, 0, pixelSteps.Length - 1);
        int res = pixelSteps[clampedIdx];
        float saturation = saturationSteps[clampedIdx];

        if (currentPixelatedCoverTex != null) Destroy(currentPixelatedCoverTex);
        currentPixelatedCoverTex = CreatePixelatedTexture(currentFullCoverTex, res, saturation);

        albumCover.texture = currentPixelatedCoverTex;
        albumCover.color = new Color(0.84f, 0.86f, 0.92f, 1f);

        if (coverMysteryQuestionText != null)
        {
            coverMysteryQuestionText.gameObject.SetActive(true);
        }
    }

    private Texture2D CreatePixelatedTexture(Texture2D source, int resolution, float saturation)
    {
        Texture2D small = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
        small.filterMode = FilterMode.Point;
        small.wrapMode = TextureWrapMode.Clamp;

        float sat = Mathf.Clamp01(saturation);
        float cellSize = 1f / resolution;

        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                // Uśrednianie 3x3 wewnątrz każdego kafelka, żeby pojedynczy piksel nie przekłamywał koloru bloku
                float r = 0f, g = 0f, b = 0f, a = 0f;
                for (int sy = 0; sy < 3; sy++)
                {
                    float v = (y + (sy + 0.5f) / 3f) * cellSize;
                    for (int sx = 0; sx < 3; sx++)
                    {
                        float u = (x + (sx + 0.5f) / 3f) * cellSize;
                        Color sample = source.GetPixelBilinear(u, v);
                        r += sample.r;
                        g += sample.g;
                        b += sample.b;
                        a += sample.a;
                    }
                }

                Color avgColor = new Color(r / 9f, g / 9f, b / 9f, a / 9f);

                // Konwersja do skali szarości (luminancja) i płynne przywracanie saturacji
                float lum = avgColor.r * 0.299f + avgColor.g * 0.587f + avgColor.b * 0.114f;
                Color grayColor = new Color(lum, lum, lum, avgColor.a);
                Color finalPixel = Color.Lerp(grayColor, avgColor, sat);

                small.SetPixel(x, y, finalPixel);
            }
        }

        small.Apply();
        return small;
    }
}
