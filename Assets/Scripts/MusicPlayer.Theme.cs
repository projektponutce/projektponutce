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
    // PROCEDURALNA GRAFIKA WEKTOROWA (SDF) I GRADIENTY
    // =========================================================================

    private void GenerateProceduralUISprites()
    {
        roundedCardFillSprite = CreateRoundedRectSprite(128, 14f, 0f, false);
        roundedCardBorderSprite = CreateRoundedRectSprite(128, 14f, 2.4f, true);
        modeButtonFillSprite = CreateRoundedRectSprite(128, 7f, 0f, false);
        modeButtonBorderSprite = CreateRoundedRectSprite(128, 7f, 2.2f, true);
        roundedSmallFillSprite = CreateRoundedRectSprite(96, 10f, 0f, false);
        capsuleFillSprite = CreateCapsuleSprite(256, 64, 0f, false);
        capsuleBorderSprite = CreateCapsuleSprite(256, 64, 3.2f, true);
        pillFillSprite = capsuleFillSprite;
        pillBorderSprite = capsuleBorderSprite;
        circleFillSprite = CreateCircleSprite(256, 0f, false);
        circleBorderSprite = CreateCircleSprite(256, 3.2f, true);
        radialGlowSprite = CreateRadialGlowSprite(128);
        playTriangleSprite = CreatePlayTriangleSprite(192);
        pauseBarsSprite = CreatePauseBarsSprite(192);
        chevronDownSprite = CreateChevronDownSprite(96);
        backdropGradientSprite = CreateBackdropGradientSprite(512);
        vibrantBarGradientSprite = CreateVibrantBarGradientSprite(512);
        shootingStarSprite = CreateShootingStarSprite(160, 18);
        fairyWireSprite = CreateFairyWireSprite(512, 52);
        loadingArcSprite = CreateLoadingArcSprite(192, 11f);
        speakerConeSprite = CreateSpeakerConeSprite(128);
        speakerWaveArcInnerSprite = CreateSpeakerWaveArcSprite(128, 0.16f, 36f, 0.055f);
        speakerWaveArcOuterSprite = CreateSpeakerWaveArcSprite(128, 0.29f, 42f, 0.055f);
        chevronDownSprite = CreateChevronDownSprite(96);
        starIconSprite = CreateStarSprite(96);
    }

    private Sprite CreateStarSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float half = size * 0.5f;
        float radius = size * 0.44f;
        float aa = 1.35f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) - half, (y + 0.5f) - half);
                float dist = SdStar5(p, radius, 0.45f) - size * 0.015f;
                float alpha = Mathf.Clamp01(0.5f - dist / aa);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private float SdStar5(Vector2 p, float r, float rf)
    {
        const float k1x = 0.809016994375f;
        const float k1y = -0.587785252292f;
        const float k2x = -k1x;
        const float k2y = k1y;

        p.x = Mathf.Abs(p.x);
        float dot1 = k1x * p.x + k1y * p.y;
        p -= 2.0f * Mathf.Max(dot1, 0.0f) * new Vector2(k1x, k1y);
        float dot2 = k2x * p.x + k2y * p.y;
        p -= 2.0f * Mathf.Max(dot2, 0.0f) * new Vector2(k2x, k2y);
        p.x = Mathf.Abs(p.x);
        p.y -= r;

        Vector2 ba = rf * new Vector2(-k1y, k1x) - new Vector2(0f, 1f);
        float h = Mathf.Clamp(Vector2.Dot(p, ba) / Vector2.Dot(ba, ba), 0.0f, r);
        return (p - ba * h).magnitude * Mathf.Sign(p.y * ba.x - p.x * ba.y);
    }

    private Sprite CreateCapsuleSprite(int width, int height, float borderThickness, bool borderOnly)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float r = halfH - 1.5f;
        float straightHalfW = Mathf.Max(0f, halfW - halfH);
        float aa = 1.25f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float alphaSum = 0f;
                for (int sy = 0; sy < 4; sy++)
                {
                    float py = (y + (sy + 0.5f) * 0.25f) - halfH;
                    for (int sx = 0; sx < 4; sx++)
                    {
                        float px = (x + (sx + 0.5f) * 0.25f) - halfW;
                        float cx = Mathf.Clamp(px, -straightHalfW, straightHalfW);
                        float dx = px - cx;
                        float dist = Mathf.Sqrt(dx * dx + py * py) - r;

                        float sampleAlpha;
                        if (borderOnly)
                        {
                            float outer = Mathf.Clamp01(0.5f - dist / aa);
                            float inner = Mathf.Clamp01(0.5f - (dist + borderThickness) / aa);
                            sampleAlpha = Mathf.Clamp01(outer - inner);
                        }
                        else
                        {
                            sampleAlpha = Mathf.Clamp01(0.5f - dist / aa);
                        }
                        alphaSum += sampleAlpha;
                    }
                }

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alphaSum * (1f / 16f)));
            }
        }

        tex.Apply();
        int capBorder = Mathf.CeilToInt(halfH);
        return Sprite.Create(
            tex,
            new Rect(0, 0, width, height),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(capBorder, 0f, capBorder, 0f)
        );
    }

    private Sprite CreateSegmentDividerSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < height; y++)
        {
            float ny = (y + 0.5f) / height;
            float vertFade = Mathf.SmoothStep(0f, 0.16f, ny) * Mathf.SmoothStep(1f, 0.84f, ny);

            for (int x = 0; x < width; x++)
            {
                float nx = ((x + 0.5f) / width - 0.5f) * 2f;
                float horizFade = Mathf.Pow(Mathf.Cos(Mathf.Clamp01(Mathf.Abs(nx)) * Mathf.PI * 0.5f), 1.65f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, horizFade * vertFade));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreateSpeakerConeSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2 a = new Vector2(0.30f, 0.36f);
        Vector2 b = new Vector2(0.30f, 0.64f);
        Vector2 c = new Vector2(0.56f, 0.78f);
        Vector2 d = new Vector2(0.56f, 0.22f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                float dBox = SdBox(p - new Vector2(0.27f, 0.50f), new Vector2(0.11f, 0.15f)) - 0.045f;
                float dCone = Mathf.Min(SdTriangle(p, a, b, c), SdTriangle(p, a, c, d)) - 0.032f;
                float dist = Mathf.Min(dBox, dCone);

                float alpha = Mathf.Clamp01(0.5f - (dist * size) / 1.35f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreateSpeakerWaveArcSprite(int size, float arcRadiusNorm, float halfAngleDeg, float strokeWidthNorm)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2(0.52f, 0.50f);
        float halfRad = halfAngleDeg * Mathf.Deg2Rad;
        Vector2 endTop = center + new Vector2(Mathf.Cos(halfRad), Mathf.Sin(halfRad)) * arcRadiusNorm;
        Vector2 endBot = center + new Vector2(Mathf.Cos(-halfRad), Mathf.Sin(-halfRad)) * arcRadiusNorm;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                Vector2 rel = p - center;
                float angle = Mathf.Atan2(rel.y, rel.x);

                float centerlineDist = Mathf.Abs(angle) <= halfRad
                    ? Mathf.Abs(rel.magnitude - arcRadiusNorm)
                    : Mathf.Min(Vector2.Distance(p, endTop), Vector2.Distance(p, endBot));

                float dist = centerlineDist - strokeWidthNorm * 0.5f;
                float alpha = Mathf.Clamp01(0.5f - (dist * size) / 1.35f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreateLoadingArcSprite(int size, float thickness)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float half = size * 0.5f;
        float radius = half - thickness * 0.75f - 2f;
        float halfThick = thickness * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - half;
                float py = (y + 0.5f) - half;
                float dist = Mathf.Sqrt(px * px + py * py);
                float ringAlpha = Mathf.Clamp01(1f - Mathf.Max(0f, Mathf.Abs(dist - radius) - (halfThick - 0.8f)));

                float angle = Mathf.Atan2(py, px);
                float normAngle = (angle + Mathf.PI) / (Mathf.PI * 2f);

                float tailMask = Mathf.Clamp01((normAngle - 0.28f) / 0.72f);
                float headCap = normAngle > 0.96f ? Mathf.Clamp01((1f - normAngle) / 0.04f) : 1f;
                float arcAlpha = Mathf.Pow(tailMask, 1.45f) * headCap;

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, ringAlpha * arcAlpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreateChevronDownSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2 a = new Vector2(size * 0.22f, size * 0.64f);
        Vector2 b = new Vector2(size * 0.78f, size * 0.64f);
        Vector2 c = new Vector2(size * 0.50f, size * 0.32f);
        float cornerRadius = size * 0.045f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float dist = SdTriangle(p, a, c, b) - cornerRadius;
                float alpha = Mathf.Clamp01(0.5f - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreateBackdropGradientSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color topCenterCol = new Color(0.072f, 0.084f, 0.145f, 1f);
        Color midCol = new Color(0.045f, 0.052f, 0.078f, 1f);
        Color edgeVoidCol = new Color(0.026f, 0.030f, 0.048f, 1f);

        for (int y = 0; y < size; y++)
        {
            float ny = (float)y / (size - 1);
            for (int x = 0; x < size; x++)
            {
                float nx = (float)x / (size - 1);

                Color vertGrad = Color.Lerp(edgeVoidCol, topCenterCol, Mathf.Pow(ny, 0.85f));
                Color baseCol = Color.Lerp(midCol, vertGrad, 0.72f);

                float dx = (nx - 0.5f) * 2f;
                float dy = (ny - 0.62f) * 1.6f;
                float radialDist = Mathf.Clamp01(Mathf.Sqrt(dx * dx * 0.75f + dy * dy * 0.65f));
                Color finalCol = Color.Lerp(baseCol, edgeVoidCol, Mathf.Pow(radialDist, 1.7f) * 0.68f);

                float dither = (((x * 73 + y * 151) % 17) / 17f - 0.5f) * 0.004f;
                finalCol.r = Mathf.Clamp01(finalCol.r + dither);
                finalCol.g = Mathf.Clamp01(finalCol.g + dither);
                finalCol.b = Mathf.Clamp01(finalCol.b + dither);
                finalCol.a = 1f;

                tex.SetPixel(x, y, finalCol);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreateVibrantBarGradientSprite(int width)
    {
        int height = 16;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color cStart = new Color(0.18f, 0.82f, 1.00f, 1f);
        Color cMid = new Color(0.58f, 0.34f, 1.00f, 1f);
        Color cEnd = new Color(0.98f, 0.26f, 0.64f, 1f);

        for (int x = 0; x < width; x++)
        {
            float t = (float)x / (width - 1);
            Color rowColor = t < 0.5f
                ? Color.Lerp(cStart, cMid, t * 2f)
                : Color.Lerp(cMid, cEnd, (t - 0.5f) * 2f);

            for (int y = 0; y < height; y++)
            {
                float verticalHighlight = Mathf.Lerp(0.92f, 1.08f, (float)y / (height - 1));
                Color px = new Color(
                    Mathf.Clamp01(rowColor.r * verticalHighlight),
                    Mathf.Clamp01(rowColor.g * verticalHighlight),
                    Mathf.Clamp01(rowColor.b * verticalHighlight),
                    1f
                );
                tex.SetPixel(x, y, px);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreateRoundedRectSprite(int size, float radius, float borderThickness, bool borderOnly)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float half = size * 0.5f;
        float r = Mathf.Min(radius, half - 1.5f);
        float aa = 1.35f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - half;
                float py = (y + 0.5f) - half;

                float qx = Mathf.Abs(px) - (half - r);
                float qy = Mathf.Abs(py) - (half - r);
                float dist = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                             + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;

                float alpha;
                if (borderOnly)
                {
                    float outer = Mathf.Clamp01(0.5f - dist / aa);
                    float inner = Mathf.Clamp01(0.5f - (dist + borderThickness) / aa);
                    alpha = Mathf.Clamp01(outer - inner);
                }
                else
                {
                    alpha = Mathf.Clamp01(0.5f - dist / aa);
                }

                float shade = borderOnly ? 1f : Mathf.Lerp(0.95f, 1.03f, (float)y / size);
                tex.SetPixel(x, y, new Color(shade, shade, shade, alpha));
            }
        }

        tex.Apply();
        int b = Mathf.CeilToInt(r + 3f);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    private Sprite CreateCircleSprite(int size, float borderThickness, bool borderOnly)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float half = size * 0.5f;
        float r = half - 2f;
        float aa = 1.3f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float alphaSum = 0f;
                for (int sy = 0; sy < 4; sy++)
                {
                    float py = (y + (sy + 0.5f) * 0.25f) - half;
                    for (int sx = 0; sx < 4; sx++)
                    {
                        float px = (x + (sx + 0.5f) * 0.25f) - half;
                        float dist = Mathf.Sqrt(px * px + py * py) - r;

                        if (borderOnly)
                        {
                            float outer = Mathf.Clamp01(0.5f - dist / aa);
                            float inner = Mathf.Clamp01(0.5f - (dist + borderThickness) / aa);
                            alphaSum += Mathf.Clamp01(outer - inner);
                        }
                        else
                        {
                            alphaSum += Mathf.Clamp01(0.5f - dist / aa);
                        }
                    }
                }

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alphaSum * (1f / 16f)));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreatePlayTriangleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2 a = new Vector2(size * 0.34f, size * 0.24f);
        Vector2 b = new Vector2(size * 0.34f, size * 0.76f);
        Vector2 c = new Vector2(size * 0.78f, size * 0.50f);
        float cornerRadius = size * 0.032f;
        float aa = 1.35f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float dist = SdTriangle(p, a, b, c) - cornerRadius;
                float alpha = Mathf.Clamp01(0.5f - dist / aa);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreatePauseBarsSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float half = size * 0.5f;
        float barW = size * 0.12f;
        float barH = size * 0.46f;
        float offsetX = size * 0.14f;
        float r = size * 0.028f;
        float aa = 1.35f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - half;
                float py = (y + 0.5f) - half;

                float dLeft = SdBox(new Vector2(px + offsetX, py), new Vector2(barW * 0.5f, barH * 0.5f)) - r;
                float dRight = SdBox(new Vector2(px - offsetX, py), new Vector2(barW * 0.5f, barH * 0.5f)) - r;
                float dist = Mathf.Min(dLeft, dRight);

                float alpha = Mathf.Clamp01(0.5f - dist / aa);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private float SdBox(Vector2 p, Vector2 b)
    {
        Vector2 d = new Vector2(Mathf.Abs(p.x) - b.x, Mathf.Abs(p.y) - b.y);
        return Mathf.Sqrt(Mathf.Max(d.x, 0f) * Mathf.Max(d.x, 0f) + Mathf.Max(d.y, 0f) * Mathf.Max(d.y, 0f))
               + Mathf.Min(Mathf.Max(d.x, d.y), 0f);
    }

    private float SdTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
        Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d = Vector2.Min(
            Vector2.Min(
                new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
            new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }

    private Sprite CreateRadialGlowSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = ((x + 0.5f) / size - 0.5f) * 2f;
                float dy = ((y + 0.5f) / size - 0.5f) * 2f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 2.4f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private Image ApplyGlassSurface(GameObject target, Color fillCol, Color borderCol, bool isPill = false)
    {
        if (target == null) return null;

        Outline oldOutline = target.GetComponent<Outline>();
        if (oldOutline != null) Destroy(oldOutline);
        Shadow oldShadow = target.GetComponent<Shadow>();
        if (oldShadow != null) Destroy(oldShadow);

        Image bg = target.GetComponent<Image>();
        if (bg == null) bg = target.AddComponent<Image>();

        bg.sprite = isPill ? pillFillSprite : roundedCardFillSprite;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 2f;
        bg.color = fillCol;

        Transform existingBorder = target.transform.Find("CrispBorder");
        Image borderImg;
        if (existingBorder != null)
        {
            borderImg = existingBorder.GetComponent<Image>();
        }
        else
        {
            GameObject borderObj = new GameObject("CrispBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            borderObj.transform.SetParent(target.transform, false);
            borderObj.transform.SetAsLastSibling();

            RectTransform bRt = borderObj.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;

            borderImg = borderObj.GetComponent<Image>();
            borderImg.raycastTarget = false;
        }

        borderImg.sprite = isPill ? pillBorderSprite : roundedCardBorderSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.pixelsPerUnitMultiplier = 2f;
        borderImg.color = borderCol;

        return borderImg;
    }

    private void ApplyModeButtonSurface(GameObject target)
    {
        ApplyGlassSurface(target, colSurfaceDark, colBorderSubtle, false);

        Image bg = target != null ? target.GetComponent<Image>() : null;
        if (bg != null)
        {
            bg.sprite = modeButtonFillSprite;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 2f;
        }

        Transform borderTransform = target != null ? target.transform.Find("CrispBorder") : null;
        Image border = borderTransform != null ? borderTransform.GetComponent<Image>() : null;
        if (border != null)
        {
            border.sprite = modeButtonBorderSprite;
            border.type = Image.Type.Sliced;
            border.pixelsPerUnitMultiplier = 2f;
        }
    }

    // =========================================================================
    // CZCIONKI I OSTROŚĆ TEKSTU
    // =========================================================================

    private void SetupCrispModernFont()
    {
        if (customFontAsset != null)
        {
            runtimeCrispFont = customFontAsset;
        }
        else
        {
            string[] preferredOSFonts = new string[]
            {
                "Segoe UI Variable Display",
                "Segoe UI",
                "Montserrat",
                "Avenir Next",
                "Helvetica Neue",
                "Verdana",
                "Arial"
            };

            try
            {
                Font osFont = Font.CreateDynamicFontFromOSFont(preferredOSFonts, 64);
                if (osFont != null)
                {
                    runtimeCrispFont = TMP_FontAsset.CreateFontAsset(osFont, 64, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[FONT] Nie udało się wygenerować czcionki systemowej HD: {ex.Message}");
            }
        }

        if (runtimeCrispFont == null) return;

        if (runtimeCrispFont.fallbackFontAssetTable == null)
            runtimeCrispFont.fallbackFontAssetTable = new List<TMP_FontAsset>();

        string[] fallbackOSFonts = new string[] { "Segoe UI Symbol", "Segoe UI", "Cambria Math", "Arial" };
        for (int i = 0; i < fallbackOSFonts.Length; i++)
        {
            try
            {
                Font fbFont = Font.CreateDynamicFontFromOSFont(fallbackOSFonts[i], 64);
                if (fbFont != null)
                {
                    TMP_FontAsset fbAsset = TMP_FontAsset.CreateFontAsset(fbFont, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
                    if (fbAsset != null)
                    {
                        fbAsset.TryAddCharacters("²³¹⁰°♪—•→✓✕↺★");
                        runtimeCrispFont.fallbackFontAssetTable.Add(fbAsset);
                    }
                }
            }
            catch { }
        }

        runtimeCrispFont.TryAddCharacters("AĄBCĆDEĘFGHIJKLŁMNŃOÓPQRSŚTUVWXYZŹŻaąbcćdeęfghijklłmnńoópqrsśtuvwxyzźż0123456789!@#$%^&*()-_=+[]{};:'\",.<>/?♪—•→✓✕↺★²³¹⁰°");
    }

    private void ApplyCrispFontToAllSceneTexts()
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas == null && guessInputField != null)
            rootCanvas = guessInputField.GetComponentInParent<Canvas>();

        if (rootCanvas != null)
        {
            rootCanvas.pixelPerfect = false;

            CanvasScaler scaler = rootCanvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.matchWidthOrHeight = 0.5f;
                }
                scaler.dynamicPixelsPerUnit = 4f;
                scaler.referencePixelsPerUnit = 100f;
            }

            TMP_Text[] allTexts = rootCanvas.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in allTexts)
            {
                SharpenSingleTMP(t);
            }
        }
    }

    private void SharpenSingleTMP(TMP_Text t)
    {
        if (t == null) return;

        Outline[] badOutlines = t.GetComponents<Outline>();
        foreach (var o in badOutlines) Destroy(o);

        Shadow[] badShadows = t.GetComponents<Shadow>();
        foreach (var s in badShadows) Destroy(s);

        if (runtimeCrispFont != null)
        {
            t.font = runtimeCrispFont;
        }

        t.extraPadding = true;

        if (t.fontSharedMaterial != null && t.fontSharedMaterial.mainTexture != null)
        {
            t.fontSharedMaterial.mainTexture.filterMode = FilterMode.Bilinear;
        }

        t.ForceMeshUpdate();
    }

    private string FormatSpecialGlyphsForTMP(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        return text
            .Replace("⁰", "<sup>0</sup>").Replace("¹", "<sup>1</sup>").Replace("²", "<sup>2</sup>")
            .Replace("³", "<sup>3</sup>").Replace("⁴", "<sup>4</sup>").Replace("⁵", "<sup>5</sup>")
            .Replace("⁶", "<sup>6</sup>").Replace("⁷", "<sup>7</sup>").Replace("⁸", "<sup>8</sup>")
            .Replace("⁹", "<sup>9</sup>")
            .Replace("₀", "<sub>0</sub>").Replace("₁", "<sub>1</sub>").Replace("₂", "<sub>2</sub>")
            .Replace("₃", "<sub>3</sub>").Replace("₄", "<sub>4</sub>").Replace("₅", "<sub>5</sub>")
            .Replace("₆", "<sub>6</sub>").Replace("₇", "<sub>7</sub>").Replace("₈", "<sub>8</sub>")
            .Replace("₉", "<sub>9</sub>");
    }

    private string ConvertSuperSubScriptsToPlainDigits(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        return text
            .Replace("⁰", "0").Replace("¹", "1").Replace("²", "2").Replace("³", "3").Replace("⁴", "4")
            .Replace("⁵", "5").Replace("⁶", "6").Replace("⁷", "7").Replace("⁸", "8").Replace("⁹", "9")
            .Replace("₀", "0").Replace("₁", "1").Replace("₂", "2").Replace("₃", "3").Replace("₄", "4")
            .Replace("₅", "5").Replace("⁶", "6").Replace("⁷", "7").Replace("₈", "8").Replace("₉", "9");
    }
}
