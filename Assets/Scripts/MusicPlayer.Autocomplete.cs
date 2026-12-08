using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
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
    // AUTOCOMPLETE (LISTA PODPOWIEDZI + NAWIGACJA TAB / STRZAŁKI / ENTER)
    // =========================================================================

    private int selectedSuggestionIndex = -1;
    private int suggestionAppliedFrame = -1;
    private string lastAutoCompleteQuery = "";
    private Vector2 lastMousePosForSuggestions = new Vector2(-9999f, -9999f);

    private static readonly Color colSuggestionNormalBg = new Color(1f, 1f, 1f, 0.04f);
    private static readonly Color colSuggestionSelectedBg = new Color(0.42f, 0.36f, 0.82f, 0.58f);

    private void HandleAutoCompleteKeyboardNavigation()
    {
        if (dropdownPanel == null || !dropdownPanel.activeSelf) return;
        if (currentMatches == null || currentMatches.Count == 0) return;
        if (!isLoaded || won || lost) return;

        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null) return;

        bool tabPressed = kb.tabKey.wasPressedThisFrame;
        bool downPressed = kb.downArrowKey.wasPressedThisFrame;
        bool upPressed = kb.upArrowKey.wasPressedThisFrame;
        bool shiftHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

        if (tabPressed || downPressed || upPressed)
        {
            int dir = (upPressed || (tabPressed && shiftHeld)) ? -1 : 1;

            if (selectedSuggestionIndex < 0 || selectedSuggestionIndex >= currentMatches.Count)
            {
                selectedSuggestionIndex = 0;
            }
            else
            {
                selectedSuggestionIndex = (selectedSuggestionIndex + dir + currentMatches.Count) % currentMatches.Count;
            }

            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null)
            {
                lastMousePosForSuggestions = mouse.position.ReadValue();
            }

            UpdateSuggestionHighlight();
            ScrollToSuggestionIndex(selectedSuggestionIndex);

            if (guessInputField != null)
            {
                StartCoroutine(KeepInputFocusAfterNavigationRoutine());
            }
            return;
        }

        bool enterPressed = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
        if (enterPressed)
        {
            int idxToPick = (selectedSuggestionIndex >= 0 && selectedSuggestionIndex < currentMatches.Count)
                ? selectedSuggestionIndex
                : 0;

            suggestionAppliedFrame = Time.frameCount;
            ApplySuggestion(currentMatches[idxToPick].displayText);
        }
    }

    private IEnumerator KeepInputFocusAfterNavigationRoutine()
    {
        yield return null;
        if (guessInputField != null && !won && !lost)
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != guessInputField.gameObject)
            {
                EventSystem.current.SetSelectedGameObject(guessInputField.gameObject);
            }
            guessInputField.ActivateInputField();
            int len = guessInputField.text != null ? guessInputField.text.Length : 0;
            guessInputField.caretPosition = len;
            guessInputField.selectionAnchorPosition = len;
            guessInputField.selectionFocusPosition = len;
        }
    }

    private void OnGuessSubmitted(string text)
    {
        if (!isLoaded || won || lost) return;
        if (suggestionAppliedFrame == Time.frameCount) return;

        if (dropdownPanel != null && dropdownPanel.activeSelf && currentMatches != null && currentMatches.Count > 0)
        {
            int idxToPick = (selectedSuggestionIndex >= 0 && selectedSuggestionIndex < currentMatches.Count)
                ? selectedSuggestionIndex
                : 0;

            suggestionAppliedFrame = Time.frameCount;
            ApplySuggestion(currentMatches[idxToPick].displayText);
            return;
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            HideSuggestions();
            CheckAnswer();
        }
    }

    private void CreateScrollableAutoCompleteUI()
    {
        // Wyłącza domyślną nawigację EventSystemu (Tab / strzałki) i blokuje wstawianie znaku '\t' do pola
        guessInputField.navigation = new Navigation { mode = Navigation.Mode.None };
        var previousValidator = guessInputField.onValidateInput;
        guessInputField.onValidateInput = (string text, int charIndex, char addedChar) =>
        {
            if (addedChar == '\t') return '\0';
            return previousValidator != null ? previousValidator(text, charIndex, addedChar) : addedChar;
        };

        RectTransform inputRt = guessInputField.GetComponent<RectTransform>();

        dropdownPanel = new GameObject("AutoCompleteScrollPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dropdownPanel.transform.SetParent(inputRt, false);
        dropdownPanel.transform.SetAsLastSibling();

        RectTransform panelRt = dropdownPanel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0f, 0f);
        panelRt.anchorMax = new Vector2(1f, 0f);
        panelRt.pivot = new Vector2(0.5f, 1f);
        panelRt.anchoredPosition = new Vector2(0f, -6f);
        panelRt.sizeDelta = new Vector2(0f, maxVisibleSuggestions * itemHeight + 10f);

        ApplyGlassSurface(dropdownPanel, new Color(0.075f, 0.085f, 0.130f, 0.995f), new Color(1f, 1f, 1f, 0.18f), false);

        dropdownScrollRect = dropdownPanel.AddComponent<ScrollRect>();
        dropdownScrollRect.horizontal = false;
        dropdownScrollRect.vertical = true;
        dropdownScrollRect.movementType = ScrollRect.MovementType.Clamped;
        dropdownScrollRect.scrollSensitivity = scrollSensitivity;
        dropdownScrollRect.inertia = true;
        dropdownScrollRect.decelerationRate = 0.08f;

        GameObject viewportObj = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
        viewportObj.transform.SetParent(dropdownPanel.transform, false);

        RectTransform viewportRt = viewportObj.GetComponent<RectTransform>();
        viewportRt.anchorMin = Vector2.zero;
        viewportRt.anchorMax = Vector2.one;
        viewportRt.offsetMin = new Vector2(6f, 5f);
        viewportRt.offsetMax = new Vector2(-12f, -5f);

        Image vpImg = viewportObj.GetComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0.01f);

        GameObject scrollbarObj = new GameObject("Scrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
        scrollbarObj.transform.SetParent(dropdownPanel.transform, false);
        RectTransform sbRt = scrollbarObj.GetComponent<RectTransform>();
        sbRt.anchorMin = new Vector2(1f, 0f);
        sbRt.anchorMax = new Vector2(1f, 1f);
        sbRt.pivot = new Vector2(1f, 1f);
        sbRt.offsetMin = new Vector2(-8f, 6f);
        sbRt.offsetMax = new Vector2(-4f, -6f);

        Image sbBg = scrollbarObj.GetComponent<Image>();
        sbBg.sprite = pillFillSprite;
        sbBg.type = Image.Type.Sliced;
        sbBg.color = new Color(1f, 1f, 1f, 0.05f);

        GameObject slidingArea = new GameObject("SlidingArea", typeof(RectTransform));
        slidingArea.transform.SetParent(scrollbarObj.transform, false);
        RectTransform saRt = slidingArea.GetComponent<RectTransform>();
        saRt.anchorMin = Vector2.zero;
        saRt.anchorMax = Vector2.one;
        saRt.offsetMin = Vector2.zero;
        saRt.offsetMax = Vector2.zero;

        GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handleObj.transform.SetParent(slidingArea.transform, false);
        RectTransform handleRt = handleObj.GetComponent<RectTransform>();
        handleRt.anchorMin = Vector2.zero;
        handleRt.anchorMax = Vector2.one;
        handleRt.offsetMin = Vector2.zero;
        handleRt.offsetMax = Vector2.zero;

        Image handleImg = handleObj.GetComponent<Image>();
        handleImg.sprite = pillFillSprite;
        handleImg.type = Image.Type.Sliced;
        handleImg.color = new Color(1f, 1f, 1f, 0.28f);

        Scrollbar scrollbar = scrollbarObj.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handleRt;
        scrollbar.targetGraphic = handleImg;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };

        GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentObj.transform.SetParent(viewportObj.transform, false);

        contentRect = contentObj.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup vlg = contentObj.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(0, 0, 0, 0);
        vlg.spacing = 3f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = contentObj.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        dropdownScrollRect.viewport = viewportRt;
        dropdownScrollRect.content = contentRect;
        dropdownScrollRect.verticalScrollbar = scrollbar;
        dropdownScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        TMP_FontAsset fontToUse = runtimeCrispFont != null
            ? runtimeCrispFont
            : (guessInputField.textComponent != null ? guessInputField.textComponent.font : null);

        for (int i = 0; i < maxSearchResults; i++)
        {
            int index = i;
            GameObject itemObj = new GameObject($"SuggestionItem_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            itemObj.transform.SetParent(contentObj.transform, false);

            LayoutElement le = itemObj.GetComponent<LayoutElement>();
            le.minHeight = itemHeight;
            le.preferredHeight = itemHeight;

            Image itemBg = itemObj.GetComponent<Image>();
            itemBg.sprite = roundedSmallFillSprite;
            itemBg.type = Image.Type.Sliced;
            itemBg.pixelsPerUnitMultiplier = 2f;
            itemBg.color = colSuggestionNormalBg;

            Button btn = itemObj.GetComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.22f, 1.25f, 1.38f, 1f);
            cb.pressedColor = new Color(1.05f, 1.08f, 1.22f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.85f, 0.85f, 0.85f, 0.6f);
            cb.fadeDuration = 0.06f;
            btn.colors = cb;

            btn.onClick.AddListener(() =>
            {
                if (index < currentMatches.Count)
                {
                    ApplySuggestion(currentMatches[index].displayText);
                }
            });

            // Reaguje na kursor myszy wyłącznie wtedy, gdy mysz faktycznie się poruszyła
            EventTrigger trigger = itemObj.AddComponent<EventTrigger>();
            EventTrigger.Entry enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enterEntry.callback.AddListener((_) =>
            {
                if (index >= currentMatches.Count || selectedSuggestionIndex == index) return;

                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse != null)
                {
                    Vector2 curPos = mouse.position.ReadValue();
                    if (Vector2.Distance(curPos, lastMousePosForSuggestions) < 2f) return;
                    lastMousePosForSuggestions = curPos;
                }

                selectedSuggestionIndex = index;
                UpdateSuggestionHighlight();
            });
            trigger.triggers.Add(enterEntry);

            GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(itemObj.transform, false);

            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(12f, 2f);
            textRt.offsetMax = new Vector2(-10f, -2f);

            TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
            if (fontToUse != null) tmp.font = fontToUse;
            tmp.fontSize = 14.5f;
            tmp.color = colTextPrimary;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.lineSpacing = -4f;
            tmp.richText = true;
            tmp.extraPadding = true;
            tmp.raycastTarget = false;

            suggestionButtons.Add(btn);
            suggestionLabels.Add(tmp);
        }

        dropdownPanel.SetActive(false);
    }

    private void UpdateSuggestionHighlight()
    {
        for (int i = 0; i < suggestionButtons.Count; i++)
        {
            if (suggestionButtons[i] == null) continue;
            Image bg = suggestionButtons[i].GetComponent<Image>();
            if (bg == null) continue;

            bool isSelected = (i == selectedSuggestionIndex) && (i < currentMatches.Count);
            bg.color = isSelected ? colSuggestionSelectedBg : colSuggestionNormalBg;
        }
    }

    private void ScrollToSuggestionIndex(int index)
    {
        if (dropdownScrollRect == null || contentRect == null || dropdownScrollRect.viewport == null) return;
        if (index < 0 || index >= currentMatches.Count) return;

        float spacing = 3f;
        float topOffset = 0f;
        float selectedHeight = itemHeight;

        for (int i = 0; i <= index && i < suggestionButtons.Count; i++)
        {
            LayoutElement le = suggestionButtons[i].GetComponent<LayoutElement>();
            float h = le != null ? le.preferredHeight : itemHeight;
            if (i < index)
            {
                topOffset += h + spacing;
            }
            else
            {
                selectedHeight = h;
            }
        }

        float bottomOffset = topOffset + selectedHeight;
        float viewportHeight = dropdownScrollRect.viewport.rect.height;
        float contentHeight = contentRect.rect.height;
        float maxScroll = Mathf.Max(0f, contentHeight - viewportHeight);

        float currentY = contentRect.anchoredPosition.y;
        if (topOffset < currentY)
        {
            currentY = topOffset;
        }
        else if (bottomOffset > currentY + viewportHeight)
        {
            currentY = bottomOffset - viewportHeight;
        }

        currentY = Mathf.Clamp(currentY, 0f, maxScroll);
        contentRect.anchoredPosition = new Vector2(contentRect.anchoredPosition.x, currentY);
    }

    private void BuildSuggestionsList(List<DeezerTrack> tracks)
    {
        allSuggestions.Clear();
        HashSet<string> seen = new HashSet<string>();

        foreach (var t in tracks)
        {
            if (t == null) continue;
            string artist = t.artist != null && !string.IsNullOrEmpty(t.artist.name) ? t.artist.name.Trim() : "Nieznany";
            ExtractTrackTitles(t, out string fullTitle, out string cleanTitle);

            string display = $"{artist} - {fullTitle}";
            string normSearch = NormalizeForComparison($"{artist} {fullTitle} {cleanTitle}");
            string normArtist = NormalizeForComparison(artist);

            if (!seen.Contains(normSearch))
            {
                seen.Add(normSearch);
                allSuggestions.Add(new SongSuggestion
                {
                    artist = artist,
                    title = fullTitle,
                    cleanTitle = cleanTitle,
                    displayText = display,
                    normalizedSearch = normSearch,
                    normalizedArtist = normArtist
                });
            }
        }

        Debug.Log($"<color=cyan>[AUTOCOMPLETE] Zbudowano bazę {allSuggestions.Count} podpowiedzi.</color>");
    }

    private string FormatPrettySuggestion(SongSuggestion item, string rawInput)
    {
        string cleanInput = rawInput != null ? rawInput.Trim() : "";
        string pattern = cleanInput.Length >= 1 ? Regex.Escape(cleanInput) : null;

        string artistPart = item.artist;
        if (pattern != null && !artistGuessedInThisRound)
        {
            artistPart = Regex.Replace(artistPart, pattern, "<color=#A594FF><b>$0</b></color>", RegexOptions.IgnoreCase);
        }

        string[] segments = Regex.Split(item.title, @"(\([^)]*\)|\[[^\]]*\])");
        StringBuilder titleBuilder = new StringBuilder();
        for (int i = 0; i < segments.Length; i++)
        {
            string seg = segments[i];
            if (string.IsNullOrEmpty(seg)) continue;

            bool isParenSegment = (seg.StartsWith("(") && seg.EndsWith(")")) ||
                                  (seg.StartsWith("[") && seg.EndsWith("]"));

            string highlightedSeg = pattern != null
                ? Regex.Replace(seg, pattern, "<color=#A594FF><b>$0</b></color>", RegexOptions.IgnoreCase)
                : seg;

            if (isParenSegment)
            {
                titleBuilder.Append($"<size=88%><color=#9AA2B8>{highlightedSeg}</color></size>");
            }
            else
            {
                titleBuilder.Append($"<color=#F4F6FA><b>{highlightedSeg}</b></color>");
            }
        }

        if (artistGuessedInThisRound)
        {
            return FormatSpecialGlyphsForTMP($"<color=#FAD05A>{artistPart}</color>  <color=#50586C>·</color>  {titleBuilder}");
        }

        return FormatSpecialGlyphsForTMP($"<color=#949CB2>{artistPart}</color>  <color=#50586C>·</color>  {titleBuilder}");
    }

    private void OnGuessInputChanged(string input)
    {
        UpdateGuessButtonLabel();
        if (isPlaylistDropdownOpen) SetPlaylistDropdownOpen(false);

        if (ignoreInputCallback || !isLoaded || won || lost)
        {
            HideSuggestions();
            return;
        }

        string query = NormalizeForComparison(input);

        int minChars = artistGuessedInThisRound ? 1 : 2;
        if (string.IsNullOrEmpty(query) || query.Length < minChars)
        {
            HideSuggestions();
            return;
        }

        bool isSameQuery = (query == lastAutoCompleteQuery) && dropdownPanel != null && dropdownPanel.activeSelf;
        int previousIndex = selectedSuggestionIndex;
        lastAutoCompleteQuery = query;

        currentMatches.Clear();
        string[] queryWords = query.Split(' ');
        string targetArtistNorm = NormalizeForComparison(rawArtistName);

        foreach (var item in allSuggestions)
        {
            if (artistGuessedInThisRound && item.normalizedArtist != targetArtistNorm)
            {
                continue;
            }

            bool matchesAllWords = true;
            foreach (var w in queryWords)
            {
                if (string.IsNullOrEmpty(w)) continue;
                if (!item.normalizedSearch.Contains(w))
                {
                    matchesAllWords = false;
                    break;
                }
            }

            if (matchesAllWords)
            {
                currentMatches.Add(item);
                if (currentMatches.Count >= maxSearchResults) break;
            }
        }

        RectTransform panelRt = dropdownPanel.GetComponent<RectTransform>();
        float inputWidth = guessInputField != null ? guessInputField.GetComponent<RectTransform>().rect.width : 460f;
        float availableTextWidth = Mathf.Max(140f, inputWidth - 40f);

        if (currentMatches.Count == 0)
        {
            selectedSuggestionIndex = -1;
            UpdateSuggestionHighlight();

            string emptyMsg = artistGuessedInThisRound
                ? $"<color=#8E96AA><i>Brak utworów {rawArtistName} pasujących do wpisu...</i></color>"
                : "<color=#8E96AA><i>Brak pasujących utworów na playliście...</i></color>";

            suggestionButtons[0].gameObject.SetActive(true);
            suggestionButtons[0].interactable = false;
            suggestionLabels[0].text = emptyMsg;

            Vector2 emptyPref = suggestionLabels[0].GetPreferredValues(emptyMsg, availableTextWidth, 0f);
            float emptyRowH = Mathf.Max(itemHeight, Mathf.Ceil(emptyPref.y + 14f));
            LayoutElement emptyLe = suggestionButtons[0].GetComponent<LayoutElement>();
            if (emptyLe != null)
            {
                emptyLe.minHeight = emptyRowH;
                emptyLe.preferredHeight = emptyRowH;
            }

            panelRt.sizeDelta = new Vector2(0f, emptyRowH + 10f);
            panelRt.anchoredPosition = new Vector2(0f, -6f);

            BringGuessInputAboveTable();
            dropdownPanel.SetActive(true);

            for (int i = 1; i < maxSearchResults; i++)
            {
                suggestionButtons[i].gameObject.SetActive(false);
            }

            if (contentRect != null)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
                contentRect.anchoredPosition = Vector2.zero;
            }
            return;
        }

        // Zachowuje indeks jeśli zapytanie się nie zmieniło (np. odświeżenie w tle), w przeciwnym razie zaznacza pierwszy wynik
        if (isSameQuery && previousIndex >= 0 && previousIndex < currentMatches.Count)
        {
            selectedSuggestionIndex = previousIndex;
        }
        else
        {
            selectedSuggestionIndex = 0;
        }

        int visibleCount = Mathf.Min(currentMatches.Count, maxVisibleSuggestions);
        float visibleRowsHeightSum = 0f;

        for (int i = 0; i < maxSearchResults; i++)
        {
            if (i < currentMatches.Count)
            {
                suggestionButtons[i].gameObject.SetActive(true);
                suggestionButtons[i].interactable = true;

                string prettyText = FormatPrettySuggestion(currentMatches[i], input);
                suggestionLabels[i].text = prettyText;

                Vector2 pref = suggestionLabels[i].GetPreferredValues(prettyText, availableTextWidth, 0f);
                float rowH = Mathf.Max(itemHeight, Mathf.Ceil(pref.y + 14f));

                LayoutElement le = suggestionButtons[i].GetComponent<LayoutElement>();
                if (le != null)
                {
                    le.minHeight = rowH;
                    le.preferredHeight = rowH;
                }

                if (i < visibleCount)
                {
                    visibleRowsHeightSum += rowH;
                }
            }
            else
            {
                suggestionButtons[i].gameObject.SetActive(false);
            }
        }

        UpdateSuggestionHighlight();

        float panelHeight = visibleRowsHeightSum + Mathf.Max(0, visibleCount - 1) * 3f + 10f;
        panelRt.sizeDelta = new Vector2(0f, panelHeight);
        panelRt.anchoredPosition = new Vector2(0f, -6f);

        BringGuessInputAboveTable();
        dropdownPanel.SetActive(true);

        if (dropdownScrollRect != null)
        {
            dropdownScrollRect.scrollSensitivity = scrollSensitivity;
            dropdownScrollRect.StopMovement();
        }

        if (contentRect != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            if (!isSameQuery)
            {
                contentRect.anchoredPosition = Vector2.zero;
            }
        }
        if (dropdownScrollRect != null && !isSameQuery)
        {
            dropdownScrollRect.verticalNormalizedPosition = 1f;
        }
        if (isSameQuery)
        {
            ScrollToSuggestionIndex(selectedSuggestionIndex);
        }
    }

    private void ApplySuggestion(string suggestionText)
    {
        suggestionText = ConvertSuperSubScriptsToPlainDigits(suggestionText);
        ignoreInputCallback = true;
        guessInputField.text = suggestionText;
        int len = suggestionText.Length;
        guessInputField.caretPosition = len;
        guessInputField.selectionAnchorPosition = len;
        guessInputField.selectionFocusPosition = len;
        ignoreInputCallback = false;

        UpdateGuessButtonLabel();
        HideSuggestions();
        guessInputField.ActivateInputField();
    }

    private void HideSuggestions()
    {
        selectedSuggestionIndex = -1;
        lastAutoCompleteQuery = "";
        currentMatches.Clear();
        if (dropdownPanel != null) dropdownPanel.SetActive(false);
    }
}