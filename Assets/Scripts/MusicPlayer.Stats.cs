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
    // STATYSTYKI GRACZA I PANEL PODSUMOWANIA (MIDNIGHT GLASS)
    // =========================================================================

    private void LoadPlayerStats()
    {
        string rawJson = PlayerPrefs.GetString(STATS_PREFS_KEY, "");
        if (!string.IsNullOrEmpty(rawJson))
        {
            try
            {
                PlayerStatsData loaded = JsonUtility.FromJson<PlayerStatsData>(rawJson);
                if (loaded != null)
                {
                    playerStats = loaded;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[STATS] Nie udało się odczytać statystyk: {ex.Message}");
            }
        }

        if (playerStats.winsByAttempt == null || playerStats.winsByAttempt.Length != playTimes.Length)
        {
            playerStats.winsByAttempt = new int[playTimes.Length];
        }
        if (playerStats.playlistCounts == null)
        {
            playerStats.playlistCounts = new List<PlaylistStatEntry>();
        }
    }

    private void SavePlayerStats()
    {
        try
        {
            string json = JsonUtility.ToJson(playerStats);
            PlayerPrefs.SetString(STATS_PREFS_KEY, json);
            PlayerPrefs.Save();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[STATS] Nie udało się zapisać statystyk: {ex.Message}");
        }
    }

    private void RecordRoundResultInStats(bool wasWon, int attemptIdx, int pointsEarned)
    {
        playerStats.totalGamesPlayed++;

        string plKey = string.IsNullOrWhiteSpace(targetPlaylistName) ? "Nieznana" : targetPlaylistName.Trim();
        PlaylistStatEntry plEntry = playerStats.playlistCounts.Find(p =>
            string.Equals(p.name, plKey, System.StringComparison.OrdinalIgnoreCase));

        if (plEntry == null)
        {
            plEntry = new PlaylistStatEntry { name = plKey, count = 0 };
            playerStats.playlistCounts.Add(plEntry);
        }
        plEntry.count++;

        if (wasWon)
        {
            playerStats.totalGamesWon++;
            playerStats.totalScoreAccumulated += Mathf.Max(0, pointsEarned);

            if (currentStreak > playerStats.bestStreak)
            {
                playerStats.bestStreak = currentStreak;
            }

            int clampedIdx = Mathf.Clamp(attemptIdx, 0, playerStats.winsByAttempt.Length - 1);
            playerStats.winsByAttempt[clampedIdx]++;

            float timeSec = playTimes[clampedIdx];
            if (playerStats.fastestGuessSeconds < 0f || timeSec <= playerStats.fastestGuessSeconds)
            {
                playerStats.fastestGuessSeconds = timeSec;
                playerStats.fastestSongDisplay = $"{rawArtistName} - {rawSongTitle}";
            }

            if (reverseModeEnabled) playerStats.reverseWins++;
            if (eightBitModeEnabled) playerStats.eightBitWins++;
        }

        SavePlayerStats();

        if (isStatsModalOpen)
        {
            RefreshStatsModalUI();
        }
    }

    private void BuildStatsTriggerAndModal(Canvas rootCanvas)
    {
        if (rootCanvas == null || statsModalBackdropObj != null) return;

        // 1. Przycisk "STATYSTYKI" w prawym górnym rogu (symetrycznie do menu playlisty)
        GameObject trigObj = new GameObject("StatsTriggerButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        trigObj.transform.SetParent(rootCanvas.transform, false);

        RectTransform trigRt = trigObj.GetComponent<RectTransform>();
        trigRt.anchorMin = new Vector2(1f, 1f);
        trigRt.anchorMax = new Vector2(1f, 1f);
        trigRt.pivot = new Vector2(1f, 1f);
        trigRt.anchoredPosition = new Vector2(-44f, -68f);
        trigRt.sizeDelta = new Vector2(214f, 64f);

        ApplyGlassSurface(trigObj, colSurfaceDark, new Color(1f, 1f, 1f, 0.14f), false);

        Button trigBtn = trigObj.GetComponent<Button>();
        ColorBlock cb = trigBtn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.20f, 1.22f, 1.30f, 1f);
        cb.pressedColor = new Color(0.86f, 0.88f, 0.94f, 1f);
        cb.selectedColor = Color.white;
        cb.fadeDuration = 0.08f;
        trigBtn.colors = cb;
        trigBtn.onClick.AddListener(ToggleStatsModal);

        // Ikona 3 słupków wykresu wewnątrz przycisku
        GameObject iconHolder = new GameObject("StatsBarsIcon", typeof(RectTransform));
        iconHolder.transform.SetParent(trigObj.transform, false);
        RectTransform ihRt = iconHolder.GetComponent<RectTransform>();
        ihRt.anchorMin = new Vector2(0f, 0.5f);
        ihRt.anchorMax = new Vector2(0f, 0.5f);
        ihRt.pivot = new Vector2(0f, 0.5f);
        ihRt.anchoredPosition = new Vector2(18f, 0f);
        ihRt.sizeDelta = new Vector2(28f, 26f);

        float[] iconHeights = { 12f, 22f, 16f };
        Color[] iconCols =
        {
            new Color(0.45f, 0.65f, 1.00f, 0.95f),
            accentPrimaryColor,
            new Color(0.18f, 0.88f, 0.54f, 0.95f)
        };
        for (int b = 0; b < 3; b++)
        {
            GameObject barObj = new GameObject($"IconBar_{b}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            barObj.transform.SetParent(iconHolder.transform, false);
            RectTransform bRt = barObj.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0f);
            bRt.anchorMax = new Vector2(0f, 0f);
            bRt.pivot = new Vector2(0f, 0f);
            bRt.anchoredPosition = new Vector2(b * 9f, 2f);
            bRt.sizeDelta = new Vector2(6f, iconHeights[b]);

            Image bImg = barObj.GetComponent<Image>();
            bImg.sprite = pillFillSprite;
            bImg.type = Image.Type.Sliced;
            bImg.color = iconCols[b];
            bImg.raycastTarget = false;
        }

        GameObject trigTxtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        trigTxtObj.transform.SetParent(trigObj.transform, false);
        trigTxtObj.transform.SetAsLastSibling();
        RectTransform ttRt = trigTxtObj.GetComponent<RectTransform>();
        ttRt.anchorMin = Vector2.zero;
        ttRt.anchorMax = Vector2.one;
        ttRt.offsetMin = new Vector2(56f, 4f);
        ttRt.offsetMax = new Vector2(-14f, -4f);

        TextMeshProUGUI trigTmp = trigTxtObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) trigTmp.font = runtimeCrispFont;
        trigTmp.text = "<size=72%><color=#7D8599>PROFIL</color></size>\n<b>STATYSTYKI</b>";
        trigTmp.fontSize = 16.5f;
        trigTmp.color = colTextPrimary;
        trigTmp.alignment = TextAlignmentOptions.MidlineLeft;
        trigTmp.textWrappingMode = TextWrappingModes.NoWrap;
        trigTmp.richText = true;
        trigTmp.raycastTarget = false;
        SharpenSingleTMP(trigTmp);

        // 2. Pełnoekranowe przyciemnione tło
        statsModalBackdropObj = new GameObject("StatsModalBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        statsModalBackdropObj.transform.SetParent(rootCanvas.transform, false);

        RectTransform bdRt = statsModalBackdropObj.GetComponent<RectTransform>();
        bdRt.anchorMin = Vector2.zero;
        bdRt.anchorMax = Vector2.one;
        bdRt.offsetMin = Vector2.zero;
        bdRt.offsetMax = Vector2.zero;

        Image bdImg = statsModalBackdropObj.GetComponent<Image>();
        bdImg.color = new Color(0.015f, 0.018f, 0.032f, 0.84f);

        Button bdCloseBtn = statsModalBackdropObj.GetComponent<Button>();
        bdCloseBtn.transition = Selectable.Transition.None;
        bdCloseBtn.onClick.AddListener(() => SetStatsModalOpen(false));

        // 3. Główna karta modalna
        GameObject cardObj = new GameObject("StatsModalCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cardObj.transform.SetParent(statsModalBackdropObj.transform, false);

        statsModalCardRt = cardObj.GetComponent<RectTransform>();
        statsModalCardRt.anchorMin = new Vector2(0.5f, 0.5f);
        statsModalCardRt.anchorMax = new Vector2(0.5f, 0.5f);
        statsModalCardRt.pivot = new Vector2(0.5f, 0.5f);
        statsModalCardRt.anchoredPosition = Vector2.zero;
        statsModalCardRt.sizeDelta = new Vector2(780f, 704f);

        ApplyGlassSurface(cardObj, new Color(0.075f, 0.086f, 0.132f, 0.99f), new Color(1f, 1f, 1f, 0.16f), false);

        // Nagłówek okna statystyk
        GameObject headerObj = new GameObject("ModalTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        headerObj.transform.SetParent(statsModalCardRt, false);
        RectTransform hRt = headerObj.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.anchoredPosition = new Vector2(0f, -22f);
        hRt.sizeDelta = new Vector2(-64f, 44f);

        TextMeshProUGUI modalTitleTmp = headerObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) modalTitleTmp.font = runtimeCrispFont;
        modalTitleTmp.text = "STATYSTYKI GRACZA";
        modalTitleTmp.fontSize = 24f;
        modalTitleTmp.fontStyle = FontStyles.Bold;
        modalTitleTmp.characterSpacing = 4.5f;
        modalTitleTmp.color = colTextPrimary;
        modalTitleTmp.alignment = TextAlignmentOptions.MidlineLeft;
        modalTitleTmp.raycastTarget = false;
        SharpenSingleTMP(modalTitleTmp);

        // Przycisk Resetuj statystyki
        GameObject resetObj = new GameObject("ResetStatsButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        resetObj.transform.SetParent(statsModalCardRt, false);
        RectTransform rRt = resetObj.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(1f, 1f);
        rRt.anchorMax = new Vector2(1f, 1f);
        rRt.pivot = new Vector2(1f, 1f);
        rRt.anchoredPosition = new Vector2(-84f, -24f);
        rRt.sizeDelta = new Vector2(128f, 38f);

        statsResetBtnBg = resetObj.GetComponent<Image>();
        ApplyGlassSurface(resetObj, new Color(0.14f, 0.10f, 0.13f, 0.95f), new Color(wrongColor.r, wrongColor.g, wrongColor.b, 0.35f), true);

        GameObject rTxtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        rTxtObj.transform.SetParent(resetObj.transform, false);
        rTxtObj.transform.SetAsLastSibling();
        RectTransform rtTxtRt = rTxtObj.GetComponent<RectTransform>();
        rtTxtRt.anchorMin = Vector2.zero;
        rtTxtRt.anchorMax = Vector2.one;
        rtTxtRt.offsetMin = new Vector2(8f, 2f);
        rtTxtRt.offsetMax = new Vector2(-8f, -2f);

        statsResetBtnTmp = rTxtObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) statsResetBtnTmp.font = runtimeCrispFont;
        statsResetBtnTmp.text = "RESETUJ";
        statsResetBtnTmp.fontSize = 12.5f;
        statsResetBtnTmp.fontStyle = FontStyles.Bold;
        statsResetBtnTmp.color = wrongColor;
        statsResetBtnTmp.alignment = TextAlignmentOptions.Center;
        statsResetBtnTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        statsResetBtnTmp.raycastTarget = false;
        SharpenSingleTMP(statsResetBtnTmp);

        Button resetBtn = resetObj.GetComponent<Button>();
        resetBtn.onClick.AddListener(OnResetStatsButtonClicked);

        // Przycisk Zamknij (X)
        GameObject closeObj = new GameObject("CloseModalButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        closeObj.transform.SetParent(statsModalCardRt, false);
        RectTransform cRt = closeObj.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(1f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(1f, 1f);
        cRt.anchoredPosition = new Vector2(-32f, -24f);
        cRt.sizeDelta = new Vector2(38f, 38f);

        ApplyGlassSurface(closeObj, colSurfaceElevated, colBorderSubtle, true);

        GameObject cTxtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        cTxtObj.transform.SetParent(closeObj.transform, false);
        cTxtObj.transform.SetAsLastSibling();
        RectTransform ctRt = cTxtObj.GetComponent<RectTransform>();
        ctRt.anchorMin = Vector2.zero;
        ctRt.anchorMax = Vector2.one;
        ctRt.offsetMin = Vector2.zero;
        ctRt.offsetMax = Vector2.zero;

        TextMeshProUGUI closeTmp = cTxtObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) closeTmp.font = runtimeCrispFont;
        closeTmp.text = "X";
        closeTmp.fontSize = 15f;
        closeTmp.fontStyle = FontStyles.Bold;
        closeTmp.color = colTextPrimary;
        closeTmp.alignment = TextAlignmentOptions.Center;
        closeTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        closeTmp.raycastTarget = false;
        SharpenSingleTMP(closeTmp);

        closeObj.GetComponent<Button>().onClick.AddListener(() => SetStatsModalOpen(false));

        // 4. Siatka 6 kafelków metryk (3 kolumny x 2 wiersze)
        statsMetricValueTmps.Clear();
        statsMetricSubTmps.Clear();

        string[] metricHeaders =
        {
            "ROZEGRANE UTWORY",
            "SKUTECZNOŚĆ",
            "REKORD SERII",
            "NAJSZYBSZY STRZAŁ",
            "ULUBIONA PLAYLISTA",
            "SUMA PUNKTÓW"
        };

        float cardW = 228f;
        float cardH = 104f;
        float gapX = 16f;
        float gapY = 14f;
        float startX = -cardW - gapX;
        float startY = 216f;

        for (int i = 0; i < 6; i++)
        {
            int col = i % 3;
            int row = i / 3;

            GameObject tileObj = new GameObject($"MetricTile_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            tileObj.transform.SetParent(statsModalCardRt, false);

            RectTransform tRt = tileObj.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 0.5f);
            tRt.anchorMax = new Vector2(0.5f, 0.5f);
            tRt.pivot = new Vector2(0.5f, 0.5f);
            tRt.anchoredPosition = new Vector2(startX + col * (cardW + gapX), startY - row * (cardH + gapY));
            tRt.sizeDelta = new Vector2(cardW, cardH);

            ApplyGlassSurface(tileObj, new Color(0.095f, 0.110f, 0.165f, 0.92f), colBorderSubtle, false);

            GameObject lblObj = new GameObject("Header", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(tileObj.transform, false);
            RectTransform lRt = lblObj.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 1f);
            lRt.anchorMax = new Vector2(1f, 1f);
            lRt.pivot = new Vector2(0.5f, 1f);
            lRt.anchoredPosition = new Vector2(0f, -12f);
            lRt.sizeDelta = new Vector2(-24f, 20f);

            TextMeshProUGUI hTmp = lblObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) hTmp.font = runtimeCrispFont;
            hTmp.text = metricHeaders[i];
            hTmp.fontSize = 11.5f;
            hTmp.fontStyle = FontStyles.Bold;
            hTmp.characterSpacing = 1.4f;
            hTmp.color = colTextSecondary;
            hTmp.alignment = TextAlignmentOptions.MidlineLeft;
            hTmp.raycastTarget = false;
            SharpenSingleTMP(hTmp);

            GameObject valObj = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            valObj.transform.SetParent(tileObj.transform, false);
            RectTransform vRt = valObj.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0f, 0.5f);
            vRt.anchorMax = new Vector2(1f, 0.5f);
            vRt.pivot = new Vector2(0.5f, 0.5f);
            vRt.anchoredPosition = new Vector2(0f, -4f);
            vRt.sizeDelta = new Vector2(-24f, 34f);

            TextMeshProUGUI vTmp = valObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) vTmp.font = runtimeCrispFont;
            vTmp.text = "0";
            vTmp.fontSize = 24f;
            vTmp.fontStyle = FontStyles.Bold;
            vTmp.color = colTextPrimary;
            vTmp.alignment = TextAlignmentOptions.MidlineLeft;
            vTmp.textWrappingMode = TextWrappingModes.NoWrap;
            vTmp.overflowMode = TextOverflowModes.Ellipsis;
            vTmp.raycastTarget = false;
            SharpenSingleTMP(vTmp);
            statsMetricValueTmps.Add(vTmp);

            GameObject subObj = new GameObject("Subtext", typeof(RectTransform), typeof(TextMeshProUGUI));
            subObj.transform.SetParent(tileObj.transform, false);
            RectTransform sRt = subObj.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 0f);
            sRt.pivot = new Vector2(0.5f, 0f);
            sRt.anchoredPosition = new Vector2(0f, 10f);
            sRt.sizeDelta = new Vector2(-24f, 18f);

            TextMeshProUGUI sTmp = subObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) sTmp.font = runtimeCrispFont;
            sTmp.text = "";
            sTmp.fontSize = 11.5f;
            sTmp.color = new Color(0.54f, 0.59f, 0.70f, 0.90f);
            sTmp.alignment = TextAlignmentOptions.MidlineLeft;
            sTmp.textWrappingMode = TextWrappingModes.NoWrap;
            sTmp.overflowMode = TextOverflowModes.Ellipsis;
            sTmp.raycastTarget = false;
            SharpenSingleTMP(sTmp);
            statsMetricSubTmps.Add(sTmp);
        }

        // 5. Rozkład trafień (paski dla 0.1s, 1s, 3s, 5s, 10s)
        GameObject distTitleObj = new GameObject("DistributionHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
        distTitleObj.transform.SetParent(statsModalCardRt, false);
        RectTransform dtRt = distTitleObj.GetComponent<RectTransform>();
        dtRt.anchorMin = new Vector2(0.5f, 0.5f);
        dtRt.anchorMax = new Vector2(0.5f, 0.5f);
        dtRt.pivot = new Vector2(0.5f, 0.5f);
        dtRt.anchoredPosition = new Vector2(0f, 20f);
        dtRt.sizeDelta = new Vector2(716f, 24f);

        TextMeshProUGUI distTitleTmp = distTitleObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) distTitleTmp.font = runtimeCrispFont;
        distTitleTmp.text = "ROZKŁAD ODGADNIĘĆ WEDŁUG CZASU";
        distTitleTmp.fontSize = 12.5f;
        distTitleTmp.fontStyle = FontStyles.Bold;
        distTitleTmp.characterSpacing = 1.8f;
        distTitleTmp.color = colTextSecondary;
        distTitleTmp.alignment = TextAlignmentOptions.MidlineLeft;
        distTitleTmp.raycastTarget = false;
        SharpenSingleTMP(distTitleTmp);

        statsAttemptBarFills.Clear();
        statsAttemptCountTmps.Clear();

        for (int a = 0; a < playTimes.Length; a++)
        {
            float rowY = -8f - a * 30f;

            GameObject rowObj = new GameObject($"AttemptDistRow_{a}", typeof(RectTransform));
            rowObj.transform.SetParent(statsModalCardRt, false);
            RectTransform rowRt = rowObj.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowRt.pivot = new Vector2(0.5f, 0.5f);
            rowRt.anchoredPosition = new Vector2(0f, rowY);
            rowRt.sizeDelta = new Vector2(716f, 24f);

            GameObject stageLbl = new GameObject("TimeTag", typeof(RectTransform), typeof(TextMeshProUGUI));
            stageLbl.transform.SetParent(rowRt, false);
            RectTransform slRt = stageLbl.GetComponent<RectTransform>();
            slRt.anchorMin = new Vector2(0f, 0.5f);
            slRt.anchorMax = new Vector2(0f, 0.5f);
            slRt.pivot = new Vector2(0f, 0.5f);
            slRt.anchoredPosition = Vector2.zero;
            slRt.sizeDelta = new Vector2(54f, 22f);

            TextMeshProUGUI slTmp = stageLbl.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) slTmp.font = runtimeCrispFont;
            slTmp.text = $"{playTimes[a]:0.#} s";
            slTmp.fontSize = 13.5f;
            slTmp.fontStyle = FontStyles.Bold;
            slTmp.color = colTextPrimary;
            slTmp.alignment = TextAlignmentOptions.MidlineLeft;
            slTmp.raycastTarget = false;
            SharpenSingleTMP(slTmp);

            GameObject trackObj = new GameObject("BarTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            trackObj.transform.SetParent(rowRt, false);
            RectTransform trRt = trackObj.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0f, 0.5f);
            trRt.anchorMax = new Vector2(1f, 0.5f);
            trRt.offsetMin = new Vector2(60f, -8f);
            trRt.offsetMax = new Vector2(-56f, 8f);

            Image trImg = trackObj.GetComponent<Image>();
            trImg.sprite = pillFillSprite;
            trImg.type = Image.Type.Sliced;
            trImg.color = new Color(1f, 1f, 1f, 0.06f);
            trImg.raycastTarget = false;

            GameObject fillObj = new GameObject("BarFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillObj.transform.SetParent(trRt, false);
            RectTransform fRt = fillObj.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;

            Image fImg = fillObj.GetComponent<Image>();
            fImg.sprite = vibrantBarGradientSprite;
            fImg.type = Image.Type.Filled;
            fImg.fillMethod = Image.FillMethod.Horizontal;
            fImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fImg.fillAmount = 0f;
            fImg.raycastTarget = false;
            statsAttemptBarFills.Add(fImg);

            GameObject cntLbl = new GameObject("CountTag", typeof(RectTransform), typeof(TextMeshProUGUI));
            cntLbl.transform.SetParent(rowRt, false);
            RectTransform clRt = cntLbl.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(1f, 0.5f);
            clRt.anchorMax = new Vector2(1f, 0.5f);
            clRt.pivot = new Vector2(1f, 0.5f);
            clRt.anchoredPosition = Vector2.zero;
            clRt.sizeDelta = new Vector2(46f, 22f);

            TextMeshProUGUI clTmp = cntLbl.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) clTmp.font = runtimeCrispFont;
            clTmp.text = "0";
            clTmp.fontSize = 13.5f;
            clTmp.fontStyle = FontStyles.Bold;
            clTmp.color = colTextSecondary;
            clTmp.alignment = TextAlignmentOptions.MidlineRight;
            clTmp.raycastTarget = false;
            SharpenSingleTMP(clTmp);
            statsAttemptCountTmps.Add(clTmp);
        }

        // 6. Sekcja Odznak / Osiągnięć (4 odznaki)
        GameObject badgeHeaderObj = new GameObject("BadgesHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
        badgeHeaderObj.transform.SetParent(statsModalCardRt, false);
        RectTransform bhRt = badgeHeaderObj.GetComponent<RectTransform>();
        bhRt.anchorMin = new Vector2(0.5f, 0.5f);
        bhRt.anchorMax = new Vector2(0.5f, 0.5f);
        bhRt.pivot = new Vector2(0.5f, 0.5f);
        bhRt.anchoredPosition = new Vector2(0f, -172f);
        bhRt.sizeDelta = new Vector2(716f, 24f);

        TextMeshProUGUI badgeHeaderTmp = badgeHeaderObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) badgeHeaderTmp.font = runtimeCrispFont;
        badgeHeaderTmp.text = "OSIĄGNIĘCIA";
        badgeHeaderTmp.fontSize = 12.5f;
        badgeHeaderTmp.fontStyle = FontStyles.Bold;
        badgeHeaderTmp.characterSpacing = 1.8f;
        badgeHeaderTmp.color = colTextSecondary;
        badgeHeaderTmp.alignment = TextAlignmentOptions.MidlineLeft;
        badgeHeaderTmp.raycastTarget = false;
        SharpenSingleTMP(badgeHeaderTmp);

        statsBadgeBorders.Clear();
        statsBadgeFills.Clear();
        statsBadgeStars.Clear();
        statsBadgeTmps.Clear();

        float badgeW = 168f;
        float badgeH = 92f;
        float badgeGap = 14f;
        float badgeStartX = -1.5f * (badgeW + badgeGap);

        for (int b = 0; b < 4; b++)
        {
            GameObject bObj = new GameObject($"AchievementBadge_{b}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bObj.transform.SetParent(statsModalCardRt, false);

            RectTransform bRt = bObj.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0.5f);
            bRt.anchorMax = new Vector2(0.5f, 0.5f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.anchoredPosition = new Vector2(badgeStartX + b * (badgeW + badgeGap), -238f);
            bRt.sizeDelta = new Vector2(badgeW, badgeH);

            Image bFill = bObj.GetComponent<Image>();
            Image bBorder = ApplyGlassSurface(bObj, new Color(0.08f, 0.09f, 0.13f, 0.85f), colBorderSubtle, false);
            statsBadgeFills.Add(bFill);
            statsBadgeBorders.Add(bBorder);

            GameObject starObj = new GameObject("StarIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            starObj.transform.SetParent(bObj.transform, false);
            RectTransform stRt = starObj.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(1f, 1f);
            stRt.anchorMax = new Vector2(1f, 1f);
            stRt.pivot = new Vector2(1f, 1f);
            stRt.anchoredPosition = new Vector2(-9f, -9f);
            stRt.sizeDelta = new Vector2(14f, 14f);

            Image starImg = starObj.GetComponent<Image>();
            starImg.sprite = starIconSprite;
            starImg.color = accentPrimaryColor;
            starImg.raycastTarget = false;
            starObj.SetActive(false);
            statsBadgeStars.Add(starImg);

            GameObject bTxtObj = new GameObject("BadgeText", typeof(RectTransform), typeof(TextMeshProUGUI));
            bTxtObj.transform.SetParent(bObj.transform, false);
            bTxtObj.transform.SetAsLastSibling();
            RectTransform btRt = bTxtObj.GetComponent<RectTransform>();
            btRt.anchorMin = Vector2.zero;
            btRt.anchorMax = Vector2.one;
            btRt.offsetMin = new Vector2(10f, 8f);
            btRt.offsetMax = new Vector2(-10f, -8f);

            TextMeshProUGUI bTmp = bTxtObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) bTmp.font = runtimeCrispFont;
            bTmp.fontSize = 12.5f;
            bTmp.color = colTextSecondary;
            bTmp.alignment = TextAlignmentOptions.Center;
            bTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            bTmp.richText = true;
            bTmp.raycastTarget = false;
            SharpenSingleTMP(bTmp);
            statsBadgeTmps.Add(bTmp);
        }

        statsModalBackdropObj.SetActive(false);
    }

    private void ApplyAchievementCardVisual(int idx, bool unlocked, string title, string desc, string progress, Color accent)
    {
        if (idx < 0 || idx >= statsBadgeTmps.Count) return;

        if (idx < statsBadgeStars.Count && statsBadgeStars[idx] != null)
        {
            statsBadgeStars[idx].gameObject.SetActive(unlocked);
            statsBadgeStars[idx].color = accent;
        }

        if (unlocked)
        {
            statsBadgeFills[idx].color = new Color(accent.r * 0.16f + 0.06f, accent.g * 0.16f + 0.07f, accent.b * 0.16f + 0.10f, 0.96f);
            statsBadgeBorders[idx].color = new Color(accent.r, accent.g, accent.b, 0.62f);
            statsBadgeTmps[idx].text = $"<color=#{ColorUtility.ToHtmlStringRGB(accent)}><b>{title}</b></color>\n<size=86%><color=#DCE2F0>{desc}</color></size>\n<size=80%><color=#8EE8B8>{progress}</color></size>";
        }
        else
        {
            statsBadgeFills[idx].color = new Color(0.07f, 0.08f, 0.12f, 0.78f);
            statsBadgeBorders[idx].color = new Color(1f, 1f, 1f, 0.08f);
            statsBadgeTmps[idx].text = $"<color=#6A7288><b>{title}</b></color>\n<size=86%><color=#545B6E>{desc}</color></size>\n<size=80%><color=#7A8299>{progress}</color></size>";
        }
    }

    private void ToggleStatsModal()
    {
        SetStatsModalOpen(!isStatsModalOpen);
    }

    private void SetStatsModalOpen(bool open)
    {
        isStatsModalOpen = open;
        confirmStatsResetPending = false;

        if (isPlaylistDropdownOpen && open)
        {
            SetPlaylistDropdownOpen(false);
        }

        if (statsModalBackdropObj == null) return;

        if (open)
        {
            RefreshStatsModalUI();
            statsModalBackdropObj.transform.SetAsLastSibling();
        }

        statsModalBackdropObj.SetActive(open);
    }

    private void OnResetStatsButtonClicked()
    {
        if (!confirmStatsResetPending)
        {
            confirmStatsResetPending = true;
            if (statsResetBtnTmp != null) statsResetBtnTmp.text = "NA PEWNO?";
            if (statsResetBtnBg != null) statsResetBtnBg.color = new Color(0.32f, 0.10f, 0.14f, 0.98f);
            return;
        }

        confirmStatsResetPending = false;
        playerStats = new PlayerStatsData
        {
            winsByAttempt = new int[playTimes.Length],
            playlistCounts = new List<PlaylistStatEntry>()
        };
        SavePlayerStats();
        RefreshStatsModalUI();
    }

    private void RefreshStatsModalUI()
    {
        if (statsResetBtnTmp != null) statsResetBtnTmp.text = "RESETUJ";
        if (statsResetBtnBg != null) statsResetBtnBg.color = new Color(0.14f, 0.10f, 0.13f, 0.95f);

        if (statsMetricValueTmps.Count < 6 || statsMetricSubTmps.Count < 6) return;

        int played = playerStats.totalGamesPlayed;
        int wonCount = playerStats.totalGamesWon;
        float winRate = played > 0 ? (wonCount * 100f / played) : 0f;

        // 0: Rozegrane
        statsMetricValueTmps[0].text = played.ToString();
        statsMetricSubTmps[0].text = $"{wonCount} odgadniętych · {Mathf.Max(0, played - wonCount)} pominiętych";

        // 1: Skuteczność
        statsMetricValueTmps[1].text = $"{winRate:0.#}%";
        statsMetricValueTmps[1].color = winRate >= 60f ? correctColor : (winRate >= 35f ? partialColor : colTextPrimary);
        statsMetricSubTmps[1].text = played > 0 ? "trafionych utworów" : "zagraj pierwszą rundę";

        // 2: Rekord serii
        statsMetricValueTmps[2].text = $"{playerStats.bestStreak}x";
        statsMetricValueTmps[2].color = new Color(0.65f, 0.58f, 1.00f, 1f);
        statsMetricSubTmps[2].text = $"obecna seria: {currentStreak}x";

        // 3: Najszybszy strzał
        if (playerStats.fastestGuessSeconds >= 0f)
        {
            statsMetricValueTmps[3].text = $"{playerStats.fastestGuessSeconds:0.#} s";
            statsMetricValueTmps[3].color = correctColor;
            statsMetricSubTmps[3].text = string.IsNullOrEmpty(playerStats.fastestSongDisplay)
                ? "rekord czasu"
                : FormatSpecialGlyphsForTMP(playerStats.fastestSongDisplay);
        }
        else
        {
            statsMetricValueTmps[3].text = "—";
            statsMetricValueTmps[3].color = colTextSecondary;
            statsMetricSubTmps[3].text = "brak odgadnięć";
        }

        // 4: Ulubiona playlista
        PlaylistStatEntry favPl = null;
        for (int i = 0; i < playerStats.playlistCounts.Count; i++)
        {
            if (favPl == null || playerStats.playlistCounts[i].count > favPl.count)
                favPl = playerStats.playlistCounts[i];
        }
        if (favPl != null && favPl.count > 0)
        {
            statsMetricValueTmps[4].text = favPl.name;
            statsMetricSubTmps[4].text = $"{favPl.count} rozegranych utworów";
        }
        else
        {
            statsMetricValueTmps[4].text = targetPlaylistName;
            statsMetricSubTmps[4].text = "aktywna playlista";
        }

        // 5: Suma punktów
        statsMetricValueTmps[5].text = playerStats.totalScoreAccumulated.ToString("N0", CultureInfo.InvariantCulture).Replace(',', ' ');
        statsMetricValueTmps[5].color = partialColor;
        statsMetricSubTmps[5].text = $"rekord sesji: {highScore} pkt";

        // Rozkład prób
        int maxAttemptWins = 1;
        for (int i = 0; i < playerStats.winsByAttempt.Length; i++)
        {
            if (playerStats.winsByAttempt[i] > maxAttemptWins)
                maxAttemptWins = playerStats.winsByAttempt[i];
        }

        for (int i = 0; i < statsAttemptBarFills.Count && i < playerStats.winsByAttempt.Length; i++)
        {
            int c = playerStats.winsByAttempt[i];
            float ratio = (float)c / maxAttemptWins;
            statsAttemptBarFills[i].fillAmount = c > 0 ? Mathf.Max(0.04f, ratio) : 0f;
            statsAttemptCountTmps[i].text = c.ToString();
            statsAttemptCountTmps[i].color = c > 0 ? colTextPrimary : colTextSecondary;
        }

        // Odznaki
        bool sniperUnlocked = playerStats.winsByAttempt.Length > 0 && playerStats.winsByAttempt[0] > 0;
        bool streak5Unlocked = playerStats.bestStreak >= 5;
        bool reverseUnlocked = playerStats.reverseWins >= 5;
        bool eightBitUnlocked = playerStats.eightBitWins >= 5;

        ApplyAchievementCardVisual(0, sniperUnlocked, "SNAJPER", "Zgadnij w 0.1 s",
            sniperUnlocked ? $"Odblokowano ({playerStats.winsByAttempt[0]}x)" : "0 / 1 trafień", new Color(0.18f, 0.88f, 0.54f));
        ApplyAchievementCardVisual(1, streak5Unlocked, "SERIA 5x", "5 trafień z rzędu",
            streak5Unlocked ? "Odblokowano!" : $"{playerStats.bestStreak} / 5 serii", accentPrimaryColor);
        ApplyAchievementCardVisual(2, reverseUnlocked, "MISTRZ WSPAK", "5x w trybie Od Tyłu",
            reverseUnlocked ? $"Odblokowano ({playerStats.reverseWins})" : $"{playerStats.reverseWins} / 5 wygranych", new Color(0.62f, 0.56f, 1.00f));
        ApplyAchievementCardVisual(3, eightBitUnlocked, "RETRO MANIAK", "5x w trybie 8-Bit",
            eightBitUnlocked ? $"Odblokowano ({playerStats.eightBitWins})" : $"{playerStats.eightBitWins} / 5 wygranych", colEightBitAccent);
    }

    
}
