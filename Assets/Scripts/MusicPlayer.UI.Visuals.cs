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
    // NAGŁÓWEK "PONUTCE" + POZIOME LICZNIKI
    // =========================================================================

    private void BuildTopHeaderWithHorizontalStats(Canvas rootCanvas)
    {
        if (rootCanvas == null) return;

        GameObject headerRoot = new GameObject("TopHeaderContainer", typeof(RectTransform));
        headerRoot.transform.SetParent(rootCanvas.transform, false);

        topHeaderContainerRt = headerRoot.GetComponent<RectTransform>();
        topHeaderContainerRt.anchorMin = new Vector2(0.5f, 1f);
        topHeaderContainerRt.anchorMax = new Vector2(0.5f, 1f);
        topHeaderContainerRt.pivot = new Vector2(0.5f, 1f);
        topHeaderContainerRt.anchoredPosition = new Vector2(0f, -72f);
        topHeaderContainerRt.sizeDelta = new Vector2(1040f, 165f);

        GameObject titleObj = new GameObject("AppTitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(topHeaderContainerRt, false);

        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.5f, 1f);
        titleRt.anchorMax = new Vector2(0.5f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = Vector2.zero;
        titleRt.sizeDelta = new Vector2(920f, 68f);

        appTitleTmp = titleObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) appTitleTmp.font = runtimeCrispFont;
        appTitleTmp.text = string.IsNullOrWhiteSpace(appTitle) ? "PONUTCE" : appTitle.ToUpper();
        appTitleTmp.fontSize = 58f;
        appTitleTmp.fontStyle = FontStyles.Bold;
        appTitleTmp.characterSpacing = 18f;
        appTitleTmp.color = colTextPrimary;
        appTitleTmp.alignment = TextAlignmentOptions.Center;
        appTitleTmp.textWrappingMode = TextWrappingModes.NoWrap;
        appTitleTmp.raycastTarget = false;
        SharpenSingleTMP(appTitleTmp);

        GameObject statsRowObj = new GameObject("HorizontalStatsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        statsRowObj.transform.SetParent(topHeaderContainerRt, false);

        statsRowContainerRt = statsRowObj.GetComponent<RectTransform>();
        statsRowContainerRt.anchorMin = new Vector2(0.5f, 1f);
        statsRowContainerRt.anchorMax = new Vector2(0.5f, 1f);
        statsRowContainerRt.pivot = new Vector2(0.5f, 1f);
        statsRowContainerRt.anchoredPosition = new Vector2(0f, -96f);
        statsRowContainerRt.sizeDelta = new Vector2(960f, 52f);

        HorizontalLayoutGroup hlg = statsRowObj.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 24f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        AttachStatTextToHorizontalCard(scoreText, colSurfaceDark, colBorderSubtle);
        AttachStatTextToHorizontalCard(streakText, colSurfaceDark, colBorderSubtle);
        AttachStatTextToHorizontalCard(highScoreText, colSurfaceDark, new Color(0.98f, 0.78f, 0.26f, 0.34f));
    }

    private void AttachStatTextToHorizontalCard(TMP_Text txt, Color bgCol, Color borderCol)
    {
        if (txt == null || statsRowContainerRt == null) return;

        GameObject pillObj = new GameObject($"StatCard_{txt.name}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        pillObj.transform.SetParent(statsRowContainerRt, false);

        RectTransform pillRt = pillObj.GetComponent<RectTransform>();
        pillRt.sizeDelta = new Vector2(190f, 48f);

        ApplyGlassSurface(pillObj, bgCol, borderCol, false);
        statBadges[txt] = pillRt;

        txt.transform.SetParent(pillRt, false);
        txt.transform.SetAsLastSibling();
        RectTransform txtRt = txt.rectTransform;
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.pivot = new Vector2(0.5f, 0.5f);
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;
        txtRt.localScale = Vector3.one;

        txt.margin = Vector4.zero;
        txt.richText = true;
        txt.alignment = TextAlignmentOptions.Center;
        txt.verticalAlignment = VerticalAlignmentOptions.Middle;
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.overflowMode = TextOverflowModes.Overflow;
        txt.fontSize = 19.5f;
        SharpenSingleTMP(txt);

        RefreshStatBadgeSize(txt);
    }

    private void RefreshStatBadgeSize(TMP_Text txt)
    {
        if (txt == null || !statBadges.TryGetValue(txt, out RectTransform badgeRt) || badgeRt == null)
            return;

        txt.ForceMeshUpdate();
        float targetWidth = Mathf.Max(txt.preferredWidth + 46f, 184f);
        badgeRt.sizeDelta = new Vector2(targetWidth, 48f);

        if (statsRowContainerRt != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(statsRowContainerRt);
        }
    }

    // =========================================================================
    // PRZYCISK PLAY + WIZUALIZER + ANIMACJA ŁADOWANIA UTWORU
    // =========================================================================

    private void BuildProceduralPlayButtonAndVisualizer(Canvas rootCanvas, Vector2 playBtnPos, Vector2 barCanvasPos)
    {
        if (rootCanvas == null) return;

        Transform parentToUse = rootCanvas.transform;

        GameObject haloObj = new GameObject("ProceduralPlayHalo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        haloObj.transform.SetParent(parentToUse, false);

        playButtonHaloRt = haloObj.GetComponent<RectTransform>();
        playButtonHaloRt.anchorMin = new Vector2(0.5f, 0.5f);
        playButtonHaloRt.anchorMax = new Vector2(0.5f, 0.5f);
        playButtonHaloRt.pivot = new Vector2(0.5f, 0.5f);
        playButtonHaloRt.anchoredPosition = playBtnPos;
        playButtonHaloRt.sizeDelta = new Vector2(274f, 274f);

        Image haloImg = haloObj.GetComponent<Image>();
        haloImg.sprite = radialGlowSprite;
        haloImg.color = new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.26f);
        haloImg.raycastTarget = false;

        GameObject btnObj = new GameObject("ProceduralPlayButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parentToUse, false);

        proceduralPlayBtnRt = btnObj.GetComponent<RectTransform>();
        proceduralPlayBtnRt.anchorMin = new Vector2(0.5f, 0.5f);
        proceduralPlayBtnRt.anchorMax = new Vector2(0.5f, 0.5f);
        proceduralPlayBtnRt.pivot = new Vector2(0.5f, 0.5f);
        proceduralPlayBtnRt.anchoredPosition = playBtnPos;
        proceduralPlayBtnRt.sizeDelta = new Vector2(148f, 148f);

        Image btnFill = btnObj.GetComponent<Image>();
        btnFill.sprite = circleFillSprite;
        btnFill.color = new Color(0.11f, 0.13f, 0.19f, 0.95f);

        GameObject borderObj = new GameObject("CircleBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        borderObj.transform.SetParent(btnObj.transform, false);
        RectTransform bRt = borderObj.GetComponent<RectTransform>();
        bRt.anchorMin = Vector2.zero;
        bRt.anchorMax = Vector2.one;
        bRt.offsetMin = Vector2.zero;
        bRt.offsetMax = Vector2.zero;

        proceduralPlayBorderImg = borderObj.GetComponent<Image>();
        proceduralPlayBorderImg.sprite = circleBorderSprite;
        proceduralPlayBorderImg.color = new Color(1f, 1f, 1f, 0.22f);
        proceduralPlayBorderImg.raycastTarget = false;

        GameObject arcObj = new GameObject("PlayLoadingArc", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        arcObj.transform.SetParent(btnObj.transform, false);
        playLoadingArcRt = arcObj.GetComponent<RectTransform>();
        playLoadingArcRt.anchorMin = new Vector2(0.5f, 0.5f);
        playLoadingArcRt.anchorMax = new Vector2(0.5f, 0.5f);
        playLoadingArcRt.sizeDelta = new Vector2(72f, 72f);

        playLoadingArcImg = arcObj.GetComponent<Image>();
        playLoadingArcImg.sprite = loadingArcSprite;
        playLoadingArcImg.color = new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.95f);
        playLoadingArcImg.raycastTarget = false;

        GameObject iconObj = new GameObject("PlayGlyphIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconObj.transform.SetParent(btnObj.transform, false);
        RectTransform iRt = iconObj.GetComponent<RectTransform>();
        iRt.anchorMin = new Vector2(0.5f, 0.5f);
        iRt.anchorMax = new Vector2(0.5f, 0.5f);
        iRt.sizeDelta = new Vector2(60f, 60f);

        proceduralPlayIconImg = iconObj.GetComponent<Image>();
        proceduralPlayIconImg.sprite = playTriangleSprite;
        proceduralPlayIconImg.color = colTextPrimary;
        proceduralPlayIconImg.raycastTarget = false;

        Button playBtn = btnObj.GetComponent<Button>();
        ColorBlock cb = playBtn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.22f, 1.24f, 1.34f, 1f);
        cb.pressedColor = new Color(0.84f, 0.86f, 0.94f, 1f);
        cb.selectedColor = Color.white;
        cb.fadeDuration = 0.08f;
        playBtn.colors = cb;
        playBtn.onClick.AddListener(PlaySnippet);

        if (enableLiveVisualizer)
        {
            visualizerBars.Clear();
            visualizerBarImages.Clear();

            float vizY = barCanvasPos.y + 92f;

            GameObject vizRoot = new GameObject("LiveAudioVisualizer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            vizRoot.transform.SetParent(parentToUse, false);

            RectTransform vRt = vizRoot.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0.5f, 0.5f);
            vRt.anchorMax = new Vector2(0.5f, 0.5f);
            vRt.pivot = new Vector2(0.5f, 0.5f);
            vRt.anchoredPosition = new Vector2(playBtnPos.x, vizY);
            vRt.sizeDelta = new Vector2(328f, 52f);

            HorizontalLayoutGroup hlg = vizRoot.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6.5f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            int barCount = 26;
            for (int i = 0; i < barCount; i++)
            {
                GameObject barObj = new GameObject($"VizBar_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                barObj.transform.SetParent(vizRoot.transform, false);

                RectTransform barRt = barObj.GetComponent<RectTransform>();
                barRt.sizeDelta = new Vector2(5.5f, 5.5f);

                Image barImg = barObj.GetComponent<Image>();
                barImg.sprite = pillFillSprite;
                barImg.type = Image.Type.Sliced;
                barImg.color = new Color(0.85f, 0.88f, 0.96f, 0.55f);
                barImg.raycastTarget = false;

                visualizerBars.Add(barRt);
                visualizerBarImages.Add(barImg);
            }
        }
    }

    private void BuildLoadingBannerCard(Canvas rootCanvas, Vector2 playBtnPos)
    {
        if (rootCanvas == null || loadingBannerRt != null) return;

        GameObject bannerObj = new GameObject("TrackLoadingGlassPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        bannerObj.transform.SetParent(rootCanvas.transform, false);

        loadingBannerRt = bannerObj.GetComponent<RectTransform>();
        loadingBannerRt.anchorMin = new Vector2(0.5f, 0.5f);
        loadingBannerRt.anchorMax = new Vector2(0.5f, 0.5f);
        loadingBannerRt.pivot = new Vector2(0.5f, 0.5f);
        loadingBannerRt.anchoredPosition = new Vector2(playBtnPos.x, playBtnPos.y + 108f);
        loadingBannerRt.sizeDelta = new Vector2(268f, 38f);

        ApplyGlassSurface(bannerObj, colSurfaceElevated, new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.36f), true);

        loadingBannerCanvasGroup = bannerObj.GetComponent<CanvasGroup>();
        loadingBannerCanvasGroup.alpha = 0f;
        loadingBannerCanvasGroup.blocksRaycasts = false;
        loadingBannerCanvasGroup.interactable = false;

        GameObject maskObj = new GameObject("ShimmerMask", typeof(RectTransform), typeof(RectMask2D));
        maskObj.transform.SetParent(loadingBannerRt, false);
        RectTransform mRt = maskObj.GetComponent<RectTransform>();
        mRt.anchorMin = Vector2.zero;
        mRt.anchorMax = Vector2.one;
        mRt.offsetMin = new Vector2(10f, 1f);
        mRt.offsetMax = new Vector2(-10f, -1f);

        GameObject shimmerObj = new GameObject("ShimmerStreak", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        shimmerObj.transform.SetParent(mRt, false);
        loadingShimmerRt = shimmerObj.GetComponent<RectTransform>();
        loadingShimmerRt.anchorMin = new Vector2(0.5f, 0f);
        loadingShimmerRt.anchorMax = new Vector2(0.5f, 0f);
        loadingShimmerRt.pivot = new Vector2(0.5f, 0f);
        loadingShimmerRt.anchoredPosition = Vector2.zero;
        loadingShimmerRt.sizeDelta = new Vector2(96f, 2.5f);

        loadingShimmerImg = shimmerObj.GetComponent<Image>();
        loadingShimmerImg.sprite = vibrantBarGradientSprite;
        loadingShimmerImg.color = new Color(1f, 1f, 1f, 0.85f);
        loadingShimmerImg.raycastTarget = false;

        GameObject spinObj = new GameObject("MiniSpinner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        spinObj.transform.SetParent(loadingBannerRt, false);
        loadingMiniSpinnerRt = spinObj.GetComponent<RectTransform>();
        loadingMiniSpinnerRt.anchorMin = new Vector2(0f, 0.5f);
        loadingMiniSpinnerRt.anchorMax = new Vector2(0f, 0.5f);
        loadingMiniSpinnerRt.pivot = new Vector2(0.5f, 0.5f);
        loadingMiniSpinnerRt.anchoredPosition = new Vector2(24f, 0f);
        loadingMiniSpinnerRt.sizeDelta = new Vector2(18f, 18f);

        loadingMiniSpinnerImg = spinObj.GetComponent<Image>();
        loadingMiniSpinnerImg.sprite = loadingArcSprite;
        loadingMiniSpinnerImg.color = accentPrimaryColor;
        loadingMiniSpinnerImg.raycastTarget = false;

        GameObject txtObj = new GameObject("LoadingStatusLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(loadingBannerRt, false);
        txtObj.transform.SetAsLastSibling();
        RectTransform tRt = txtObj.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = new Vector2(42f, 2f);
        tRt.offsetMax = new Vector2(-16f, -2f);

        loadingBannerTmp = txtObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) loadingBannerTmp.font = runtimeCrispFont;
        loadingBannerTmp.text = "Ładowanie utworu...";
        loadingBannerTmp.fontSize = 13.5f;
        loadingBannerTmp.fontStyle = FontStyles.Bold;
        loadingBannerTmp.color = colTextPrimary;
        loadingBannerTmp.alignment = TextAlignmentOptions.MidlineLeft;
        loadingBannerTmp.textWrappingMode = TextWrappingModes.NoWrap;
        loadingBannerTmp.raycastTarget = false;
        SharpenSingleTMP(loadingBannerTmp);

        if (loadingText != null)
        {
            loadingText.gameObject.SetActive(false);
        }
    }

    private void SetLoadingStatus(string message)
    {
        if (string.IsNullOrEmpty(message))
        {
            currentLoadingBaseMessage = "";
            if (loadingText != null) loadingText.text = "";
            return;
        }

        currentLoadingBaseMessage = message.TrimEnd('.');
        if (loadingText != null && loadingBannerRt == null)
        {
            loadingText.text = message;
        }
    }

    private void UpdateLoadingAnimation()
    {
        bool showLoading = !isLoaded && !won && !lost;

        if (playLoadingArcRt != null && playLoadingArcImg != null)
        {
            playLoadingArcRt.gameObject.SetActive(showLoading);
            if (showLoading)
            {
                float rotSpeed = 300f + Mathf.Sin(Time.time * 4.5f) * 110f;
                playLoadingArcRt.Rotate(0f, 0f, -rotSpeed * Time.deltaTime);
                playLoadingArcImg.color = Color.Lerp(accentPrimaryColor, Color.white, 0.25f);
            }
        }

        if (proceduralPlayIconImg != null)
        {
            proceduralPlayIconImg.enabled = !showLoading;
        }

        if (loadingBannerCanvasGroup == null) return;

        float targetAlpha = (showLoading && !string.IsNullOrEmpty(currentLoadingBaseMessage)) ? 1f : 0f;
        loadingBannerCanvasGroup.alpha = Mathf.MoveTowards(loadingBannerCanvasGroup.alpha, targetAlpha, Time.deltaTime * 6.5f);

        if (loadingBannerCanvasGroup.alpha <= 0.01f) return;

        if (loadingMiniSpinnerRt != null)
        {
            loadingMiniSpinnerRt.Rotate(0f, 0f, -380f * Time.deltaTime);
        }

        if (loadingShimmerRt != null && loadingBannerRt != null)
        {
            float halfSpan = loadingBannerRt.sizeDelta.x * 0.5f + 50f;
            float ping = Mathf.Repeat(Time.time * 0.85f, 1f);
            float xPos = Mathf.Lerp(-halfSpan, halfSpan, ping);
            loadingShimmerRt.anchoredPosition = new Vector2(xPos, 0f);
        }

        if (loadingBannerTmp != null && !string.IsNullOrEmpty(currentLoadingBaseMessage))
        {
            int dots = Mathf.FloorToInt(Time.time * 3.2f) % 4;
            string dotSuffix = new string('.', dots);
            loadingBannerTmp.text = $"{currentLoadingBaseMessage}<color=#A594FF>{dotSuffix}</color>";
        }
    }

    private void UpdateLiveVisualizerAndPlayButton()
    {
        bool isPlayingNow = audioSource != null && audioSource.isPlaying && isLoaded;
        bool isLoadingNow = !isLoaded && !won && !lost;

        if (proceduralPlayIconImg != null)
        {
            Sprite desiredSprite = isPlayingNow ? pauseBarsSprite : playTriangleSprite;
            if (proceduralPlayIconImg.sprite != desiredSprite)
            {
                proceduralPlayIconImg.sprite = desiredSprite;
            }
            proceduralPlayIconImg.color = isLoaded ? colTextPrimary : colTextSecondary;
        }

        if (proceduralPlayBorderImg != null)
        {
            Color targetBorder = isPlayingNow
                ? (eightBitModeEnabled ? new Color(colEightBitAccent.r, colEightBitAccent.g, colEightBitAccent.b, 0.90f) : new Color(0.45f, 0.65f, 1.00f, 0.85f))
                : (isLoadingNow
                    ? new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.45f + Mathf.Sin(Time.time * 4f) * 0.20f)
                    : new Color(1f, 1f, 1f, 0.22f));
            proceduralPlayBorderImg.color = Color.Lerp(proceduralPlayBorderImg.color, targetBorder, Time.deltaTime * 10f);
        }

        if (playButtonHaloRt != null)
        {
            float targetScale = isPlayingNow
                ? 1.08f + Mathf.Sin(Time.time * 8f) * 0.05f
                : (isLoadingNow
                    ? 1.04f + Mathf.Sin(Time.time * 4.2f) * 0.06f
                    : 1.00f + Mathf.Sin(Time.time * 2.2f) * 0.02f);
            playButtonHaloRt.localScale = Vector3.Lerp(playButtonHaloRt.localScale, new Vector3(targetScale, targetScale, 1f), Time.deltaTime * 10f);
        }

        if (!enableLiveVisualizer || visualizerBars.Count == 0) return;

        if (isPlayingNow)
        {
            audioSource.GetSpectrumData(spectrumSamples, 0, FFTWindow.Hamming);
        }

        int halfCount = visualizerBars.Count / 2;
        Color activeBarColor = eightBitModeEnabled
            ? new Color(0.28f, 0.92f, 0.80f, 0.95f)
            : new Color(0.55f, 0.72f, 1.00f, 0.95f);
        Color idleBarColor = new Color(0.85f, 0.88f, 0.96f, 0.44f);

        for (int i = 0; i < visualizerBars.Count; i++)
        {
            RectTransform bar = visualizerBars[i];
            if (bar == null) continue;

            int distFromCenter = Mathf.Abs(i - halfCount);
            float targetHeight = 5.5f;

            if (isPlayingNow)
            {
                int sampleIdx = Mathf.Clamp(distFromCenter * 2 + 1, 1, 34);
                float intensity = spectrumSamples[sampleIdx] * (440f + distFromCenter * 48f);
                targetHeight = Mathf.Clamp(5.5f + intensity, 5.5f, 52f);
                if (eightBitModeEnabled)
                {
                    targetHeight = Mathf.Round(targetHeight / 6f) * 6f;
                    targetHeight = Mathf.Clamp(targetHeight, 6f, 52f);
                }
            }
            else if (isLoadingNow)
            {
                float wave = Mathf.Sin(Time.time * 5.2f - distFromCenter * 0.45f);
                targetHeight = 5.5f + Mathf.Max(0f, wave) * 11f;
            }

            float newH = Mathf.Lerp(bar.sizeDelta.y, targetHeight, Time.deltaTime * 18f);
            bar.sizeDelta = new Vector2(5.5f, newH);

            if (i < visualizerBarImages.Count && visualizerBarImages[i] != null)
            {
                Color barTargetCol = isPlayingNow
                    ? activeBarColor
                    : (isLoadingNow ? new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.62f) : idleBarColor);
                visualizerBarImages[i].color = Color.Lerp(visualizerBarImages[i].color, barTargetCol, Time.deltaTime * 12f);
            }
        }
    }

    // =========================================================================
    // BLOCZEK TŁA POD KOMUNIKATAMI FEEDBACKU
    // =========================================================================

    private void SetupFeedbackBannerCard()
    {
        if (feedbackText == null) return;

        RectTransform txtRt = feedbackText.rectTransform;
        Transform targetParent = guessTableRootRt != null ? guessTableRootRt.parent : txtRt.parent;

        float extraBottomMargin = 76f;

        if (guessTableRootRt != null)
        {
            float tableBottomY = guessTableRootRt.anchoredPosition.y - guessTableRootRt.sizeDelta.y;
            feedbackStartPos = new Vector2(guessTableRootRt.anchoredPosition.x, tableBottomY - extraBottomMargin);
        }
        else
        {
            feedbackStartPos = new Vector2(0f, txtRt.anchoredPosition.y + centralControlsOffsetY - 40f);
        }

        GameObject bannerObj = new GameObject("FeedbackBannerCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        bannerObj.transform.SetParent(targetParent, false);
        bannerObj.transform.SetAsLastSibling();

        feedbackBannerRt = bannerObj.GetComponent<RectTransform>();
        feedbackBannerRt.anchorMin = new Vector2(0.5f, 0.5f);
        feedbackBannerRt.anchorMax = new Vector2(0.5f, 0.5f);
        feedbackBannerRt.pivot = new Vector2(0.5f, 0.5f);
        feedbackBannerRt.anchoredPosition = feedbackStartPos;
        feedbackBannerRt.sizeDelta = new Vector2(360f, 48f);

        feedbackBannerFillImg = bannerObj.GetComponent<Image>();
        feedbackBannerBorderImg = ApplyGlassSurface(bannerObj, colSurfaceElevated, colBorderSubtle, false);

        feedbackCanvasGroup = bannerObj.GetComponent<CanvasGroup>();
        feedbackCanvasGroup.alpha = 0f;
        feedbackCanvasGroup.blocksRaycasts = false;
        feedbackCanvasGroup.interactable = false;

        txtRt.SetParent(feedbackBannerRt, false);
        txtRt.SetAsLastSibling();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.pivot = new Vector2(0.5f, 0.5f);
        txtRt.offsetMin = new Vector2(22f, 4f);
        txtRt.offsetMax = new Vector2(-22f, -4f);
        txtRt.localScale = Vector3.one;

        feedbackText.margin = Vector4.zero;
        feedbackText.raycastTarget = false;
        feedbackText.richText = true;
        feedbackText.fontStyle = FontStyles.Bold;
        feedbackText.alignment = TextAlignmentOptions.Center;
        feedbackText.verticalAlignment = VerticalAlignmentOptions.Middle;
        feedbackText.textWrappingMode = TextWrappingModes.NoWrap;
        if (feedbackText.fontSize > 24f) feedbackText.fontSize = 19.5f;
        feedbackText.alpha = 1f;
        SharpenSingleTMP(feedbackText);

        BringGuessInputAboveTable();
    }

    private void UpdateDynamicAmbientColors()
    {
        if (!enableDynamicAlbumColors) return;

        currentAmbientColor = Color.Lerp(currentAmbientColor, targetAmbientColor, Time.deltaTime * 3.5f);

        if (ambientBackdropGlowImg != null)
        {
            ambientBackdropGlowImg.color = new Color(currentAmbientColor.r, currentAmbientColor.g, currentAmbientColor.b, 0.14f);
        }

        if (coverAmbientGlowImg != null)
        {
            float glowAlpha = (won || lost) ? 0.34f : 0.16f;
            coverAmbientGlowImg.color = new Color(currentAmbientColor.r, currentAmbientColor.g, currentAmbientColor.b, glowAlpha);
        }
    }

    private Color ExtractDominantAccentColor(Texture2D tex)
    {
        if (tex == null) return accentPrimaryColor;

        float rSum = 0f, gSum = 0f, bSum = 0f, weightSum = 0f;

        for (int y = 0; y < 12; y++)
        {
            for (int x = 0; x < 12; x++)
            {
                Color c = tex.GetPixelBilinear((x + 0.5f) / 12f, (y + 0.5f) / 12f);
                Color.RGBToHSV(c, out _, out float s, out float v);

                if (v < 0.22f || s < 0.22f) continue;

                float weight = s * v;
                rSum += c.r * weight;
                gSum += c.g * weight;
                bSum += c.b * weight;
                weightSum += weight;
            }
        }

        if (weightSum < 0.01f) return accentPrimaryColor;

        Color avg = new Color(rSum / weightSum, gSum / weightSum, bSum / weightSum, 1f);
        Color.RGBToHSV(avg, out float h, out float sat, out float val);
        return Color.HSVToRGB(h, Mathf.Clamp(sat, 0.45f, 0.82f), Mathf.Clamp(val, 0.72f, 0.96f));
    }

    private void UpdateInputPlaceholderText()
    {
        if (guessInputField == null || !(guessInputField.placeholder is TMP_Text placeholderTmp))
            return;

        SharpenSingleTMP(placeholderTmp);

        if (artistGuessedInThisRound && !string.IsNullOrEmpty(rawArtistName))
        {
            placeholderTmp.color = new Color(partialColor.r, partialColor.g, partialColor.b, 0.85f);
            placeholderTmp.text = $"{rawArtistName} — wpisz tytuł utworu...";
        }
        else
        {
            placeholderTmp.color = colTextSecondary;
            placeholderTmp.text = "Wpisz wykonawcę lub tytuł...";
        }
    }

    private void UpdateInputFocusVisuals()
    {
        if (guessInputField == null || guessInputBorderImg == null) return;

        bool activeFocus = guessInputField.isFocused && isLoaded && !won && !lost;
        Color targetBorder = activeFocus
            ? new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.55f)
            : new Color(1f, 1f, 1f, 0.15f);

        guessInputBorderImg.color = Color.Lerp(guessInputBorderImg.color, targetBorder, Time.deltaTime * 14f);
    }

    private void UpdateGuessButtonLabel()
    {
        if (guessActionBtnTmp == null && guessActionBtnLegacyText == null) return;

        string targetText;
        bool isPrimaryAction;

        if (won || lost)
        {
            targetText = "NAST.";
            isPrimaryAction = true;
        }
        else
        {
            bool hasInput = guessInputField != null && !string.IsNullOrWhiteSpace(guessInputField.text);
            if (hasInput)
            {
                targetText = "ZGADNIJ";
                isPrimaryAction = true;
            }
            else
            {
                targetText = "POMIŃ";
                isPrimaryAction = false;
            }
        }

        if (guessActionBtnImg != null)
        {
            guessActionBtnImg.color = isPrimaryAction
                ? accentPrimaryColor
                : new Color(0.11f, 0.125f, 0.185f, 0.94f);
        }

        if (guessActionBtnBorderImg != null)
        {
            guessActionBtnBorderImg.color = isPrimaryAction
                ? new Color(0.76f, 0.68f, 1.00f, 0.72f)
                : new Color(1f, 1f, 1f, 0.16f);
        }

        if (guessActionBtnTmp != null)
        {
            guessActionBtnTmp.text = targetText;
            guessActionBtnTmp.enableAutoSizing = false;
            guessActionBtnTmp.fontSize = 14.5f;
            guessActionBtnTmp.characterSpacing = 1.6f;
            guessActionBtnTmp.color = isPrimaryAction ? colTextPrimary : new Color(0.74f, 0.78f, 0.87f, 1f);
        }

        if (guessActionBtnLegacyText != null)
        {
            guessActionBtnLegacyText.text = targetText;
            guessActionBtnLegacyText.color = isPrimaryAction ? colTextPrimary : new Color(0.74f, 0.78f, 0.87f, 1f);
        }
    }

    // =========================================================================
}
