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
    // GŁÓWNA STYLIZACJA UI - UKŁAD "PONUTCE"
    // =========================================================================

    private void ApplyMinimalistThemeToUI()
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas == null && guessInputField != null)
            rootCanvas = guessInputField.GetComponentInParent<Canvas>();

        StripSceneBackgroundAndObjects(rootCanvas);
        BuildChristmasDecorations(rootCanvas);
        UpdateChristmasThemeState(true);


        if (guessInputField != null)
        {
            RectTransform inRt = guessInputField.GetComponent<RectTransform>();
            if (inRt != null)
            {
                inRt.anchoredPosition += new Vector2(0f, centralControlsOffsetY);
                inRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 46f);
            }

            guessInputBorderImg = ApplyGlassSurface(
                guessInputField.gameObject,
                new Color(0.095f, 0.108f, 0.168f, 0.96f),
                new Color(1f, 1f, 1f, 0.15f),
                false
            );

            guessInputField.customCaretColor = true;
            guessInputField.caretColor = accentPrimaryColor;
            guessInputField.caretWidth = 2;
            guessInputField.selectionColor = new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.35f);

            RectTransform textAreaRt = guessInputField.textViewport != null
                ? guessInputField.textViewport
                : (guessInputField.textComponent != null ? guessInputField.textComponent.rectTransform.parent as RectTransform : null);

            if (textAreaRt != null && textAreaRt != inRt)
            {
                textAreaRt.anchorMin = Vector2.zero;
                textAreaRt.anchorMax = Vector2.one;
                textAreaRt.offsetMin = new Vector2(16f, 4f);
                textAreaRt.offsetMax = new Vector2(-14f, -4f);
            }

            if (guessInputField.textComponent != null)
            {
                RectTransform tcRt = guessInputField.textComponent.rectTransform;
                if (tcRt != inRt)
                {
                    tcRt.offsetMin = Vector2.zero;
                    tcRt.offsetMax = Vector2.zero;
                }
                guessInputField.textComponent.color = colTextPrimary;
                guessInputField.textComponent.fontSize = 16.5f;
                guessInputField.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
                SharpenSingleTMP(guessInputField.textComponent);
            }

            if (guessInputField.placeholder is TMP_Text phTmp)
            {
                RectTransform phRt = phTmp.rectTransform;
                if (phRt != inRt)
                {
                    phRt.offsetMin = Vector2.zero;
                    phRt.offsetMax = Vector2.zero;
                }
                phTmp.fontSize = 16f;
                phTmp.fontStyle = FontStyles.Normal;
                phTmp.alignment = TextAlignmentOptions.MidlineLeft;
                SharpenSingleTMP(phTmp);
            }

            UpdateInputPlaceholderText();
        }

        if (rootCanvas != null)
        {
            TMP_Text[] allTexts = rootCanvas.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in allTexts)
            {
                if (t.text != null && t.text.ToLower().Contains("zgadnij piosenk"))
                {
                    t.gameObject.SetActive(false);
                }
            }

            Button[] allButtons = rootCanvas.GetComponentsInChildren<Button>(true);
            foreach (Button btn in allButtons)
            {
                TMP_Text btnText = btn.GetComponentInChildren<TMP_Text>(true);
                Text legacyText = btn.GetComponentInChildren<Text>(true);
                string rawLabel = btnText != null ? btnText.text : (legacyText != null ? legacyText.text : "");
                bool hasText = !string.IsNullOrWhiteSpace(rawLabel);

                if (!hasText || btn.name.ToLower().Contains("play"))
                {
                    btn.gameObject.SetActive(false);
                    continue;
                }

                if (rawLabel.Trim() == "->" || rawLabel.Trim() == "→" || btn.name.ToLower().Contains("next"))
                {
                    nextRoundSceneBtn = btn;
                    btn.gameObject.SetActive(false);
                    continue;
                }

                RectTransform btnRt = btn.GetComponent<RectTransform>();
                if (btnRt != null)
                {
                    btnRt.anchoredPosition += new Vector2(0f, centralControlsOffsetY);
                    btnRt.sizeDelta = new Vector2(btnRt.sizeDelta.x, 46f);
                }

                Image btnImg = btn.GetComponent<Image>();
                Image btnBorder = ApplyGlassSurface(
                    btn.gameObject,
                    new Color(0.11f, 0.125f, 0.185f, 0.94f),
                    new Color(1f, 1f, 1f, 0.16f),
                    false
                );

                if (btn.name.ToLower().Contains("guess") || rawLabel.ToUpper().Contains("ZGADNIJ") || rawLabel.ToUpper().Contains("POMI"))
                {
                    guessActionBtn = btn;
                    guessActionBtnTmp = btnText;
                    guessActionBtnLegacyText = legacyText;
                    guessActionBtnImg = btnImg;
                    guessActionBtnBorderImg = btnBorder;
                }

                ColorBlock cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.18f, 1.20f, 1.28f, 1f);
                cb.pressedColor = new Color(0.86f, 0.88f, 0.94f, 1f);
                cb.selectedColor = Color.white;
                cb.fadeDuration = 0.08f;
                btn.colors = cb;

                if (btnText != null)
                {
                    btnText.color = colTextPrimary;
                    btnText.fontStyle = FontStyles.Bold;
                    btnText.characterSpacing = 1.2f;
                    SharpenSingleTMP(btnText);
                }
                if (legacyText != null)
                {
                    legacyText.color = colTextPrimary;
                    legacyText.fontStyle = FontStyle.Bold;
                }
            }

            LayoutInputFieldAndActionButton();
            CenterInputActionRow(rootCanvas);
        }

        if (playbackBar != null)
        {
            RectTransform pbRt = playbackBar.GetComponent<RectTransform>();
            if (pbRt != null) pbRt.anchoredPosition += new Vector2(0f, centralControlsOffsetY);
        }
        if (unlockedBar != null && (playbackBar == null || unlockedBar.transform != playbackBar.transform))
        {
            RectTransform ubRt = unlockedBar.GetComponent<RectTransform>();
            if (ubRt != null) ubRt.anchoredPosition += new Vector2(0f, centralControlsOffsetY);
        }
        if (timeBarLabel != null)
        {
            timeBarLabel.rectTransform.anchoredPosition += new Vector2(0f, centralControlsOffsetY);
        }

        Vector2 barCanvasPos = new Vector2(0f, -155f + centralControlsOffsetY);
        if (playbackBar != null || unlockedBar != null)
        {
            Slider refSlider = playbackBar != null ? playbackBar : unlockedBar;
            RectTransform barRt = refSlider.GetComponent<RectTransform>();
            if (rootCanvas != null && barRt != null)
            {
                barCanvasPos = GetPositionInCanvas(barRt, rootCanvas);
            }
        }

        // PLAY pozostaje na osi środka ekranu, a przyciski trybów są
        // rozmieszczone po jego prawej stronie, jak w pierwotnym układzie.
        if (rootCanvas != null)
        {
            barCanvasPos.x = 0f;
        }
        Vector2 playButtonCanvasPos = new Vector2(barCanvasPos.x, barCanvasPos.y + 236f);

        BuildPerfectProgressBar(rootCanvas, barCanvasPos);
        BuildProceduralPlayButtonAndVisualizer(rootCanvas, playButtonCanvasPos, barCanvasPos);
        BuildLoadingBannerCard(rootCanvas, playButtonCanvasPos);
        BuildReverseModeButton(rootCanvas);
        BuildEightBitModeButton(rootCanvas);
        BuildTopHeaderWithHorizontalStats(rootCanvas);
        BuildPlaylistSelectorMenu(rootCanvas);
        BuildVolumeSliderWidget(rootCanvas);
        BuildQuitApplicationButton(rootCanvas);
        BuildStatsTriggerAndModal(rootCanvas);
        BuildGuessHistoryTable(rootCanvas, barCanvasPos);
        SetupFeedbackBannerCard();
        StyleBottomAndTitleTexts();
        SetupAlbumCoverPresentation();
    }

    private void LayoutInputFieldAndActionButton()
    {
        if (guessInputField == null || guessActionBtn == null) return;

        RectTransform inRt = guessInputField.GetComponent<RectTransform>();
        RectTransform actionRt = guessActionBtn.GetComponent<RectTransform>();
        RectTransform commonParent = inRt.parent as RectTransform;
        RectTransform actionParent = actionRt.parent as RectTransform;
        if (commonParent == null || actionParent == null) return;

        inRt.localScale = Vector3.one;
        actionRt.localScale = Vector3.one;

        Vector3[] inCorners = new Vector3[4];
        Vector3[] actionCorners = new Vector3[4];
        inRt.GetWorldCorners(inCorners);
        actionRt.GetWorldCorners(actionCorners);

        float inLeftX = commonParent.InverseTransformPoint(inCorners[0]).x;
        float inRightX = commonParent.InverseTransformPoint(inCorners[2]).x;
        float actionLeftX = commonParent.InverseTransformPoint(actionCorners[0]).x;
        float actionRightX = commonParent.InverseTransformPoint(actionCorners[2]).x;

        float measuredWidth = Mathf.Max(inRightX, actionRightX) - Mathf.Min(inLeftX, actionLeftX);
        float baseBarWidth = customBarContainer != null ? customBarContainer.sizeDelta.x : 590f;
        float totalRowWidth = Mathf.Max(measuredWidth, baseBarWidth + 64f);

        float rowCenterX = (Mathf.Min(inLeftX, actionLeftX) + Mathf.Max(inRightX, actionRightX)) * 0.5f;
        float rowLeftX = rowCenterX - totalRowWidth * 0.5f;

        float gap = Mathf.Clamp(inputButtonGap, 6f, 40f);
        float targetBtnWidth = Mathf.Clamp(actionButtonWidth, 124f, totalRowWidth * 0.30f);
        float targetInputWidth = Mathf.Max(240f, totalRowWidth - targetBtnWidth - gap);
        float targetHeight = 48f;

        // 1. Pole wpisywania
        inRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetInputWidth);
        inRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetHeight);
        inRt.GetWorldCorners(inCorners);
        float newInLeftX = commonParent.InverseTransformPoint(inCorners[0]).x;
        inRt.anchoredPosition += new Vector2(rowLeftX - newInLeftX, 0f);

        // 2. Przycisk akcji (identyczna wysokość i wyrównana oś pionowa)
        float desiredActionLeftInCommon = rowLeftX + targetInputWidth + gap;
        Vector3 desiredActionLeftWorld = commonParent.TransformPoint(new Vector3(desiredActionLeftInCommon, 0f, 0f));
        float desiredActionLeftInOwnParent = actionParent.InverseTransformPoint(desiredActionLeftWorld).x;

        actionRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetBtnWidth);
        actionRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetHeight);
        actionRt.GetWorldCorners(actionCorners);
        float ownActionLeftX = actionParent.InverseTransformPoint(actionCorners[0]).x;
        actionRt.anchoredPosition += new Vector2(desiredActionLeftInOwnParent - ownActionLeftX, 0f);

        inRt.GetWorldCorners(inCorners);
        float inBottomY = commonParent.InverseTransformPoint(inCorners[0]).y;
        float inTopY = commonParent.InverseTransformPoint(inCorners[2]).y;

        actionRt.GetWorldCorners(actionCorners);
        float actionBottomY = commonParent.InverseTransformPoint(actionCorners[0]).y;
        float actionTopY = commonParent.InverseTransformPoint(actionCorners[2]).y;
        float deltaYInCommon = ((inBottomY + inTopY) * 0.5f) - ((actionBottomY + actionTopY) * 0.5f);

        Vector3 worldDeltaY = commonParent.TransformVector(new Vector3(0f, deltaYInCommon, 0f));
        Vector3 localDeltaY = actionParent.InverseTransformVector(worldDeltaY);
        actionRt.anchoredPosition += new Vector2(localDeltaY.x, localDeltaY.y);
    }

    private void CenterInputActionRow(Canvas rootCanvas)
    {
        if (rootCanvas == null || guessInputField == null || guessActionBtn == null) return;

        RectTransform canvasRt = rootCanvas.GetComponent<RectTransform>();
        if (canvasRt == null) return;

        List<RectTransform> rowElements = new List<RectTransform>();
        RectTransform inputRt = guessInputField.GetComponent<RectTransform>();
        RectTransform actionRt = guessActionBtn.GetComponent<RectTransform>();
        if (inputRt != null) rowElements.Add(inputRt);
        if (actionRt != null) rowElements.Add(actionRt);
        if (nextRoundSceneBtn != null && nextRoundSceneBtn.gameObject.activeInHierarchy)
        {
            RectTransform nextRt = nextRoundSceneBtn.GetComponent<RectTransform>();
            if (nextRt != null) rowElements.Add(nextRt);
        }

        if (rowElements.Count == 0) return;

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        Vector3[] corners = new Vector3[4];
        foreach (RectTransform element in rowElements)
        {
            element.GetWorldCorners(corners);
            for (int i = 0; i < corners.Length; i++)
            {
                float x = canvasRt.InverseTransformPoint(corners[i]).x;
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
            }
        }

        if (maxX <= minX) return;
        float deltaCanvasX = canvasRt.rect.center.x - (minX + maxX) * 0.5f;
        if (Mathf.Abs(deltaCanvasX) < 0.5f) return;

        foreach (RectTransform element in rowElements)
        {
            RectTransform parentRt = element.parent as RectTransform;
            if (parentRt == null) continue;

            Vector3 worldDelta = canvasRt.TransformVector(new Vector3(deltaCanvasX, 0f, 0f));
            Vector3 parentLocalDelta = parentRt.InverseTransformVector(worldDelta);
            element.anchoredPosition += new Vector2(parentLocalDelta.x, parentLocalDelta.y);
        }
    }

    private void StretchRectTransformFullScreen(RectTransform rt, Transform canvasTransform, float bleed = 80f)
    {
        if (rt == null) return;

        if (canvasTransform != null && rt.parent != canvasTransform)
        {
            rt.SetParent(canvasTransform, false);
        }

        rt.SetAsFirstSibling();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(-bleed, -bleed);
        rt.offsetMax = new Vector2(bleed, bleed);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    private void StripSceneBackgroundAndObjects(Canvas rootCanvas)
    {
        if (Camera.main != null)
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = colBackdropObsidian;
        }

        SpriteRenderer[] sceneSprites = FindObjectsByType<SpriteRenderer>();
        foreach (var sr in sceneSprites)
        {
            sr.gameObject.SetActive(false);
        }

        MeshRenderer[] sceneMeshes = FindObjectsByType<MeshRenderer>();
        foreach (var mr in sceneMeshes)
        {
            mr.gameObject.SetActive(false);
        }

        Transform canvasTransform = rootCanvas != null ? rootCanvas.transform : null;

        if (backgroundImage != null)
        {
            Image bgImg = backgroundImage.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.sprite = backdropGradientSprite;
                bgImg.type = Image.Type.Simple;
                bgImg.color = Color.white;
                bgImg.raycastTarget = false;
            }
            StretchRectTransformFullScreen(backgroundImage, canvasTransform, 80f);
            backgroundStartPos = backgroundImage.anchoredPosition;
        }

        if (rootCanvas != null)
        {
            Image[] allImages = rootCanvas.GetComponentsInChildren<Image>(true);
            foreach (Image img in allImages)
            {
                if (img == null || img == flashOverlay) continue;
                if (backgroundImage != null && img.rectTransform == backgroundImage) continue;
                if (img.GetComponent<Button>() != null) continue;
                if (img.GetComponent<InputField>() != null || img.GetComponent<TMP_InputField>() != null) continue;
                if (img.GetComponentInParent<Slider>() != null) continue;

                string lowerName = img.gameObject.name.ToLower();
                Rect rect = img.rectTransform.rect;
                bool isLargeWallpaper = img.sprite != null && (rect.width >= 900f || rect.height >= 550f);
                bool isNamedBg = lowerName.Contains("bg") || lowerName.Contains("background") || lowerName.Contains("tlo") || lowerName.Contains("tło") || lowerName.Contains("wallpaper");

                if (isLargeWallpaper || isNamedBg)
                {
                    if (backgroundImage == null)
                    {
                        img.sprite = backdropGradientSprite;
                        img.type = Image.Type.Simple;
                        img.color = Color.white;
                        img.raycastTarget = false;

                        backgroundImage = img.rectTransform;
                        StretchRectTransformFullScreen(backgroundImage, canvasTransform, 80f);
                        backgroundStartPos = backgroundImage.anchoredPosition;
                    }
                    else
                    {
                        img.gameObject.SetActive(false);
                    }
                }
            }

            if (backgroundImage == null)
            {
                GameObject bgObj = new GameObject("MinimalistBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                bgObj.transform.SetParent(rootCanvas.transform, false);

                backgroundImage = bgObj.GetComponent<RectTransform>();
                StretchRectTransformFullScreen(backgroundImage, canvasTransform, 80f);
                backgroundStartPos = backgroundImage.anchoredPosition;

                Image bgImg = bgObj.GetComponent<Image>();
                bgImg.sprite = backdropGradientSprite;
                bgImg.type = Image.Type.Simple;
                bgImg.color = Color.white;
                bgImg.raycastTarget = false;
            }

            if (ambientBackdropGlowImg == null)
            {
                GameObject glowObj = new GameObject("AmbientSpotlightGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                glowObj.transform.SetParent(backgroundImage, false);
                glowObj.transform.SetAsFirstSibling();

                RectTransform gRt = glowObj.GetComponent<RectTransform>();
                gRt.anchorMin = Vector2.zero;
                gRt.anchorMax = Vector2.one;
                gRt.pivot = new Vector2(0.5f, 0.5f);
                gRt.offsetMin = Vector2.zero;
                gRt.offsetMax = Vector2.zero;

                ambientBackdropGlowImg = glowObj.GetComponent<Image>();
                ambientBackdropGlowImg.sprite = radialGlowSprite;
                ambientBackdropGlowImg.color = new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.14f);
                ambientBackdropGlowImg.raycastTarget = false;
            }
        }
    }

    private Vector2 GetPositionInCanvas(RectTransform target, Canvas rootCanvas)
    {
        if (target == null || rootCanvas == null) return Vector2.zero;
        RectTransform canvasRt = rootCanvas.GetComponent<RectTransform>();
        Vector3 worldCenter = target.TransformPoint(target.rect.center);
        Vector3 localInCanvas = canvasRt.InverseTransformPoint(worldCenter);
        return new Vector2(localInCanvas.x, localInCanvas.y);
    }

    // =========================================================================
    // TABELKA 5 PRÓB POD POLEM WPISYWANIA
    // =========================================================================

    private void BringGuessInputAboveTable()
    {
        if (guessInputField == null) return;

        Canvas rootCanvas = guessInputField.GetComponentInParent<Canvas>();
        if (rootCanvas == null) return;

        Transform current = guessInputField.transform;
        while (current.parent != null && current.parent != rootCanvas.transform)
        {
            current = current.parent;
        }

        if (current != null && current.parent == rootCanvas.transform)
        {
            current.SetAsLastSibling();
        }
        else
        {
            guessInputField.transform.SetAsLastSibling();
        }

        if (dropdownPanel != null)
        {
            dropdownPanel.transform.SetAsLastSibling();
        }

        if (isStatsModalOpen && statsModalBackdropObj != null)
        {
            statsModalBackdropObj.transform.SetAsLastSibling();
        }
    }

    private void BuildGuessHistoryTable(Canvas rootCanvas, Vector2 barCanvasPos)
    {
        if (rootCanvas == null) return;

        RectTransform canvasRt = rootCanvas.GetComponent<RectTransform>();
        float tableCenterX = barCanvasPos.x;
        float tableWidth = customBarContainer != null ? customBarContainer.sizeDelta.x + 64f : 654f;
        float tableTopY = barCanvasPos.y - 98f;

        List<RectTransform> inputRowElements = new List<RectTransform>();
        if (guessInputField != null) inputRowElements.Add(guessInputField.GetComponent<RectTransform>());
        if (guessActionBtn != null) inputRowElements.Add(guessActionBtn.GetComponent<RectTransform>());
        if (nextRoundSceneBtn != null && nextRoundSceneBtn.gameObject.activeSelf)
            inputRowElements.Add(nextRoundSceneBtn.GetComponent<RectTransform>());

        Vector3[] corners = new Vector3[4];
        if (inputRowElements.Count > 0)
        {
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;

            foreach (RectTransform rt in inputRowElements)
            {
                if (rt == null) continue;
                rt.GetWorldCorners(corners);
                for (int c = 0; c < 4; c++)
                {
                    Vector3 localPt = canvasRt.InverseTransformPoint(corners[c]);
                    if (localPt.x < minX) minX = localPt.x;
                    if (localPt.x > maxX) maxX = localPt.x;
                    if (localPt.y < minY) minY = localPt.y;
                }
            }

            if (maxX > minX)
            {
                tableCenterX = (minX + maxX) * 0.5f;
                tableWidth = Mathf.Clamp(maxX - minX, 460f, 820f);
                tableTopY = minY - 12f;
            }
        }

        int totalRows = playTimes.Length;
        float rowSpacing = 6f;
        float rowHeight = 46f;

        // Zostawia ok. 95 px poniżej tabeli na odstęp i baner komunikatu nad dolną krawędzią ekranu
        float minAllowedBottomY = -canvasRt.rect.height * 0.5f + 95f;
        float maxTableHeight = tableTopY - minAllowedBottomY;
        if (maxTableHeight > 140f)
        {
            float maxRowH = (maxTableHeight - (totalRows - 1) * rowSpacing) / totalRows;
            rowHeight = Mathf.Clamp(rowHeight, 36f, Mathf.Max(36f, maxRowH));
        }

        float totalHeight = totalRows * rowHeight + (totalRows - 1) * rowSpacing;

        GameObject tableObj = new GameObject("GuessHistoryTable", typeof(RectTransform), typeof(VerticalLayoutGroup));
        tableObj.transform.SetParent(rootCanvas.transform, false);

        guessTableRootRt = tableObj.GetComponent<RectTransform>();
        guessTableRootRt.anchorMin = new Vector2(0.5f, 0.5f);
        guessTableRootRt.anchorMax = new Vector2(0.5f, 0.5f);
        guessTableRootRt.pivot = new Vector2(0.5f, 1f);
        guessTableRootRt.anchoredPosition = new Vector2(tableCenterX, tableTopY);
        guessTableRootRt.sizeDelta = new Vector2(tableWidth, totalHeight);

        VerticalLayoutGroup vlg = tableObj.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(0, 0, 0, 0);
        vlg.spacing = rowSpacing;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        guessAttemptRows.Clear();

        for (int i = 0; i < totalRows; i++)
        {
            GameObject rowObj = new GameObject($"GuessRow_{i + 1}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            rowObj.transform.SetParent(guessTableRootRt, false);

            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(tableWidth, rowHeight);

            Image rowBg = rowObj.GetComponent<Image>();
            rowBg.raycastTarget = false;
            Image rowBorder = ApplyGlassSurface(rowObj, new Color(0.07f, 0.08f, 0.12f, 0.68f), new Color(1f, 1f, 1f, 0.07f), false);

            GameObject idxObj = new GameObject("AttemptNumber", typeof(RectTransform), typeof(TextMeshProUGUI));
            idxObj.transform.SetParent(rowObj.transform, false);
            RectTransform idxRt = idxObj.GetComponent<RectTransform>();
            idxRt.anchorMin = new Vector2(0f, 0f);
            idxRt.anchorMax = new Vector2(0f, 1f);
            idxRt.pivot = new Vector2(0f, 0.5f);
            idxRt.anchoredPosition = new Vector2(16f, 0f);
            idxRt.sizeDelta = new Vector2(28f, 0f);

            TextMeshProUGUI idxTmp = idxObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) idxTmp.font = runtimeCrispFont;
            idxTmp.text = $"{i + 1}";
            idxTmp.fontSize = 14f;
            idxTmp.fontStyle = FontStyles.Bold;
            idxTmp.color = new Color(0.45f, 0.50f, 0.62f, 0.90f);
            idxTmp.alignment = TextAlignmentOptions.MidlineLeft;
            idxTmp.raycastTarget = false;
            SharpenSingleTMP(idxTmp);

            GameObject guessTxtObj = new GameObject("GuessText", typeof(RectTransform), typeof(TextMeshProUGUI));
            guessTxtObj.transform.SetParent(rowObj.transform, false);
            RectTransform gRt = guessTxtObj.GetComponent<RectTransform>();
            gRt.anchorMin = Vector2.zero;
            gRt.anchorMax = Vector2.one;
            gRt.offsetMin = new Vector2(46f, 2f);
            gRt.offsetMax = new Vector2(-64f, -2f);

            TextMeshProUGUI guessTmp = guessTxtObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) guessTmp.font = runtimeCrispFont;
            guessTmp.text = "—";
            guessTmp.fontSize = 15f;
            guessTmp.color = new Color(0.32f, 0.36f, 0.46f, 0.75f);
            guessTmp.alignment = TextAlignmentOptions.MidlineLeft;
            guessTmp.textWrappingMode = TextWrappingModes.NoWrap;
            guessTmp.overflowMode = TextOverflowModes.Ellipsis;
            guessTmp.richText = true;
            guessTmp.raycastTarget = false;
            SharpenSingleTMP(guessTmp);

            GameObject stageObj = new GameObject("StageTimeTag", typeof(RectTransform), typeof(TextMeshProUGUI));
            stageObj.transform.SetParent(rowObj.transform, false);
            RectTransform sRt = stageObj.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(1f, 0f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.pivot = new Vector2(1f, 0.5f);
            sRt.anchoredPosition = new Vector2(-16f, 0f);
            sRt.sizeDelta = new Vector2(44f, 0f);

            TextMeshProUGUI stageTmp = stageObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) stageTmp.font = runtimeCrispFont;
            stageTmp.text = $"{playTimes[i]:0.#}s";
            stageTmp.fontSize = 13f;
            stageTmp.fontStyle = FontStyles.Bold;
            stageTmp.color = new Color(0.42f, 0.46f, 0.58f, 0.72f);
            stageTmp.alignment = TextAlignmentOptions.MidlineRight;
            stageTmp.raycastTarget = false;
            SharpenSingleTMP(stageTmp);

            guessAttemptRows.Add(new GuessAttemptRowUI
            {
                rowObj = rowObj,
                bgImg = rowBg,
                borderImg = rowBorder,
                indexTmp = idxTmp,
                guessTmp = guessTmp,
                stageTmp = stageTmp
            });
        }

        BringGuessInputAboveTable();
    }

    private enum GuessRowVisualState
    {
        Empty,
        Skipped,
        WrongAttempt,
        PartialArtist,
        WonGreen,
        FinalLostRed
    }

    private void SetGuessAttemptRow(int attemptIndex, string displayValue, GuessRowVisualState state)
    {
        displayValue = FormatSpecialGlyphsForTMP(displayValue);

        if (attemptIndex < 0 || attemptIndex >= guessAttemptRows.Count) return;

        GuessAttemptRowUI row = guessAttemptRows[attemptIndex];
        if (row == null) return;

        switch (state)
        {
            case GuessRowVisualState.Empty:
                row.bgImg.color = new Color(0.07f, 0.08f, 0.12f, 0.68f);
                row.borderImg.color = new Color(1f, 1f, 1f, 0.07f);
                row.indexTmp.color = new Color(0.45f, 0.50f, 0.62f, 0.90f);
                row.guessTmp.fontStyle = FontStyles.Normal;
                row.guessTmp.color = new Color(0.32f, 0.36f, 0.46f, 0.75f);
                row.guessTmp.text = "—";
                row.stageTmp.color = new Color(0.42f, 0.46f, 0.58f, 0.72f);
                break;

            case GuessRowVisualState.Skipped:
                row.bgImg.color = new Color(0.085f, 0.095f, 0.135f, 0.86f);
                row.borderImg.color = new Color(1f, 1f, 1f, 0.10f);
                row.indexTmp.color = colTextSecondary;
                row.guessTmp.fontStyle = FontStyles.Italic;
                row.guessTmp.color = new Color(0.56f, 0.60f, 0.70f, 0.95f);
                row.guessTmp.text = "Pominięto";
                row.stageTmp.color = colTextSecondary;
                break;

            case GuessRowVisualState.WrongAttempt:
                row.bgImg.color = new Color(0.11f, 0.095f, 0.135f, 0.90f);
                row.borderImg.color = new Color(1f, 1f, 1f, 0.13f);
                row.indexTmp.color = colTextPrimary;
                row.guessTmp.fontStyle = FontStyles.Normal;
                row.guessTmp.color = new Color(0.82f, 0.85f, 0.92f, 1f);
                row.guessTmp.text = displayValue;
                row.stageTmp.color = colTextSecondary;
                break;

            case GuessRowVisualState.PartialArtist:
                row.bgImg.color = new Color(0.16f, 0.14f, 0.08f, 0.92f);
                row.borderImg.color = new Color(partialColor.r, partialColor.g, partialColor.b, 0.45f);
                row.indexTmp.color = partialColor;
                row.guessTmp.fontStyle = FontStyles.Bold;
                row.guessTmp.color = partialColor;
                row.guessTmp.text = displayValue;
                row.stageTmp.color = partialColor;
                break;

            case GuessRowVisualState.WonGreen:
                row.bgImg.color = new Color(0.06f, 0.18f, 0.13f, 0.95f);
                row.borderImg.color = new Color(correctColor.r, correctColor.g, correctColor.b, 0.68f);
                row.indexTmp.color = correctColor;
                row.guessTmp.fontStyle = FontStyles.Bold;
                row.guessTmp.color = correctColor;
                row.guessTmp.text = displayValue;
                row.stageTmp.color = correctColor;
                break;

            case GuessRowVisualState.FinalLostRed:
                row.bgImg.color = new Color(0.19f, 0.07f, 0.09f, 0.95f);
                row.borderImg.color = new Color(wrongColor.r, wrongColor.g, wrongColor.b, 0.68f);
                row.indexTmp.color = wrongColor;
                row.guessTmp.fontStyle = FontStyles.Bold;
                row.guessTmp.color = wrongColor;
                row.guessTmp.text = displayValue;
                row.stageTmp.color = wrongColor;
                break;
        }
    }

    private void ResetGuessHistoryTable()
    {
        for (int i = 0; i < guessAttemptRows.Count; i++)
        {
            SetGuessAttemptRow(i, "—", GuessRowVisualState.Empty);
        }
    }
}
