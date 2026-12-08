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
    // ODSŁANIANIE ODPOWIEDZI I ANIMACJE
    // =========================================================================

    private void RevealAnswerAndCover(bool isSuccess)
    {
        if (songTitleDisplay != null)
        {
            songTitleDisplay.text = correctAnswer;
            songTitleDisplay.color = colTextPrimary;

            if (titleAnimRoutine != null) StopCoroutine(titleAnimRoutine);
            titleAnimRoutine = StartCoroutine(AnimateTitlePopup());
        }

        if (albumCover != null)
        {
            StartCoroutine(FlipAndRevealCover(isSuccess));
        }
    }

    private void RevealPartialArtistUnderCover()
    {
        if (songTitleDisplay != null)
        {
            songTitleDisplay.text = $"<size=76%><color=#FAD05A>WYKONAWCA TRAFIONY</color></size>\n<size=104%><color=#F4F6FA><b>{rawArtistName}</b></color></size>";
            songTitleDisplay.color = colTextPrimary;

            if (titleAnimRoutine != null) StopCoroutine(titleAnimRoutine);
            titleAnimRoutine = StartCoroutine(AnimateTitlePopup());
        }

        if (coverFrameBorderImg != null)
        {
            coverFrameBorderImg.color = new Color(partialColor.r, partialColor.g, partialColor.b, 0.65f);
        }
    }

    private IEnumerator AnimateTitlePopup()
    {
        RectTransform rt = songTitleDisplay.rectTransform;
        float t = 0f;
        float duration = 0.45f;

        songTitleDisplay.alpha = 0f;
        rt.localScale = Vector3.zero;

        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);

            rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.75f, 1f, EaseOutBack(k));
            songTitleDisplay.alpha = k;
            yield return null;
        }

        rt.localScale = Vector3.one;
        songTitleDisplay.alpha = 1f;
    }

    private IEnumerator FlipAndRevealCover(bool isSuccess)
    {
        Transform targetToFlip = coverFrameObj != null ? coverFrameObj.transform : albumCover.transform;
        Vector3 baseScale = coverFrameObj != null ? initialCoverFrameScale : Vector3.one;

        if (coverFrameBorderImg != null)
        {
            Color resCol = isSuccess ? correctColor : wrongColor;
            coverFrameBorderImg.color = new Color(resCol.r, resCol.g, resCol.b, 0.72f);
        }

        float halfDuration = 0.16f;
        float t = 0f;
        while (t < halfDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / halfDuration);
            float scaleX = Mathf.Lerp(baseScale.x, 0f, k);
            targetToFlip.localScale = new Vector3(scaleX, baseScale.y * 1.04f, baseScale.z);
            yield return null;
        }

        if (coverMysteryQuestionText != null)
            coverMysteryQuestionText.gameObject.SetActive(false);

        if (currentFullCoverTex != null)
        {
            albumCover.texture = currentFullCoverTex;
        }
        albumCover.color = Color.white;

        t = 0f;
        float secondDuration = 0.26f;
        while (t < secondDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / secondDuration);
            float scaleX = Mathf.LerpUnclamped(0f, baseScale.x, EaseOutBack(k));
            float scaleY = Mathf.Lerp(baseScale.y * 1.04f, baseScale.y, k);
            targetToFlip.localScale = new Vector3(scaleX, scaleY, baseScale.z);
            yield return null;
        }

        targetToFlip.localScale = baseScale;
    }

    // =========================================================================
    // SPRAWDZANIE ODPOWIEDZI I PUNKTACJA
    // =========================================================================

    private string NormalizeForComparison(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        text = text
            .Replace("²", "2")
            .Replace("³", "3")
            .Replace("¹", "1")
            .Replace("⁰", "0");

        if (string.IsNullOrEmpty(text)) return "";
        string clean = RemoveDiacritics(text).ToLower().Trim();
        clean = Regex.Replace(clean, @"[\s\-\–\—_.,!?'""()]+", " ").Trim();
        return clean;
    }

    private void SkipCurrentAttempt()
    {
        if (timeIndex < playTimes.Length - 1)
        {
            SetGuessAttemptRow(timeIndex, "Pominięto", GuessRowVisualState.Skipped);

            timeIndex++;
            SetupBars();
            UpdateProgress(0f);
            UpdateCoverMysteryState();
            UpdateGuessButtonLabel();

            if (timeIndex == playTimes.Length - 1)
            {
                ShowFeedback($"Ostatnia szansa ({CurrentPlayTime} s)", partialColor, false);
            }
            else
            {
                ShowFeedback($"Odblokowano {CurrentPlayTime} s nagrania", new Color(0.62f, 0.56f, 1.00f), false);
            }
        }
        else
        {
            SetGuessAttemptRow(timeIndex, "Pominięto", GuessRowVisualState.FinalLostRed);

            lost = true;
            currentStreak = 0;
            currentScore = 0;
            UpdateScoreUI();
            UpdateGuessButtonLabel();
            UpdateReverseButtonUI();
            UpdateEightBitButtonUI();
            ApplyClipForCurrentState(forceForward: true);

            ShowFeedback("Koniec szans — utwór odsłonięty", wrongColor, false);
            ShakeBackground();
            RevealAnswerAndCover(false);
            RecordCurrentSongToHistory(false, 0);
            RecordRoundResultInStats(false, timeIndex, 0);

            if (playRoutine != null) StopCoroutine(playRoutine);
            playRoutine = StartCoroutine(PlayFullSnippetOnEnd());
        }
    }

    public void CheckAnswer()
    {
        if (won || lost)
        {
            StartNewRound();
            return;
        }

        if (!isLoaded) return;

        if (isPlaylistDropdownOpen) SetPlaylistDropdownOpen(false);
        HideSuggestions();

        string rawInput = guessInputField != null ? guessInputField.text : "";
        string trimmedInput = rawInput != null ? rawInput.Trim() : "";
        string playerGuess = NormalizeForComparison(rawInput);

        if (string.IsNullOrWhiteSpace(rawInput) || string.IsNullOrEmpty(playerGuess))
        {
            SkipCurrentAttempt();
            return;
        }

        string cleanArtist = NormalizeForComparison(rawArtistName);
        string cleanTitle = NormalizeForComparison(rawSongTitle);
        string cleanFullTitle = NormalizeForComparison(fullSongTitle);

        string cleanFullMatch = $"{cleanArtist} {cleanTitle}";
        string cleanReverseMatch = $"{cleanTitle} {cleanArtist}";
        string fullWithParensMatch = $"{cleanArtist} {cleanFullTitle}";
        string fullReverseWithParensMatch = $"{cleanFullTitle} {cleanArtist}";

        bool isFullWin = (playerGuess == cleanFullMatch) ||
                         (playerGuess == cleanReverseMatch) ||
                         (playerGuess == cleanTitle) ||
                         (!string.IsNullOrEmpty(cleanFullTitle) && (
                             playerGuess == cleanFullTitle ||
                             playerGuess == fullWithParensMatch ||
                             playerGuess == fullReverseWithParensMatch ||
                             GetLevenshteinDistance(playerGuess, fullWithParensMatch) <= 2 ||
                             GetLevenshteinDistance(playerGuess, cleanFullTitle) <= 1
                         )) ||
                         (GetLevenshteinDistance(playerGuess, cleanFullMatch) <= 2) ||
                         (GetLevenshteinDistance(playerGuess, cleanReverseMatch) <= 2) ||
                         (GetLevenshteinDistance(playerGuess, cleanTitle) <= 1);

        bool isArtistOnlyMatch = !isFullWin && (
            (playerGuess == cleanArtist) ||
            (GetLevenshteinDistance(playerGuess, cleanArtist) <= 1) ||
            (cleanArtist.Length >= 3 && playerGuess.StartsWith(cleanArtist + " "))
        );

        if (isFullWin)
        {
            won = true;
            string displayTitleForRow = !string.IsNullOrEmpty(fullSongTitle) ? fullSongTitle : rawSongTitle;
            SetGuessAttemptRow(timeIndex, $"{rawArtistName} - {displayTitleForRow}", GuessRowVisualState.WonGreen);

            int basePoints = 0;
            if (timeIndex == 0) basePoints = 1000;
            else if (timeIndex == 1) basePoints = 800;
            else if (timeIndex == 2) basePoints = 600;
            else if (timeIndex == 3) basePoints = 400;
            else basePoints = 200;

            int streakBonus = currentStreak * 100;
            float modeMult = GetActiveModeMultiplier();
            int pointsEarned = Mathf.RoundToInt((basePoints + streakBonus) * modeMult);

            currentScore += pointsEarned;
            currentStreak++;

            if (currentScore > highScore)
            {
                highScore = currentScore;
                PlayerPrefs.SetInt("HighScore", highScore);
                PlayerPrefs.Save();
            }

            UpdateScoreUI();
            UpdateGuessButtonLabel();
            UpdateReverseButtonUI();
            UpdateEightBitButtonUI();
            ApplyClipForCurrentState(forceForward: true);
            ShowFeedback($"BRAWO!  +{pointsEarned} PKT", correctColor, true);
            RevealAnswerAndCover(true);
            RecordCurrentSongToHistory(true, pointsEarned);
            RecordRoundResultInStats(true, timeIndex, pointsEarned);

            if (playRoutine != null) StopCoroutine(playRoutine);
            playRoutine = StartCoroutine(PlayFullSnippetOnEnd());
        }
        else if (isArtistOnlyMatch)
        {
            SetGuessAttemptRow(timeIndex, $"{rawArtistName} — ...", GuessRowVisualState.PartialArtist);

            ignoreInputCallback = true;
            guessInputField.text = "";
            ignoreInputCallback = false;
            HideSuggestions();

            if (!artistGuessedInThisRound)
            {
                artistGuessedInThisRound = true;
                float modeMult = GetActiveModeMultiplier();
                int artistBonus = Mathf.RoundToInt(150 * modeMult);
                currentScore += artistBonus;
                playerStats.totalScoreAccumulated += artistBonus;
                SavePlayerStats();

                if (currentScore > highScore)
                {
                    highScore = currentScore;
                    PlayerPrefs.SetInt("HighScore", highScore);
                    PlayerPrefs.Save();
                }

                UpdateScoreUI();
                RevealPartialArtistUnderCover();
                UpdateInputPlaceholderText();
                ShowFeedback($"Dobry wykonawca: {rawArtistName} (+{artistBonus} pkt) — wpisz tytuł", partialColor, true);
            }
            else
            {
                ShowFeedback($"Wykonawca to {rawArtistName} — wpisz właściwy tytuł", partialColor, true);
            }

            UpdateGuessButtonLabel();
            guessInputField.ActivateInputField();
        }
        else
        {
            string recordedGuess = (artistGuessedInThisRound && !trimmedInput.Contains("-"))
                ? $"{rawArtistName} - {trimmedInput}"
                : trimmedInput;

            if (timeIndex == playTimes.Length - 2)
            {
                SetGuessAttemptRow(timeIndex, recordedGuess, GuessRowVisualState.WrongAttempt);

                timeIndex++;
                ignoreInputCallback = true;
                guessInputField.text = "";
                ignoreInputCallback = false;
                UpdateGuessButtonLabel();
                SetupBars();
                UpdateProgress(0f);
                UpdateCoverMysteryState();

                string msg = artistGuessedInThisRound
                    ? $"Zły tytuł ({rawArtistName}) — ostatnia szansa ({CurrentPlayTime} s)"
                    : $"Pudło — ostatnia szansa ({CurrentPlayTime} s)";
                ShowFeedback(msg, wrongColor, false);
                ShakeBackground();
            }
            else if (timeIndex >= playTimes.Length - 1)
            {
                SetGuessAttemptRow(timeIndex, recordedGuess, GuessRowVisualState.FinalLostRed);

                lost = true;
                currentStreak = 0;
                currentScore = 0;
                UpdateScoreUI();
                UpdateReverseButtonUI();
                UpdateEightBitButtonUI();
                ApplyClipForCurrentState(forceForward: true);

                ignoreInputCallback = true;
                guessInputField.text = "";
                ignoreInputCallback = false;
                UpdateGuessButtonLabel();
                ShowFeedback("Koniec szans — utwór odsłonięty", wrongColor, false);
                ShakeBackground();
                RevealAnswerAndCover(false);
                RecordCurrentSongToHistory(false, 0);
                RecordRoundResultInStats(false, timeIndex, 0);

                if (playRoutine != null) StopCoroutine(playRoutine);
                playRoutine = StartCoroutine(PlayFullSnippetOnEnd());
            }
            else
            {
                SetGuessAttemptRow(timeIndex, recordedGuess, GuessRowVisualState.WrongAttempt);

                timeIndex++;
                ignoreInputCallback = true;
                guessInputField.text = "";
                ignoreInputCallback = false;
                UpdateGuessButtonLabel();
                SetupBars();
                UpdateProgress(0f);
                UpdateCoverMysteryState();

                string msg = artistGuessedInThisRound
                    ? $"Zły tytuł — odblokowano {CurrentPlayTime} s"
                    : $"Pudło — odblokowano {CurrentPlayTime} s nagrania";
                ShowFeedback(msg, wrongColor, false);
                ShakeBackground();
            }
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = $"<color=#8E96AA>PUNKTY</color>   <color=#F4F6FA><b>{currentScore}</b></color>";
            RefreshStatBadgeSize(scoreText);
        }
        if (streakText != null)
        {
            streakText.text = $"<color=#8E96AA>SERIA</color>   <color=#A594FF><b>{currentStreak}x</b></color>";
            RefreshStatBadgeSize(streakText);
        }
        if (highScoreText != null)
        {
            highScoreText.text = $"<color=#8E96AA>REKORD</color>   <color=#FAD05A><b>{highScore}</b></color>";
            RefreshStatBadgeSize(highScoreText);
        }
    }

    private int GetLevenshteinDistance(string s, string t)
    {
        int n = s.Length;
        int m = t.Length;
        int[,] d = new int[n + 1, m + 1];
        if (n == 0) return m;
        if (m == 0) return n;
        for (int i = 0; i <= n; d[i, 0] = i++) { }
        for (int j = 0; j <= m; d[0, j] = j++) { }
        for (int i = 1; i <= n; i++)
        {
            for (int j = 1; j <= m; j++)
            {
                int cost = (t[j - 1] == s[i - 1]) ? 0 : 1;
                d[i, j] = Mathf.Min(Mathf.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
            }
        }
        return d[n, m];
    }
    private string RemoveDiacritics(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        var normalizedString = text.Normalize(NormalizationForm.FormKD);
        var stringBuilder = new StringBuilder();
        foreach (var c in normalizedString)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != UnicodeCategory.NonSpacingMark)
            {
                if (c == 'ł') stringBuilder.Append('l');
                else if (c == 'Ł') stringBuilder.Append('L');
                else stringBuilder.Append(c);
            }
        }
        return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
    }
    // =========================================================================
    // NOWA RUNDA
    // =========================================================================

    public void StartNewRound()
    {
        if (isPlaylistDropdownOpen) SetPlaylistDropdownOpen(false);

        if (isLoaded && !won && !lost)
        {
            RecordCurrentSongToHistory(false, 0);
            RecordRoundResultInStats(false, timeIndex, 0);
        }

        if (!won)
        {
            currentScore = 0;
            currentStreak = 0;
            UpdateScoreUI();
        }

        won = false;
        lost = false;
        isLoaded = false;
        isFullSnippetPaused = false;
        artistGuessedInThisRound = false;
        playedForwardInThisRound = false;
        playedCleanAudioInThisRound = false;
        timeIndex = 0;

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

        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            playRoutine = null;
        }

        if (coverRoutine != null)
        {
            StopCoroutine(coverRoutine);
            coverRoutine = null;
        }

        ClearLoadedClips();

        if (feedbackCanvasGroup != null)
        {
            feedbackCanvasGroup.alpha = 0f;
        }
        else if (feedbackText != null)
        {
            feedbackText.alpha = 0f;
        }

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

        if (cachedValidTracks != null && cachedValidTracks.Count > 0)
        {
            LoadNextTrack();
        }
        else
        {
            StartCoroutine(FetchSpecificPlaylistAndPickSong(userId, targetPlaylistName));
        }
    }
}
