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
    // INICJALIZACJA I MENU WYBORU PLAYLISTY (Z OKŁADKAMI Z DEEZERA)
    // =========================================================================

    private bool IsExcludedPlaylistTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) return true;
        string lower = title.Trim().ToLowerInvariant();
        return lower == "loved tracks" || lower == "ulubione utwory";
    }

    private bool IsExcludedSystemPlaylist(DeezerPlaylistInfo pl)
    {
        if (pl == null) return true;
        if (pl.is_loved_track) return true;
        return IsExcludedPlaylistTitle(pl.title);
    }

    private void InitializePlaylistSelection()
    {
        if (availablePlaylists == null)
            availablePlaylists = new List<string>();

        availablePlaylists.RemoveAll(p => IsExcludedPlaylistTitle(p));

        if (availablePlaylists.Count == 0)
        {
            availablePlaylists.AddRange(new[] { "UsRap", "Pop", "Rock", "PolskiRap" });
        }

        string savedPlaylist = PlayerPrefs.GetString("SelectedPlaylist", "");
        if (!string.IsNullOrWhiteSpace(savedPlaylist) && !IsExcludedPlaylistTitle(savedPlaylist))
        {
            targetPlaylistName = savedPlaylist.Trim();
        }
        else if (string.IsNullOrWhiteSpace(targetPlaylistName) ||
                 IsExcludedPlaylistTitle(targetPlaylistName) ||
                 targetPlaylistName.Trim().Equals("Moja Playlista", System.StringComparison.OrdinalIgnoreCase))
        {
            targetPlaylistName = availablePlaylists[0];
        }
    }

    private Color GetPlaylistBadgeColor(string playlistName)
    {
        if (string.IsNullOrWhiteSpace(playlistName)) return accentPrimaryColor;
        string key = playlistName.Trim().ToLower();

        if (key.Contains("usrap") || key.Contains("us rap") || key.Contains("usa rap"))
            return new Color(0.14f, 0.25f, 0.68f, 1f);
        if (key == "pop" || key.Contains("pop"))
            return new Color(0.56f, 0.23f, 0.96f, 1f);
        if (key.Contains("rock"))
            return new Color(0.95f, 0.40f, 0.22f, 1f);
        if (key.Contains("polskirap") || key.Contains("polski rap"))
            return new Color(0.80f, 0.20f, 0.22f, 1f);

        int hash = Mathf.Abs(key.GetHashCode());
        float hue = (hash % 360) / 360f;
        return Color.HSVToRGB(hue, 0.72f, 0.88f);
    }

    private Texture2D GetCachedPlaylistCover(string playlistName)
    {
        if (string.IsNullOrWhiteSpace(playlistName)) return null;
        string key = playlistName.Trim();

        if (playlistCoverByName.TryGetValue(key, out Texture2D texByName) && texByName != null)
            return texByName;

        if (cachedUserPlaylists.TryGetValue(key, out DeezerPlaylistInfo info) && info != null)
        {
            if (playlistCoverById.TryGetValue(info.id, out Texture2D texById) && texById != null)
                return texById;
        }

        return null;
    }

    private Texture2D CreateRoundedCoverTexture(Texture2D source, int outSize, float cornerRadiusRatio)
    {
        if (source == null) return null;

        Texture2D rounded = new Texture2D(outSize, outSize, TextureFormat.RGBA32, false);
        rounded.wrapMode = TextureWrapMode.Clamp;
        rounded.filterMode = FilterMode.Bilinear;

        float half = outSize * 0.5f;
        float r = outSize * Mathf.Clamp(cornerRadiusRatio, 0.05f, 0.45f);

        for (int y = 0; y < outSize; y++)
        {
            float v = (y + 0.5f) / outSize;
            float py = (y + 0.5f) - half;

            for (int x = 0; x < outSize; x++)
            {
                float u = (x + 0.5f) / outSize;
                float px = (x + 0.5f) - half;

                float qx = Mathf.Abs(px) - (half - r);
                float qy = Mathf.Abs(py) - (half - r);
                float dist = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                             + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;

                float alpha = Mathf.Clamp01(0.5f - dist);
                Color srcCol = source.GetPixelBilinear(u, v);
                srcCol.a *= alpha;
                rounded.SetPixel(x, y, srcCol);
            }
        }

        rounded.Apply();
        return rounded;
    }

    private IEnumerator DownloadPlaylistCoverRoutine(long playlistId, string playlistTitle, string coverUrl)
    {
        if (string.IsNullOrEmpty(coverUrl)) yield break;
        if (downloadingPlaylistCoverIds.Contains(playlistId)) yield break;

        downloadingPlaylistCoverIds.Add(playlistId);

        using (UnityWebRequest www = UnityWebRequestTexture.GetTexture(coverUrl, false))
        {
            www.timeout = 5;
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                Texture2D rawTex = DownloadHandlerTexture.GetContent(www);
                if (rawTex != null)
                {
                    Texture2D roundedTex = CreateRoundedCoverTexture(rawTex, 128, 0.18f);
                    Destroy(rawTex);

                    if (roundedTex != null)
                    {
                        if (playlistCoverById.TryGetValue(playlistId, out Texture2D oldTex) && oldTex != null)
                        {
                            Destroy(oldTex);
                        }

                        playlistCoverById[playlistId] = roundedTex;
                        if (!string.IsNullOrWhiteSpace(playlistTitle))
                        {
                            playlistCoverByName[playlistTitle.Trim()] = roundedTex;
                        }

                        RefreshPlaylistSelectorUI();
                    }
                }
            }
        }

        downloadingPlaylistCoverIds.Remove(playlistId);
    }

    private void ExtractTrackTitles(DeezerTrack track, out string displayTitle, out string cleanTitle)
    {
        ExtractTrackTitles(track, out displayTitle, out cleanTitle, out _, out _);
    }

    private void ExtractTrackTitles(DeezerTrack track, out string displayTitle, out string cleanTitle, out string featOnly, out string titleWithoutFeat)
    {
        string baseTitle = (track != null && !string.IsNullOrWhiteSpace(track.title))
            ? track.title.Trim()
            : "Nieznany";

        if (track != null && !string.IsNullOrWhiteSpace(track.title_version))
        {
            string ver = track.title_version.Trim();
            if (baseTitle.IndexOf(ver, System.StringComparison.OrdinalIgnoreCase) < 0)
            {
                baseTitle = $"{baseTitle} {ver}";
            }
        }

        string artistName = (track != null && track.artist != null && !string.IsNullOrWhiteSpace(track.artist.name))
            ? track.artist.name.Trim()
            : "";

        string extractedFeat = "";
        string workingTitle = baseTitle;

        // 1. Wyciąga feat zapisany w nawiasach (...) lub [...]
        Match parenFeatMatch = Regex.Match(workingTitle, @"\s*[\(\[]\s*(?:feat\.?|ft\.?|featuring)\s+([^\)\]]+)[\)\]]", RegexOptions.IgnoreCase);
        if (parenFeatMatch.Success)
        {
            extractedFeat = parenFeatMatch.Groups[1].Value.Trim();
            workingTitle = workingTitle.Remove(parenFeatMatch.Index, parenFeatMatch.Length).Trim();
        }
        else
        {
            // 2. Wyciąga feat zapisany bez nawiasów na końcu tytułu (np. "- feat. X" lub "feat. X")
            Match inlineFeatMatch = Regex.Match(workingTitle, @"(?:\s+[\-\–\—]\s*|\s+)(?:feat\.?|ft\.?|featuring)\s+(.+)$", RegexOptions.IgnoreCase);
            if (inlineFeatMatch.Success)
            {
                extractedFeat = inlineFeatMatch.Groups[1].Value.Trim();
                workingTitle = workingTitle.Substring(0, inlineFeatMatch.Index).Trim();
            }
        }

        // 3. Jeśli w tytule nie było featu, pobiera współtwórców z contributors
        if (string.IsNullOrEmpty(extractedFeat) && track != null && track.contributors != null && track.contributors.Count > 0)
        {
            List<string> extraFeats = new List<string>();
            string normArtist = NormalizeForComparison(artistName);
            string normTitle = NormalizeForComparison(workingTitle);

            for (int i = 0; i < track.contributors.Count; i++)
            {
                DeezerContributor c = track.contributors[i];
                if (c == null || string.IsNullOrWhiteSpace(c.name)) continue;

                string cName = c.name.Trim();
                string normC = NormalizeForComparison(cName);
                if (string.IsNullOrEmpty(normC)) continue;

                string wordPattern = $@"\b{Regex.Escape(normC)}\b";
                if ((!string.IsNullOrEmpty(normArtist) && Regex.IsMatch(normArtist, wordPattern)) ||
                    Regex.IsMatch(normTitle, wordPattern))
                {
                    continue;
                }

                if (!extraFeats.Exists(x => string.Equals(x, cName, System.StringComparison.OrdinalIgnoreCase)))
                {
                    extraFeats.Add(cName);
                }
            }

            if (extraFeats.Count > 0)
            {
                extractedFeat = string.Join(", ", extraFeats);
            }
        }

        featOnly = extractedFeat;
        titleWithoutFeat = string.IsNullOrWhiteSpace(workingTitle) ? baseTitle : workingTitle;
        displayTitle = string.IsNullOrEmpty(featOnly)
            ? titleWithoutFeat
            : $"{titleWithoutFeat} (feat. {featOnly})";

        string stripped = Regex.Replace(titleWithoutFeat, @"\s*\(.*?\)", "");
        stripped = Regex.Replace(stripped, @"\s*\[.*?\]", "").Trim();
        cleanTitle = string.IsNullOrWhiteSpace(stripped) ? titleWithoutFeat : stripped;
    }

    private IEnumerator EnrichPlaylistTracksMetadataRoutine(List<DeezerTrack> tracks)
    {
        if (tracks == null || tracks.Count == 0) yield break;

        List<DeezerTrack> snapshot = new List<DeezerTrack>(tracks);
        const int batchSize = 6;

        for (int i = 0; i < snapshot.Count; i += batchSize)
        {
            int count = Mathf.Min(batchSize, snapshot.Count - i);
            UnityWebRequest[] requests = new UnityWebRequest[count];
            DeezerTrack[] batchTracks = new DeezerTrack[count];

            for (int b = 0; b < count; b++)
            {
                DeezerTrack tr = snapshot[i + b];
                batchTracks[b] = tr;
                if (tr != null && tr.id > 0 && (tr.contributors == null || tr.contributors.Count == 0))
                {
                    UnityWebRequest req = UnityWebRequest.Get($"https://api.deezer.com/track/{tr.id}");
                    req.timeout = 4;
                    req.SendWebRequest();
                    requests[b] = req;
                }
            }

            bool anyPending = true;
            while (anyPending)
            {
                anyPending = false;
                for (int b = 0; b < count; b++)
                {
                    if (requests[b] != null && !requests[b].isDone)
                    {
                        anyPending = true;
                        break;
                    }
                }
                if (anyPending) yield return null;
            }

            bool updatedAny = false;
            for (int b = 0; b < count; b++)
            {
                UnityWebRequest req = requests[b];
                if (req == null) continue;

                if (req.result == UnityWebRequest.Result.Success)
                {
                    DeezerTrack fullInfo = JsonUtility.FromJson<DeezerTrack>(req.downloadHandler.text);
                    if (fullInfo != null && batchTracks[b] != null)
                    {
                        if (!string.IsNullOrWhiteSpace(fullInfo.title))
                            batchTracks[b].title = fullInfo.title;
                        if (!string.IsNullOrWhiteSpace(fullInfo.title_version))
                            batchTracks[b].title_version = fullInfo.title_version;
                        if (fullInfo.contributors != null && fullInfo.contributors.Count > 0)
                            batchTracks[b].contributors = fullInfo.contributors;

                        updatedAny = true;
                    }
                }
                req.Dispose();
            }

            if (updatedAny)
            {
                BuildSuggestionsList(cachedValidTracks);
                if (dropdownPanel != null && dropdownPanel.activeSelf && guessInputField != null)
                {
                    OnGuessInputChanged(guessInputField.text);
                }
            }

            yield return new WaitForSeconds(0.85f);
        }

        enrichTracksCoroutine = null;
    }

    private string FormatTitleWithSubtleParens(string rawTitle)
    {
        if (string.IsNullOrEmpty(rawTitle)) return "";
        rawTitle = FormatSpecialGlyphsForTMP(rawTitle);

        string[] parts = Regex.Split(rawTitle, @"(\([^)]*\)|\[[^\]]*\])");
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < parts.Length; i++)
        {
            string part = parts[i];
            if (string.IsNullOrEmpty(part)) continue;

            if ((part.StartsWith("(") && part.EndsWith(")")) ||
                (part.StartsWith("[") && part.EndsWith("]")))
            {
                sb.Append($"<size=84%><color=#8E96AA>{part}</color></size>");
            }
            else
            {
                sb.Append(part);
            }
        }
        return sb.ToString();
    }

    private void BuildPlaylistSelectorMenu(Canvas rootCanvas)
    {
        if (rootCanvas == null) return;

        GameObject rootObj = new GameObject("PlaylistSelectorRoot", typeof(RectTransform));
        rootObj.transform.SetParent(rootCanvas.transform, false);

        playlistMenuRootRt = rootObj.GetComponent<RectTransform>();
        playlistMenuRootRt.anchorMin = new Vector2(0f, 1f);
        playlistMenuRootRt.anchorMax = new Vector2(0f, 1f);
        playlistMenuRootRt.pivot = new Vector2(0f, 1f);
        playlistMenuRootRt.sizeDelta = new Vector2(252f, 64f);
        ApplyPlaylistMenuTransform();

        GameObject btnObj = new GameObject("PlaylistTriggerButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(playlistMenuRootRt, false);

        RectTransform btnRt = btnObj.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0f, 1f);
        btnRt.anchorMax = new Vector2(1f, 1f);
        btnRt.pivot = new Vector2(0.5f, 1f);
        btnRt.anchoredPosition = Vector2.zero;
        btnRt.sizeDelta = new Vector2(0f, 64f);

        ApplyGlassSurface(btnObj, colSurfaceDark, new Color(1f, 1f, 1f, 0.14f), false);

        Button triggerBtn = btnObj.GetComponent<Button>();
        ColorBlock cb = triggerBtn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.20f, 1.22f, 1.30f, 1f);
        cb.pressedColor = new Color(0.86f, 0.88f, 0.94f, 1f);
        cb.selectedColor = Color.white;
        cb.fadeDuration = 0.08f;
        triggerBtn.colors = cb;
        triggerBtn.onClick.AddListener(TogglePlaylistDropdown);

        GameObject badgeObj = new GameObject("PlaylistBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        badgeObj.transform.SetParent(btnObj.transform, false);
        RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0f, 0.5f);
        badgeRt.anchorMax = new Vector2(0f, 0.5f);
        badgeRt.pivot = new Vector2(0f, 0.5f);
        badgeRt.anchoredPosition = new Vector2(12f, 0f);
        badgeRt.sizeDelta = new Vector2(40f, 40f);

        playlistButtonBadgeImg = badgeObj.GetComponent<Image>();
        playlistButtonBadgeImg.sprite = roundedSmallFillSprite;
        playlistButtonBadgeImg.type = Image.Type.Sliced;
        playlistButtonBadgeImg.color = GetPlaylistBadgeColor(targetPlaylistName);
        playlistButtonBadgeImg.raycastTarget = false;

        GameObject coverRawObj = new GameObject("PlaylistCoverRaw", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        coverRawObj.transform.SetParent(badgeObj.transform, false);
        RectTransform crRt = coverRawObj.GetComponent<RectTransform>();
        crRt.anchorMin = Vector2.zero;
        crRt.anchorMax = Vector2.one;
        crRt.offsetMin = Vector2.zero;
        crRt.offsetMax = Vector2.zero;

        playlistButtonCoverRawImg = coverRawObj.GetComponent<RawImage>();
        playlistButtonCoverRawImg.color = Color.white;
        playlistButtonCoverRawImg.raycastTarget = false;
        playlistButtonCoverRawImg.gameObject.SetActive(false);

        GameObject badgeTxtObj = new GameObject("BadgeGlyph", typeof(RectTransform), typeof(TextMeshProUGUI));
        badgeTxtObj.transform.SetParent(badgeObj.transform, false);
        RectTransform bTxtRt = badgeTxtObj.GetComponent<RectTransform>();
        bTxtRt.anchorMin = Vector2.zero;
        bTxtRt.anchorMax = Vector2.one;
        bTxtRt.offsetMin = Vector2.zero;
        bTxtRt.offsetMax = Vector2.zero;

        playlistButtonBadgeTmp = badgeTxtObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) playlistButtonBadgeTmp.font = runtimeCrispFont;
        playlistButtonBadgeTmp.text = "♪";
        playlistButtonBadgeTmp.fontSize = 19f;
        playlistButtonBadgeTmp.fontStyle = FontStyles.Bold;
        playlistButtonBadgeTmp.color = Color.white;
        playlistButtonBadgeTmp.alignment = TextAlignmentOptions.Center;
        playlistButtonBadgeTmp.raycastTarget = false;
        SharpenSingleTMP(playlistButtonBadgeTmp);

        GameObject labelObj = new GameObject("SelectedPlaylistLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObj.transform.SetParent(btnObj.transform, false);
        RectTransform lblRt = labelObj.GetComponent<RectTransform>();
        lblRt.anchorMin = Vector2.zero;
        lblRt.anchorMax = Vector2.one;
        lblRt.offsetMin = new Vector2(62f, 4f);
        lblRt.offsetMax = new Vector2(-34f, -4f);

        playlistButtonLabelTmp = labelObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) playlistButtonLabelTmp.font = runtimeCrispFont;
        playlistButtonLabelTmp.fontSize = 16.5f;
        playlistButtonLabelTmp.color = colTextPrimary;
        playlistButtonLabelTmp.alignment = TextAlignmentOptions.MidlineLeft;
        playlistButtonLabelTmp.textWrappingMode = TextWrappingModes.NoWrap;
        playlistButtonLabelTmp.overflowMode = TextOverflowModes.Ellipsis;
        playlistButtonLabelTmp.richText = true;
        playlistButtonLabelTmp.raycastTarget = false;
        SharpenSingleTMP(playlistButtonLabelTmp);

        GameObject chevObj = new GameObject("ChevronIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        chevObj.transform.SetParent(btnObj.transform, false);
        playlistButtonChevronRt = chevObj.GetComponent<RectTransform>();
        playlistButtonChevronRt.anchorMin = new Vector2(1f, 0.5f);
        playlistButtonChevronRt.anchorMax = new Vector2(1f, 0.5f);
        playlistButtonChevronRt.pivot = new Vector2(0.5f, 0.5f);
        playlistButtonChevronRt.anchoredPosition = new Vector2(-18f, 0f);
        playlistButtonChevronRt.sizeDelta = new Vector2(15f, 15f);

        Image chevImg = chevObj.GetComponent<Image>();
        chevImg.sprite = chevronDownSprite;
        chevImg.color = colTextSecondary;
        chevImg.raycastTarget = false;

        playlistDropdownPanel = new GameObject("PlaylistDropdownPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        playlistDropdownPanel.transform.SetParent(playlistMenuRootRt, false);

        playlistDropdownPanelRt = playlistDropdownPanel.GetComponent<RectTransform>();
        playlistDropdownPanelRt.anchorMin = new Vector2(0f, 1f);
        playlistDropdownPanelRt.anchorMax = new Vector2(1f, 1f);
        playlistDropdownPanelRt.pivot = new Vector2(0.5f, 1f);
        playlistDropdownPanelRt.anchoredPosition = new Vector2(0f, -70f);
        playlistDropdownPanelRt.sizeDelta = new Vector2(0f, 280f);

        ApplyGlassSurface(playlistDropdownPanel, new Color(0.085f, 0.098f, 0.145f, 0.99f), new Color(1f, 1f, 1f, 0.16f), false);

        playlistDropdownScrollRect = playlistDropdownPanel.AddComponent<ScrollRect>();
        playlistDropdownScrollRect.horizontal = false;
        playlistDropdownScrollRect.vertical = true;
        playlistDropdownScrollRect.movementType = ScrollRect.MovementType.Clamped;
        playlistDropdownScrollRect.scrollSensitivity = 16f;
        playlistDropdownScrollRect.inertia = true;

        GameObject viewportObj = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
        viewportObj.transform.SetParent(playlistDropdownPanel.transform, false);
        RectTransform vpRt = viewportObj.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = new Vector2(7f, 7f);
        vpRt.offsetMax = new Vector2(-12f, -7f);
        viewportObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

        GameObject sbObj = new GameObject("Scrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
        sbObj.transform.SetParent(playlistDropdownPanel.transform, false);
        RectTransform sbRt = sbObj.GetComponent<RectTransform>();
        sbRt.anchorMin = new Vector2(1f, 0f);
        sbRt.anchorMax = new Vector2(1f, 1f);
        sbRt.pivot = new Vector2(1f, 1f);
        sbRt.offsetMin = new Vector2(-9f, 7f);
        sbRt.offsetMax = new Vector2(-4f, -7f);

        Image sbBg = sbObj.GetComponent<Image>();
        sbBg.sprite = pillFillSprite;
        sbBg.type = Image.Type.Sliced;
        sbBg.color = new Color(1f, 1f, 1f, 0.05f);

        GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handleObj.transform.SetParent(sbObj.transform, false);
        RectTransform hRt = handleObj.GetComponent<RectTransform>();
        hRt.anchorMin = Vector2.zero;
        hRt.anchorMax = Vector2.one;
        hRt.offsetMin = Vector2.zero;
        hRt.offsetMax = Vector2.zero;

        Image hImg = handleObj.GetComponent<Image>();
        hImg.sprite = pillFillSprite;
        hImg.type = Image.Type.Sliced;
        hImg.color = new Color(1f, 1f, 1f, 0.28f);

        Scrollbar sb = sbObj.GetComponent<Scrollbar>();
        sb.direction = Scrollbar.Direction.BottomToTop;
        sb.handleRect = hRt;
        sb.targetGraphic = hImg;

        GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentObj.transform.SetParent(viewportObj.transform, false);

        playlistDropdownContentRt = contentObj.GetComponent<RectTransform>();
        playlistDropdownContentRt.anchorMin = new Vector2(0f, 1f);
        playlistDropdownContentRt.anchorMax = new Vector2(1f, 1f);
        playlistDropdownContentRt.pivot = new Vector2(0.5f, 1f);
        playlistDropdownContentRt.anchoredPosition = Vector2.zero;
        playlistDropdownContentRt.sizeDelta = Vector2.zero;

        VerticalLayoutGroup vlg = contentObj.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(0, 0, 0, 0);
        vlg.spacing = 5f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = contentObj.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        playlistDropdownScrollRect.viewport = vpRt;
        playlistDropdownScrollRect.content = playlistDropdownContentRt;
        playlistDropdownScrollRect.verticalScrollbar = sb;
        playlistDropdownScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        RefreshPlaylistSelectorUI();
        SetPlaylistDropdownOpen(false);
    }

    private void RefreshPlaylistSelectorUI()
    {
        if (playlistButtonLabelTmp != null)
        {
            playlistButtonLabelTmp.text = $"<size=72%><color=#7D8599>PLAYLISTA</color></size>\n<b>{targetPlaylistName}</b>";
        }

        Texture2D selectedCoverTex = GetCachedPlaylistCover(targetPlaylistName);
        if (playlistButtonCoverRawImg != null && selectedCoverTex != null)
        {
            playlistButtonCoverRawImg.texture = selectedCoverTex;
            playlistButtonCoverRawImg.color = Color.white;
            playlistButtonCoverRawImg.gameObject.SetActive(true);
            if (playlistButtonBadgeImg != null) playlistButtonBadgeImg.color = new Color(0f, 0f, 0f, 0f);
            if (playlistButtonBadgeTmp != null) playlistButtonBadgeTmp.gameObject.SetActive(false);
        }
        else
        {
            if (playlistButtonCoverRawImg != null) playlistButtonCoverRawImg.gameObject.SetActive(false);
            if (playlistButtonBadgeImg != null) playlistButtonBadgeImg.color = GetPlaylistBadgeColor(targetPlaylistName);
            if (playlistButtonBadgeTmp != null) playlistButtonBadgeTmp.gameObject.SetActive(true);
        }

        if (playlistDropdownContentRt == null) return;

        for (int i = playlistDropdownContentRt.childCount - 1; i >= 0; i--)
        {
            Destroy(playlistDropdownContentRt.GetChild(i).gameObject);
        }

        float rowHeight = 52f;
        int renderedCount = 0;

        for (int i = 0; i < availablePlaylists.Count; i++)
        {
            string plName = availablePlaylists[i];
            if (IsExcludedPlaylistTitle(plName)) continue;

            renderedCount++;
            bool isSelected = string.Equals(plName.Trim(), targetPlaylistName.Trim(), System.StringComparison.OrdinalIgnoreCase);
            Color badgeCol = GetPlaylistBadgeColor(plName);
            Texture2D rowCoverTex = GetCachedPlaylistCover(plName);

            GameObject rowObj = new GameObject($"PlaylistOption_{plName}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            rowObj.transform.SetParent(playlistDropdownContentRt, false);

            LayoutElement le = rowObj.GetComponent<LayoutElement>();
            le.minHeight = rowHeight;
            le.preferredHeight = rowHeight;

            Image rowBg = rowObj.GetComponent<Image>();
            rowBg.sprite = roundedSmallFillSprite;
            rowBg.type = Image.Type.Sliced;
            rowBg.color = isSelected
                ? new Color(badgeCol.r * 0.34f + 0.14f, badgeCol.g * 0.34f + 0.14f, badgeCol.b * 0.34f + 0.20f, 0.92f)
                : new Color(1f, 1f, 1f, 0.03f);

            Button rowBtn = rowObj.GetComponent<Button>();
            ColorBlock cb = rowBtn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.45f, 1.48f, 1.65f, 1f);
            cb.pressedColor = new Color(0.88f, 0.90f, 0.96f, 1f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.06f;
            rowBtn.colors = cb;

            string capturedName = plName;
            rowBtn.onClick.AddListener(() => SelectPlaylist(capturedName));

            if (rowCoverTex != null)
            {
                GameObject miniCoverObj = new GameObject("MiniCoverRaw", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
                miniCoverObj.transform.SetParent(rowObj.transform, false);
                RectTransform mcRt = miniCoverObj.GetComponent<RectTransform>();
                mcRt.anchorMin = new Vector2(0f, 0.5f);
                mcRt.anchorMax = new Vector2(0f, 0.5f);
                mcRt.pivot = new Vector2(0f, 0.5f);
                mcRt.anchoredPosition = new Vector2(9f, 0f);
                mcRt.sizeDelta = new Vector2(36f, 36f);

                RawImage mcRaw = miniCoverObj.GetComponent<RawImage>();
                mcRaw.texture = rowCoverTex;
                mcRaw.color = Color.white;
                mcRaw.raycastTarget = false;
            }
            else
            {
                GameObject miniBadgeObj = new GameObject("MiniBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                miniBadgeObj.transform.SetParent(rowObj.transform, false);
                RectTransform mbRt = miniBadgeObj.GetComponent<RectTransform>();
                mbRt.anchorMin = new Vector2(0f, 0.5f);
                mbRt.anchorMax = new Vector2(0f, 0.5f);
                mbRt.pivot = new Vector2(0f, 0.5f);
                mbRt.anchoredPosition = new Vector2(9f, 0f);
                mbRt.sizeDelta = new Vector2(36f, 36f);

                Image mbImg = miniBadgeObj.GetComponent<Image>();
                mbImg.sprite = roundedSmallFillSprite;
                mbImg.type = Image.Type.Sliced;
                mbImg.color = badgeCol;
                mbImg.raycastTarget = false;
            }

            GameObject txtObj = new GameObject("OptionText", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(rowObj.transform, false);
            RectTransform tRt = txtObj.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(54f, 4f);
            tRt.offsetMax = new Vector2(-24f, -4f);

            string subtitle = "od Ponutce";
            if (cachedUserPlaylists.TryGetValue(plName.Trim(), out DeezerPlaylistInfo plInfo))
            {
                string author = (plInfo.creator != null && !string.IsNullOrWhiteSpace(plInfo.creator.name)) ? plInfo.creator.name : "Ponutce";
                subtitle = plInfo.nb_tracks > 0 ? $"od {author} · {plInfo.nb_tracks} utw." : $"od {author}";
            }

            TextMeshProUGUI optTmp = txtObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) optTmp.font = runtimeCrispFont;
            optTmp.text = $"<b>{plName}</b>\n<size=76%><color=#8E96AA>{subtitle}</color></size>";
            optTmp.fontSize = 14.5f;
            optTmp.color = colTextPrimary;
            optTmp.alignment = TextAlignmentOptions.MidlineLeft;
            optTmp.textWrappingMode = TextWrappingModes.NoWrap;
            optTmp.overflowMode = TextOverflowModes.Ellipsis;
            optTmp.richText = true;
            optTmp.raycastTarget = false;
            SharpenSingleTMP(optTmp);

            if (isSelected)
            {
                GameObject checkObj = new GameObject("ActiveDot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                checkObj.transform.SetParent(rowObj.transform, false);
                RectTransform cRt = checkObj.GetComponent<RectTransform>();
                cRt.anchorMin = new Vector2(1f, 0.5f);
                cRt.anchorMax = new Vector2(1f, 0.5f);
                cRt.pivot = new Vector2(1f, 0.5f);
                cRt.anchoredPosition = new Vector2(-11f, 0f);
                cRt.sizeDelta = new Vector2(8f, 8f);

                Image dotImg = checkObj.GetComponent<Image>();
                dotImg.sprite = circleFillSprite;
                dotImg.color = correctColor;
                dotImg.raycastTarget = false;
            }
        }

        if (playlistDropdownPanelRt != null)
        {
            int visibleRows = Mathf.Clamp(renderedCount, 1, 6);
            float panelH = visibleRows * rowHeight + Mathf.Max(0, visibleRows - 1) * 5f + 14f;
            playlistDropdownPanelRt.sizeDelta = new Vector2(0f, panelH);
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(playlistDropdownContentRt);
    }

    private void TogglePlaylistDropdown()
    {
        SetPlaylistDropdownOpen(!isPlaylistDropdownOpen);
    }

    private void SetPlaylistDropdownOpen(bool open)
    {
        isPlaylistDropdownOpen = open;

        if (playlistMenuRootRt != null && open)
        {
            playlistMenuRootRt.SetAsLastSibling();
        }

        if (playlistDropdownPanel != null)
        {
            playlistDropdownPanel.SetActive(open);
        }

        if (playlistButtonChevronRt != null)
        {
            playlistButtonChevronRt.localRotation = Quaternion.Euler(0f, 0f, open ? 180f : 0f);
        }

        if (open && autoLoadAllUserPlaylistsFromDeezer && !string.IsNullOrWhiteSpace(userId))
        {
            if (syncPlaylistsCoroutine != null) StopCoroutine(syncPlaylistsCoroutine);
            syncPlaylistsCoroutine = StartCoroutine(SyncUserPlaylistsFromDeezerRoutine(userId));
        }
    }

    private IEnumerator SyncUserPlaylistsFromDeezerRoutine(string uId)
    {
        string url = $"https://api.deezer.com/user/{uId}/playlists?limit=100";
        using (UnityWebRequest www = UnityWebRequest.Get(url))
        {
            www.SetRequestHeader("Cache-Control", "no-cache");
            www.timeout = 5;
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                DeezerUserPlaylistsResponse playlistsResponse = JsonUtility.FromJson<DeezerUserPlaylistsResponse>(www.downloadHandler.text);
                if (playlistsResponse != null && playlistsResponse.data != null)
                {
                    ApplySyncedPlaylistsFromDeezer(playlistsResponse.data);
                }
            }
        }
        syncPlaylistsCoroutine = null;
    }

    private void ApplySyncedPlaylistsFromDeezer(List<DeezerPlaylistInfo> remoteList)
    {
        cachedUserPlaylists.Clear();
        List<string> syncedNames = new List<string>();

        foreach (var pl in remoteList)
        {
            if (IsExcludedSystemPlaylist(pl)) continue;

            string cleanTitle = pl.title.Trim();
            cachedUserPlaylists[cleanTitle] = pl;

            if (!syncedNames.Exists(existing => string.Equals(existing, cleanTitle, System.StringComparison.OrdinalIgnoreCase)))
            {
                syncedNames.Add(cleanTitle);
            }

            string coverUrl = !string.IsNullOrEmpty(pl.picture_medium)
                ? pl.picture_medium
                : (!string.IsNullOrEmpty(pl.picture) ? pl.picture : pl.picture_small);

            if (!string.IsNullOrEmpty(coverUrl) && !playlistCoverById.ContainsKey(pl.id))
            {
                StartCoroutine(DownloadPlaylistCoverRoutine(pl.id, cleanTitle, coverUrl));
            }
            else if (playlistCoverById.TryGetValue(pl.id, out Texture2D existingTex) && existingTex != null)
            {
                playlistCoverByName[cleanTitle] = existingTex;
            }
        }

        if (autoLoadAllUserPlaylistsFromDeezer && syncedNames.Count > 0)
        {
            availablePlaylists = syncedNames;
        }
        else
        {
            availablePlaylists.RemoveAll(p => IsExcludedPlaylistTitle(p));
        }

        if (availablePlaylists.Count > 0 &&
            !availablePlaylists.Exists(p => string.Equals(p.Trim(), targetPlaylistName.Trim(), System.StringComparison.OrdinalIgnoreCase)))
        {
            targetPlaylistName = availablePlaylists[0];
            PlayerPrefs.SetString("SelectedPlaylist", targetPlaylistName);
            PlayerPrefs.Save();
        }

        RefreshPlaylistSelectorUI();
        UpdateChristmasThemeState(false);
    }

    public void SelectPlaylist(string playlistName)
    {
        if (string.IsNullOrWhiteSpace(playlistName)) return;

        SetPlaylistDropdownOpen(false);

        if (string.Equals(targetPlaylistName.Trim(), playlistName.Trim(), System.StringComparison.OrdinalIgnoreCase) && cachedValidTracks.Count > 0)
        {
            return;
        }

        targetPlaylistName = playlistName.Trim();
        PlayerPrefs.SetString("SelectedPlaylist", targetPlaylistName);
        PlayerPrefs.Save();

        RefreshPlaylistSelectorUI();
        UpdateChristmasThemeState(false);

        if (playRoutine != null) { StopCoroutine(playRoutine); playRoutine = null; }
        if (loadTrackRoutine != null) { StopCoroutine(loadTrackRoutine); loadTrackRoutine = null; }
        if (coverRoutine != null) { StopCoroutine(coverRoutine); coverRoutine = null; }
        if (enrichTracksCoroutine != null) { StopCoroutine(enrichTracksCoroutine); enrichTracksCoroutine = null; }
        ClearLoadedClips();

        won = false;
        lost = false;
        isLoaded = false;
        isFullSnippetPaused = false;
        artistGuessedInThisRound = false;
        playedForwardInThisRound = false;
        playedCleanAudioInThisRound = false;
        timeIndex = 0;

        cachedValidTracks.Clear();
        allSuggestions.Clear();
        HideSuggestions();
        ResetGuessHistoryTable();

        if (songTitleDisplay != null)
        {
            songTitleDisplay.text = "";
            songTitleDisplay.alpha = 0f;
        }

        if (guessInputField != null)
        {
            ignoreInputCallback = true;
            guessInputField.text = "";
            ignoreInputCallback = false;
            guessInputField.interactable = true;
        }

        UpdateInputPlaceholderText();
        UpdateGuessButtonLabel();
        UpdateReverseButtonUI();
        UpdateEightBitButtonUI();
        SetupBars();
        UpdateProgress(0f);

        if (currentFullCoverTex != null && !IsTextureUsedInHistory(currentFullCoverTex))
        {
            Destroy(currentFullCoverTex);
        }
        currentFullCoverTex = null;

        if (currentPixelatedCoverTex != null)
        {
            Destroy(currentPixelatedCoverTex);
            currentPixelatedCoverTex = null;
        }
        if (coverFrameObj != null)
        {
            coverFrameObj.transform.localScale = initialCoverFrameScale;
        }
        if (coverFrameBorderImg != null)
        {
            coverFrameBorderImg.color = colBorderSubtle;
        }

        UpdateCoverMysteryState();
        ShowFeedback($"Playlista: {targetPlaylistName}", GetPlaylistBadgeColor(targetPlaylistName), false);

        if (cachedUserPlaylists.TryGetValue(targetPlaylistName, out DeezerPlaylistInfo cachedInfo))
        {
            StartCoroutine(FetchPlaylistTracks(cachedInfo.id.ToString()));
        }
        else
        {
            StartCoroutine(FetchSpecificPlaylistAndPickSong(userId, targetPlaylistName));
        }
    }
    // =========================================================================
    // LOGIKA API DEEZER I ŁADOWANIA UTWORÓW
    // =========================================================================

    private string GetRecentTracksPrefsKey(string playlistName)
    {
        string clean = string.IsNullOrWhiteSpace(playlistName) ? "default" : NormalizeForComparison(playlistName);
        return RECENT_TRACKS_PREFS_PREFIX + clean;
    }

    private void LoadRecentTracksHistory(string playlistName)
    {
        recentlyPlayedTrackIds.Clear();
        string json = PlayerPrefs.GetString(GetRecentTracksPrefsKey(playlistName), "");
        if (string.IsNullOrEmpty(json)) return;

        try
        {
            RecentTracksWrapper wrapper = JsonUtility.FromJson<RecentTracksWrapper>(json);
            if (wrapper != null && wrapper.ids != null)
            {
                recentlyPlayedTrackIds.AddRange(wrapper.ids);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[ANTY-POWTÓRKI] Nie udało się odczytać historii: {ex.Message}");
        }
    }

    private void SaveRecentTracksHistory(string playlistName)
    {
        try
        {
            RecentTracksWrapper wrapper = new RecentTracksWrapper { ids = new List<long>(recentlyPlayedTrackIds) };
            PlayerPrefs.SetString(GetRecentTracksPrefsKey(playlistName), JsonUtility.ToJson(wrapper));
            PlayerPrefs.Save();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[ANTY-POWTÓRKI] Nie udało się zapisać historii: {ex.Message}");
        }
    }

    private void RebuildShuffledTrackBag()
    {
        shuffledTrackBag.Clear();
        if (cachedValidTracks == null || cachedValidTracks.Count == 0) return;

        // Dynamiczny limit cooldownu — dla małych playlist (np. 8 utworów) automatycznie się zmniejsza,
        // żeby nigdy nie zablokować całej puli.
        int effectiveCooldown = Mathf.Clamp(noRepeatHistorySize, 0, Mathf.Max(0, cachedValidTracks.Count - 1));
        HashSet<long> blockedIds = new HashSet<long>();

        int startIdx = Mathf.Max(0, recentlyPlayedTrackIds.Count - effectiveCooldown);
        for (int i = startIdx; i < recentlyPlayedTrackIds.Count; i++)
        {
            blockedIds.Add(recentlyPlayedTrackIds[i]);
        }

        for (int i = 0; i < cachedValidTracks.Count; i++)
        {
            DeezerTrack t = cachedValidTracks[i];
            if (t != null && !blockedIds.Contains(t.id))
            {
                shuffledTrackBag.Add(t.id);
            }
        }

        // Zabezpieczenie: gdyby z jakiegoś powodu lista wyszła pusta, wrzuć całą playlistę
        if (shuffledTrackBag.Count == 0)
        {
            for (int i = 0; i < cachedValidTracks.Count; i++)
            {
                if (cachedValidTracks[i] != null)
                    shuffledTrackBag.Add(cachedValidTracks[i].id);
            }
        }

        // Tasowanie Fisher-Yates
        for (int i = shuffledTrackBag.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            long tmp = shuffledTrackBag[i];
            shuffledTrackBag[i] = shuffledTrackBag[j];
            shuffledTrackBag[j] = tmp;
        }

        Debug.Log($"<color=cyan>[ANTY-POWTÓRKI] Przetasowano nową talię: {shuffledTrackBag.Count} dostępnych utworów (zablokowanych ostatnich: {blockedIds.Count}).</color>");
    }

    private DeezerTrack PickNextTrackFromBag()
    {
        if (cachedValidTracks == null || cachedValidTracks.Count == 0) return null;

        while (cachedValidTracks.Count > 0)
        {
            if (shuffledTrackBag.Count == 0)
            {
                RebuildShuffledTrackBag();
                if (shuffledTrackBag.Count == 0) return null;
            }

            int lastIdx = shuffledTrackBag.Count - 1;
            long nextId = shuffledTrackBag[lastIdx];
            shuffledTrackBag.RemoveAt(lastIdx);

            DeezerTrack found = cachedValidTracks.Find(t => t != null && t.id == nextId);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private void RegisterTrackAsPlayed(long trackId)
    {
        if (trackId <= 0 || noRepeatHistorySize <= 0) return;

        recentlyPlayedTrackIds.Remove(trackId);
        recentlyPlayedTrackIds.Add(trackId);

        while (recentlyPlayedTrackIds.Count > noRepeatHistorySize)
        {
            recentlyPlayedTrackIds.RemoveAt(0);
        }

        SaveRecentTracksHistory(targetPlaylistName);
    }

    private IEnumerator FetchSpecificPlaylistAndPickSong(string uId, string playlistName)
    {
        Debug.Log($"<color=cyan>[DEEZER] Rozpoczynam wyszukiwanie playlisty dla User ID: {uId}, Playlist: {playlistName}</color>");
        SetLoadingStatus("Szukanie playlisty...");

        string url = $"https://api.deezer.com/user/{uId}/playlists?limit=100";
        using (UnityWebRequest www = UnityWebRequest.Get(url))
        {
            www.SetRequestHeader("Cache-Control", "no-cache");
            www.timeout = 5;
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"<color=red>[BŁĄD API] Błąd połączenia z API Deezer: {www.error}</color>");
                SetLoadingStatus("Błąd połączenia z Deezer!");
                yield break;
            }

            string jsonResult = www.downloadHandler.text;
            DeezerUserPlaylistsResponse playlistsResponse = JsonUtility.FromJson<DeezerUserPlaylistsResponse>(jsonResult);

            if (playlistsResponse != null && playlistsResponse.data != null && playlistsResponse.data.Count > 0)
            {
                ApplySyncedPlaylistsFromDeezer(playlistsResponse.data);

                DeezerPlaylistInfo foundPlaylist = null;
                if (!string.IsNullOrWhiteSpace(playlistName) &&
                    cachedUserPlaylists.TryGetValue(playlistName.Trim(), out DeezerPlaylistInfo matched))
                {
                    foundPlaylist = matched;
                }
                else if (availablePlaylists.Count > 0 &&
                         cachedUserPlaylists.TryGetValue(availablePlaylists[0], out DeezerPlaylistInfo fallbackPl))
                {
                    targetPlaylistName = availablePlaylists[0];
                    PlayerPrefs.SetString("SelectedPlaylist", targetPlaylistName);
                    PlayerPrefs.Save();
                    RefreshPlaylistSelectorUI();
                    foundPlaylist = fallbackPl;
                }

                if (foundPlaylist != null)
                {
                    Debug.Log($"<color=green>[DEEZER] Znaleziono playlistę! ID: {foundPlaylist.id}</color>");
                    yield return StartCoroutine(FetchPlaylistTracks(foundPlaylist.id.ToString()));
                }
                else
                {
                    Debug.LogWarning("<color=orange>[DEEZER] Nie znaleziono wskazanej playlisty o takiej nazwie!</color>");
                    SetLoadingStatus($"Nie znaleziono playlisty: {playlistName}");
                }
            }
            else
            {
                Debug.LogWarning("<color=orange>[DEEZER] Brak playlist dla podanego użytkownika lub zły User ID!</color>");
                SetLoadingStatus("Brak playlist użytkownika!");
            }
        }
    }

    private IEnumerator FetchPlaylistTracks(string playlistId)
    {
        Debug.Log($"<color=cyan>[DEEZER] Pobieranie utworów z playlisty ID: {playlistId}</color>");
        SetLoadingStatus("Pobieranie playlisty...");
        string url = $"https://api.deezer.com/playlist/{playlistId}";
        using (UnityWebRequest www = UnityWebRequest.Get(url))
        {
            www.SetRequestHeader("Cache-Control", "no-cache");
            www.timeout = 5;
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"<color=red>[BŁĄD API] Nie udało się pobrać utworów: {www.error}</color>");
                SetLoadingStatus("Błąd pobierania utworów!");
                yield break;
            }

            string jsonResult = www.downloadHandler.text;
            DeezerPlaylistFullResponse playlistFull = JsonUtility.FromJson<DeezerPlaylistFullResponse>(jsonResult);

            if (playlistFull != null && playlistFull.tracks != null && playlistFull.tracks.data != null)
            {
                cachedValidTracks = playlistFull.tracks.data.FindAll(t =>
    t != null &&
    !string.IsNullOrEmpty(t.preview) &&
    t.preview.Trim() != ""
);

                LoadRecentTracksHistory(targetPlaylistName);
                RebuildShuffledTrackBag();

                BuildSuggestionsList(playlistFull.tracks.data);

                if (enrichTracksCoroutine != null) StopCoroutine(enrichTracksCoroutine);
                enrichTracksCoroutine = StartCoroutine(EnrichPlaylistTracksMetadataRoutine(cachedValidTracks));

                Debug.Log($"<color=green>[DEEZER] Pobrano pomyślnie. Liczba utworów z linkiem preview: {cachedValidTracks.Count}</color>");
                LoadNextTrack();
            }
            else
            {
                Debug.LogWarning("<color=orange>[DEEZER] Playlista jest pusta lub struktura JSON jest niepoprawna.</color>");
                SetLoadingStatus("Pusta playlista!");
            }
        }
    }

    public void LoadNextTrack()
    {
        if (loadTrackRoutine != null) StopCoroutine(loadTrackRoutine);
        loadTrackRoutine = StartCoroutine(SafeLoadTrackRoutine());
    }

    private bool IsValidAudioData(byte[] data, out AudioType detectedType, out string fileExt)
    {
        detectedType = AudioType.MPEG;
        fileExt = ".mp3";

        if (data == null || data.Length < 16384)
            return false;

        if (data[0] == (byte)'<' || data[0] == (byte)'{')
            return false;

        if (data.Length > 8 && data[4] == (byte)'f' && data[5] == (byte)'t' && data[6] == (byte)'y' && data[7] == (byte)'p')
        {
            detectedType = AudioType.ACC;
            fileExt = ".m4a";
            return true;
        }

        bool isId3 = (data[0] == (byte)'I' && data[1] == (byte)'D' && data[2] == (byte)'3');
        bool isMpegSync = (data[0] == 0xFF && (data[1] & 0xE0) == 0xE0);

        if (isId3 || isMpegSync)
        {
            detectedType = AudioType.MPEG;
            fileExt = ".mp3";
            return true;
        }

        return false;
    }

    private IEnumerator SafeLoadTrackRoutine()
    {
        Debug.Log("<color=cyan>[ŁADOWANIE] Uruchomiono SafeLoadTrackRoutine...</color>");
        SetLoadingStatus("Ładowanie utworu...");
        if (guessInputField != null) guessInputField.interactable = true;
        HideSuggestions();
        isLoaded = false;
        artistGuessedInThisRound = false;
        playedForwardInThisRound = false;
        playedCleanAudioInThisRound = false;
        targetAmbientColor = accentPrimaryColor;
        UpdateInputPlaceholderText();
        UpdateGuessButtonLabel();
        UpdateReverseButtonUI();
        UpdateEightBitButtonUI();

        UpdateCoverMysteryState();

        int safetyCounter = 0;

        while (safetyCounter < 40 && cachedValidTracks.Count > 0)
        {
            safetyCounter++;
            DeezerTrack randomTrack = PickNextTrackFromBag();
            if (randomTrack == null) break;

            string previewUrlToUse = randomTrack.preview;
            string coverUrlToUse = randomTrack.album != null ? randomTrack.album.cover_medium : "";
            DeezerTrack trackForMetadata = randomTrack;

            if (randomTrack.id > 0)
            {
                using (UnityWebRequest trackInfoReq = UnityWebRequest.Get($"https://api.deezer.com/track/{randomTrack.id}"))
                {
                    trackInfoReq.timeout = 4;
                    yield return trackInfoReq.SendWebRequest();

                    if (trackInfoReq.result == UnityWebRequest.Result.Success)
                    {
                        DeezerTrack refreshedTrack = JsonUtility.FromJson<DeezerTrack>(trackInfoReq.downloadHandler.text);
                        if (refreshedTrack != null && !string.IsNullOrEmpty(refreshedTrack.preview))
                        {
                            previewUrlToUse = refreshedTrack.preview;
                            if (refreshedTrack.album != null && !string.IsNullOrEmpty(refreshedTrack.album.cover_medium))
                            {
                                coverUrlToUse = refreshedTrack.album.cover_medium;
                            }
                            if (refreshedTrack.artist == null) refreshedTrack.artist = randomTrack.artist;
                            if (string.IsNullOrWhiteSpace(refreshedTrack.title)) refreshedTrack.title = randomTrack.title;
                            trackForMetadata = refreshedTrack;
                        }
                        else
                        {
                            Debug.LogWarning($"<color=yellow>[POMINIĘTO] Brak aktywnego preview w API dla: {randomTrack.title}. Losuję kolejny...</color>");
                            cachedValidTracks.Remove(randomTrack);
                            yield return null;
                            continue;
                        }
                    }
                }
            }

            if (string.IsNullOrEmpty(previewUrlToUse))
            {
                cachedValidTracks.Remove(randomTrack);
                yield return null;
                continue;
            }
            currentTrackId = randomTrack.id;
            rawArtistName = trackForMetadata.artist != null && !string.IsNullOrWhiteSpace(trackForMetadata.artist.name)
                ? trackForMetadata.artist.name.Trim()
                : "Nieznany";
            ExtractTrackTitles(trackForMetadata, out fullSongTitle, out rawSongTitle, out rawFeatText, out string titleWithoutFeat);

            string titleLine = $"<size=108%><b>{FormatTitleWithSubtleParens(titleWithoutFeat)}</b></size>";
            string artistLine = $"<size=88%><color=#CBD2E1>{rawArtistName}</color></size>";
            correctAnswer = string.IsNullOrEmpty(rawFeatText)
                ? $"{titleLine}\n{artistLine}"
                : $"{titleLine}\n{artistLine}\n<size=78%><color=#8E96AA>feat. {rawFeatText}</color></size>";

            Debug.Log($"<color=cyan>[ŁADOWANIE] Próba #{safetyCounter}: {rawArtistName} - {rawSongTitle}</color>");

            byte[] rawAudioBytes = null;
            using (UnityWebRequest byteReq = UnityWebRequest.Get(previewUrlToUse))
            {
                byteReq.timeout = 5;
                yield return byteReq.SendWebRequest();

                if (byteReq.result == UnityWebRequest.Result.Success && byteReq.responseCode == 200)
                {
                    rawAudioBytes = byteReq.downloadHandler.data;
                }
            }

            if (!IsValidAudioData(rawAudioBytes, out AudioType audioType, out string ext))
            {
                Debug.LogWarning($"<color=yellow>[POMINIĘTO] Plik z Deezera dla '{rawSongTitle}' jest pusty lub ma nieobsługiwany format. Losuję kolejny...</color>");
                cachedValidTracks.Remove(randomTrack);
                yield return null;
                continue;
            }

            string tempFilePath = Path.Combine(Application.temporaryCachePath, "temp_preview" + ext);
            bool fileSaved = false;
            try
            {
                File.WriteAllBytes(tempFilePath, rawAudioBytes);
                fileSaved = true;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"<color=orange>[PLIK] Nie udało się zapisać pliku tymczasowego: {ex.Message}</color>");
            }

            if (!fileSaved)
            {
                cachedValidTracks.Remove(randomTrack);
                yield return null;
                continue;
            }

            string localUrl = "file://" + tempFilePath;
            using (UnityWebRequest localClipReq = UnityWebRequestMultimedia.GetAudioClip(localUrl, audioType))
            {
                yield return localClipReq.SendWebRequest();

                if (localClipReq.result == UnityWebRequest.Result.Success)
                {
                    AudioClip clip = DownloadHandlerAudioClip.GetContent(localClipReq);
                    if (clip != null && clip.length > 0.5f)
                    {
                        ClearLoadedClips();
                        forwardClip = clip;
                        reversedClip = CreateReversedAudioClip(clip);
                        ApplyClipForCurrentState();
                        isLoaded = true;
                        RegisterTrackAsPlayed(randomTrack.id);



                        if (!string.IsNullOrEmpty(coverUrlToUse))
                        {
                            if (coverRoutine != null) StopCoroutine(coverRoutine);
                            coverRoutine = StartCoroutine(DownloadAndSetCover(coverUrlToUse));
                        }

                        SetLoadingStatus("");
                        if (guessInputField != null)
                        {
                            guessInputField.interactable = true;
                            guessInputField.ActivateInputField();
                        }

                        UpdateGuessButtonLabel();
                        Debug.Log($"<color=green>[SUKCES] Pomyślnie załadowano utwór: {rawArtistName} - {rawSongTitle}</color>");
                        loadTrackRoutine = null;
                        yield break;
                    }
                }
            }

            Debug.LogWarning($"<color=yellow>[POMINIĘTO] Nie udało się zdekodować utworu: {rawSongTitle}. Losuję kolejny...</color>");
            cachedValidTracks.Remove(randomTrack);
            yield return null;
        }

        loadTrackRoutine = null;
        Debug.LogError("<color=red>[ALARM] Nie udało się załadować żadnego utworu! Ponawiam pobieranie playlisty...</color>");
        SetLoadingStatus("Odświeżanie playlisty...");
        yield return new WaitForSeconds(1f);
        StartCoroutine(FetchSpecificPlaylistAndPickSong(userId, targetPlaylistName));
    }

    private IEnumerator DownloadAndSetCover(string url)
    {
        using (UnityWebRequest www = UnityWebRequestTexture.GetTexture(url))
        {
            www.timeout = 5;
            yield return www.SendWebRequest();
            if (www.result == UnityWebRequest.Result.Success)
            {
                Texture2D tex = DownloadHandlerTexture.GetContent(www);
                if (albumCover != null && tex != null)
                {
                    if (currentFullCoverTex != null && !IsTextureUsedInHistory(currentFullCoverTex))
                    {
                        Destroy(currentFullCoverTex);
                    }
                    currentFullCoverTex = tex;
                    targetAmbientColor = ExtractDominantAccentColor(currentFullCoverTex);

                    if (songHistory.Count > 0 && songHistory[0].trackId == currentTrackId && songHistory[0].coverTexture == null)
                    {
                        songHistory[0].coverTexture = currentFullCoverTex;
                        RefreshJukeboxHistoryUI();
                    }

                    if (won || lost)
                    {
                        albumCover.texture = currentFullCoverTex;
                        albumCover.color = Color.white;
                        if (coverMysteryQuestionText != null) coverMysteryQuestionText.gameObject.SetActive(false);
                    }
                    else
                    {
                        UpdateCoverMysteryState();
                    }
                }
            }
        }
    }
}
