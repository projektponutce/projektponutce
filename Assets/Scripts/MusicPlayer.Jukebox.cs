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
    // SZAFA GRAJĄCA (HISTORIA OSTATNICH UTWORÓW - SYMETRYCZNIE DO OKŁADKI)
    // =========================================================================

    private void CreateJukeboxHistoryUI()
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas == null && guessInputField != null)
            rootCanvas = guessInputField.GetComponentInParent<Canvas>();
        if (rootCanvas == null) return;

        Transform parentToUse = coverFrameObj != null
            ? coverFrameObj.transform.parent
            : (guessInputField != null ? guessInputField.transform.parent : rootCanvas.transform);

        float cardWidth = 318f;
        if (coverFrameObj != null)
        {
            RectTransform frameRt = coverFrameObj.GetComponent<RectTransform>();
            if (frameRt.rect.width > 120f)
                cardWidth = Mathf.Clamp(frameRt.rect.width, 300f, 360f);
        }

        jukeboxPanelObj = new GameObject("JukeboxHistoryPanel", typeof(RectTransform), typeof(VerticalLayoutGroup));
        jukeboxPanelObj.transform.SetParent(parentToUse, false);

        float cardHeight = 68f;
        float totalHeight = 30f + maxHistoryItems * (cardHeight + 8f);

        RectTransform panelRt = jukeboxPanelObj.GetComponent<RectTransform>();
        panelRt.sizeDelta = new Vector2(cardWidth, totalHeight);
        panelRt.localScale = Vector3.one * jukeboxScale;

        PositionJukeboxSymmetricalToCover();

        VerticalLayoutGroup vlg = jukeboxPanelObj.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(0, 0, 0, 0);
        vlg.spacing = 8f;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        GameObject headerObj = new GameObject("Header", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        headerObj.transform.SetParent(jukeboxPanelObj.transform, false);
        RectTransform headerRt = headerObj.GetComponent<RectTransform>();
        headerRt.sizeDelta = new Vector2(cardWidth, 22f);

        LayoutElement headerLe = headerObj.GetComponent<LayoutElement>();
        headerLe.minHeight = 22f;
        headerLe.preferredHeight = 22f;

        TextMeshProUGUI headerTmp = headerObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) headerTmp.font = runtimeCrispFont;
        headerTmp.text = "<color=#B4BCD0>OSTATNIE UTWORY</color>  <size=82%><color=#687086>kliknij, aby otworzyć</color></size>";
        headerTmp.fontSize = 12.5f;
        headerTmp.fontStyle = FontStyles.Bold;
        headerTmp.characterSpacing = 2.2f;
        headerTmp.alignment = TextAlignmentOptions.BottomLeft;
        headerTmp.textWrappingMode = TextWrappingModes.NoWrap;
        headerTmp.raycastTarget = false;
        SharpenSingleTMP(headerTmp);

        for (int i = 0; i < maxHistoryItems; i++)
        {
            int slotIndex = i;
            GameObject cardObj = new GameObject($"HistoryCard_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            cardObj.transform.SetParent(jukeboxPanelObj.transform, false);

            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(cardWidth, cardHeight);

            LayoutElement cardLe = cardObj.GetComponent<LayoutElement>();
            cardLe.minHeight = cardHeight;
            cardLe.preferredHeight = cardHeight;

            Image cardBorder = ApplyGlassSurface(cardObj, colSurfaceDark, colBorderSubtle, false);

            Button cardBtn = cardObj.GetComponent<Button>();
            ColorBlock cb = cardBtn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.22f, 1.24f, 1.32f, 1f);
            cb.pressedColor = new Color(0.88f, 0.90f, 0.96f, 1f);
            cb.fadeDuration = 0.08f;
            cardBtn.colors = cb;

            cardBtn.onClick.AddListener(() => OnHistoryCardClicked(slotIndex));

            GameObject pillObj = new GameObject("StatusPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            pillObj.transform.SetParent(cardObj.transform, false);
            RectTransform pillRt = pillObj.GetComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(0f, 0f);
            pillRt.anchorMax = new Vector2(0f, 1f);
            pillRt.pivot = new Vector2(0f, 0.5f);
            pillRt.offsetMin = new Vector2(7f, 12f);
            pillRt.offsetMax = new Vector2(10.5f, -12f);
            Image pillImg = pillObj.GetComponent<Image>();
            pillImg.sprite = pillFillSprite;
            pillImg.type = Image.Type.Sliced;
            pillImg.color = correctColor;
            pillImg.raycastTarget = false;

            GameObject coverObj = new GameObject("MiniCover", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            coverObj.transform.SetParent(cardObj.transform, false);

            RectTransform coverRt = coverObj.GetComponent<RectTransform>();
            coverRt.anchorMin = new Vector2(0f, 0.5f);
            coverRt.anchorMax = new Vector2(0f, 0.5f);
            coverRt.pivot = new Vector2(0f, 0.5f);
            coverRt.anchoredPosition = new Vector2(16f, 0f);
            coverRt.sizeDelta = new Vector2(48f, 48f);

            RawImage miniRaw = coverObj.GetComponent<RawImage>();
            miniRaw.color = Color.white;
            miniRaw.raycastTarget = false;

            GameObject textObj = new GameObject("InfoText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(cardObj.transform, false);

            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(74f, 6f);
            textRt.offsetMax = new Vector2(-12f, -6f);

            TextMeshProUGUI infoTmp = textObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) infoTmp.font = runtimeCrispFont;
            infoTmp.fontSize = 13.5f;
            infoTmp.color = colTextPrimary;
            infoTmp.alignment = TextAlignmentOptions.MidlineLeft;
            infoTmp.textWrappingMode = TextWrappingModes.Normal;
            infoTmp.overflowMode = TextOverflowModes.Overflow;
            infoTmp.lineSpacing = -2f;
            infoTmp.richText = true;
            infoTmp.raycastTarget = false;
            SharpenSingleTMP(infoTmp);

            HistorySlotUI slot = new HistorySlotUI
            {
                rootObj = cardObj,
                coverImg = miniRaw,
                infoText = infoTmp,
                borderImg = cardBorder,
                statusPillImg = pillImg,
                openUrlBtn = cardBtn
            };

            cardObj.SetActive(false);
            historySlots.Add(slot);
        }

        jukeboxPanelObj.SetActive(false);
    }

    private void PositionJukeboxSymmetricalToCover()
    {
        if (jukeboxPanelObj == null) return;

        RectTransform panelRt = jukeboxPanelObj.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 1f);

        if (coverFrameObj != null)
        {
            RectTransform frameRt = coverFrameObj.GetComponent<RectTransform>();
            RectTransform parentRt = panelRt.parent as RectTransform;

            if (parentRt != null)
            {
                Vector3 frameWorldCenter = frameRt.TransformPoint(frameRt.rect.center);
                Vector3 frameLocalInParent = parentRt.InverseTransformPoint(frameWorldCenter);

                float mirroredCenterX = -frameLocalInParent.x;
                float coverTopY = frameLocalInParent.y + (frameRt.rect.height * frameRt.localScale.y * 0.5f);

                panelRt.anchoredPosition = new Vector2(mirroredCenterX + jukeboxOffset.x, coverTopY + 30f + jukeboxOffset.y);
                return;
            }
        }

        panelRt.anchoredPosition = new Vector2(-600f + jukeboxOffset.x, 220f + jukeboxOffset.y);
    }

    private void RecordCurrentSongToHistory(bool wasWon, int pointsEarned)
    {
        string titleToRecord = !string.IsNullOrEmpty(fullSongTitle) ? fullSongTitle : rawSongTitle;
        if (string.IsNullOrEmpty(titleToRecord) && string.IsNullOrEmpty(rawArtistName))
            return;

        if (songHistory.Count > 0 && songHistory[0].trackId == currentTrackId && currentTrackId > 0)
            return;

        PlayedSongRecord record = new PlayedSongRecord
        {
            trackId = currentTrackId,
            artist = rawArtistName,
            title = titleToRecord,
            wasWon = wasWon,
            guessedInSeconds = CurrentPlayTime,
            pointsEarned = pointsEarned,
            coverTexture = currentFullCoverTex
        };

        songHistory.Insert(0, record);

        while (songHistory.Count > maxHistoryItems)
        {
            PlayedSongRecord oldest = songHistory[songHistory.Count - 1];
            songHistory.RemoveAt(songHistory.Count - 1);

            if (oldest.coverTexture != null && oldest.coverTexture != currentFullCoverTex)
            {
                bool stillUsed = songHistory.Exists(r => r.coverTexture == oldest.coverTexture);
                if (!stillUsed)
                {
                    Destroy(oldest.coverTexture);
                }
            }
        }

        RefreshJukeboxHistoryUI();
    }

    private void RefreshJukeboxHistoryUI()
    {
        if (jukeboxPanelObj == null || historySlots.Count == 0) return;

        if (songHistory.Count == 0)
        {
            jukeboxPanelObj.SetActive(false);
            return;
        }

        PositionJukeboxSymmetricalToCover();
        jukeboxPanelObj.SetActive(true);

        RectTransform panelRt = jukeboxPanelObj.GetComponent<RectTransform>();
        float availableTextWidth = Mathf.Max(140f, panelRt.rect.width - 86f);
        float totalDynamicHeight = 22f;

        for (int i = 0; i < historySlots.Count; i++)
        {
            if (i < songHistory.Count)
            {
                PlayedSongRecord rec = songHistory[i];
                HistorySlotUI slot = historySlots[i];

                slot.rootObj.SetActive(true);

                if (rec.coverTexture != null)
                {
                    slot.coverImg.texture = rec.coverTexture;
                    slot.coverImg.color = Color.white;
                }
                else
                {
                    slot.coverImg.texture = null;
                    slot.coverImg.color = new Color(0.14f, 0.16f, 0.22f, 1f);
                }

                string statusLine = rec.wasWon
                    ? $"<color=#2EE08A>Odgadnięto w {rec.guessedInSeconds:0.#}s · +{rec.pointsEarned} pkt</color>"
                    : "<color=#F55761>Pominięto utwór</color>";

                SplitTitleAndFeat(rec.title, out string jukeboxTitle, out string jukeboxFeat);

                string formattedText = string.IsNullOrEmpty(jukeboxFeat)
                    ? $"<size=102%><b>{FormatTitleWithSubtleParens(jukeboxTitle)}</b></size>\n<size=88%><color=#CBD2E1>{rec.artist}</color></size>\n<size=78%>{statusLine}</size>"
                    : $"<size=102%><b>{FormatTitleWithSubtleParens(jukeboxTitle)}</b></size>\n<size=88%><color=#CBD2E1>{rec.artist}</color></size>\n<size=80%><color=#8E96AA>feat. {jukeboxFeat}</color></size>\n<size=78%>{statusLine}</size>";

                slot.infoText.text = formattedText;

                Vector2 pref = slot.infoText.GetPreferredValues(formattedText, availableTextWidth, 0f);
                float targetCardHeight = Mathf.Max(68f, Mathf.Ceil(pref.y + 14f));

                LayoutElement cardLe = slot.rootObj.GetComponent<LayoutElement>();
                if (cardLe != null)
                {
                    cardLe.minHeight = targetCardHeight;
                    cardLe.preferredHeight = targetCardHeight;
                }

                totalDynamicHeight += 8f + targetCardHeight;

                Color statusCol = rec.wasWon ? correctColor : wrongColor;
                if (slot.statusPillImg != null) slot.statusPillImg.color = statusCol;
                if (slot.borderImg != null) slot.borderImg.color = new Color(statusCol.r, statusCol.g, statusCol.b, 0.28f);
            }
            else
            {
                historySlots[i].rootObj.SetActive(false);
            }
        }

        panelRt.sizeDelta = new Vector2(panelRt.sizeDelta.x, totalDynamicHeight);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(panelRt);
    }

    private void SplitTitleAndFeat(string fullTitle, out string titleWithoutFeat, out string featText)
    {
        titleWithoutFeat = fullTitle ?? "";
        featText = "";

        if (string.IsNullOrEmpty(titleWithoutFeat)) return;

        Match m = Regex.Match(titleWithoutFeat, @"\s*[\(\[]\s*(?:feat\.?|ft\.?|featuring)\s+([^\)\]]+)[\)\]]", RegexOptions.IgnoreCase);
        if (m.Success)
        {
            featText = m.Groups[1].Value.Trim();
            titleWithoutFeat = titleWithoutFeat.Remove(m.Index, m.Length).Trim();
        }
    }

    private void OnHistoryCardClicked(int index)
    {
        if (index < 0 || index >= songHistory.Count) return;

        PlayedSongRecord rec = songHistory[index];
        string url;

        if (rec.trackId > 0)
        {
            url = $"https://www.deezer.com/track/{rec.trackId}";
        }
        else
        {
            string q = UnityWebRequest.EscapeURL($"{rec.artist} {rec.title}");
            url = $"https://www.deezer.com/search/{q}";
        }

        Debug.Log($"<color=cyan>[SZAFA GRAJĄCA] Otwieram utwór w przeglądarce: {url}</color>");
        Application.OpenURL(url);
    }

    private bool IsTextureUsedInHistory(Texture2D tex)
    {
        if (tex == null) return false;
        for (int i = 0; i < songHistory.Count; i++)
        {
            if (songHistory[i].coverTexture == tex) return true;
        }
        return false;
    }
}
