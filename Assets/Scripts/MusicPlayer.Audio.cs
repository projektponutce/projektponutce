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
    // KONTROLA GŁOŚNOŚCI (KARTA + DOPRACOWANY SUWAK)
    // =========================================================================

    private float EffectiveVolume => isAudioMuted ? 0f : Mathf.Clamp01(masterVolume);

    private void LoadVolumeSettings()
    {
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VOLUME_PREFS_KEY, masterVolume));
        isAudioMuted = PlayerPrefs.GetInt(MUTED_PREFS_KEY, 0) == 1;
        volumeBeforeMute = masterVolume > 0.02f ? masterVolume : 0.85f;
        ApplyEffectiveVolumeToAudioSource();
    }

    private void SaveVolumeSettings()
    {
        PlayerPrefs.SetFloat(VOLUME_PREFS_KEY, masterVolume);
        PlayerPrefs.SetInt(MUTED_PREFS_KEY, isAudioMuted ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ApplyEffectiveVolumeToAudioSource()
    {
        if (audioSource != null)
        {
            audioSource.volume = EffectiveVolume;
        }
    }

    private void ApplyVolumeWidgetTransform()
    {
        if (volumeWidgetRootRt == null) return;

        float safeScale = Mathf.Clamp(volumeWidgetScale, 0.3f, 4.0f);
        volumeWidgetRootRt.localScale = new Vector3(safeScale, safeScale, 1f);
        volumeWidgetRootRt.anchoredPosition = new Vector2(44f, 44f) + volumeWidgetOffset;
    }

    public void SetMasterVolume(float value)
    {
        if (ignoreVolumeSliderCallback) return;

        masterVolume = Mathf.Clamp01(value);
        if (masterVolume > 0.005f)
        {
            isAudioMuted = false;
            volumeBeforeMute = masterVolume;
        }
        else
        {
            isAudioMuted = true;
        }

        ApplyEffectiveVolumeToAudioSource();
        SaveVolumeSettings();
        RefreshVolumeWidgetUI();
    }

    public void ToggleMuteAudio()
    {
        if (isAudioMuted)
        {
            isAudioMuted = false;
            if (masterVolume <= 0.02f)
            {
                masterVolume = volumeBeforeMute > 0.02f ? volumeBeforeMute : 0.85f;
            }
        }
        else
        {
            if (masterVolume > 0.02f)
            {
                volumeBeforeMute = masterVolume;
            }
            isAudioMuted = true;
        }

        ApplyEffectiveVolumeToAudioSource();
        SaveVolumeSettings();
        RefreshVolumeWidgetUI();
    }

    private void HandleVolumeScrollWheel()
    {
        if (volumeWidgetRootRt == null || !volumeWidgetRootRt.gameObject.activeInHierarchy) return;

        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse == null) return;

        float scrollY = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scrollY) < 0.01f) return;

        Vector2 mousePos = mouse.position.ReadValue();
        if (RectTransformUtility.RectangleContainsScreenPoint(volumeWidgetRootRt, mousePos, null))
        {
            float baseVol = isAudioMuted ? 0f : masterVolume;
            SetMasterVolume(Mathf.Clamp01(baseVol + Mathf.Sign(scrollY) * 0.05f));
        }
    }

    private void BuildVolumeSliderWidget(Canvas rootCanvas)
    {
        if (rootCanvas == null || volumeWidgetRootRt != null) return;

        GameObject rootObj = new GameObject("VolumeControlCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        rootObj.transform.SetParent(rootCanvas.transform, false);

        volumeWidgetRootRt = rootObj.GetComponent<RectTransform>();
        volumeWidgetRootRt.anchorMin = new Vector2(0f, 0f);
        volumeWidgetRootRt.anchorMax = new Vector2(0f, 0f);
        volumeWidgetRootRt.pivot = new Vector2(0f, 0f);
        volumeWidgetRootRt.sizeDelta = new Vector2(244f, 46f);
        ApplyVolumeWidgetTransform();

        ApplyGlassSurface(rootObj, colSurfaceDark, new Color(1f, 1f, 1f, 0.11f), false);

        // Przycisk wyciszenia z wektorową ikoną głośnika
        GameObject muteBtnObj = new GameObject("MuteToggleButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        muteBtnObj.transform.SetParent(volumeWidgetRootRt, false);
        RectTransform mRt = muteBtnObj.GetComponent<RectTransform>();
        mRt.anchorMin = new Vector2(0f, 0.5f);
        mRt.anchorMax = new Vector2(0f, 0.5f);
        mRt.pivot = new Vector2(0f, 0.5f);
        mRt.anchoredPosition = new Vector2(8f, 0f);
        mRt.sizeDelta = new Vector2(32f, 32f);

        Image muteBtnBg = muteBtnObj.GetComponent<Image>();
        muteBtnBg.sprite = circleFillSprite;
        muteBtnBg.color = new Color(1f, 1f, 1f, 0.045f);

        Button muteBtn = muteBtnObj.GetComponent<Button>();
        ColorBlock mCb = muteBtn.colors;
        mCb.normalColor = Color.white;
        mCb.highlightedColor = new Color(1.35f, 1.38f, 1.50f, 1f);
        mCb.pressedColor = new Color(0.84f, 0.87f, 0.94f, 1f);
        mCb.fadeDuration = 0.07f;
        muteBtn.colors = mCb;
        muteBtn.onClick.AddListener(ToggleMuteAudio);

        GameObject spkIconObj = new GameObject("SpeakerIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        spkIconObj.transform.SetParent(muteBtnObj.transform, false);
        RectTransform spkRt = spkIconObj.GetComponent<RectTransform>();
        spkRt.anchorMin = new Vector2(0.5f, 0.5f);
        spkRt.anchorMax = new Vector2(0.5f, 0.5f);
        spkRt.anchoredPosition = Vector2.zero;
        spkRt.sizeDelta = new Vector2(21f, 21f);
        speakerBodyImg = spkIconObj.GetComponent<Image>();
        speakerBodyImg.sprite = speakerConeSprite;
        speakerBodyImg.color = colTextPrimary;
        speakerBodyImg.raycastTarget = false;

        GameObject wave1Obj = new GameObject("WaveInner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        wave1Obj.transform.SetParent(muteBtnObj.transform, false);
        RectTransform w1Rt = wave1Obj.GetComponent<RectTransform>();
        w1Rt.anchorMin = new Vector2(0.5f, 0.5f);
        w1Rt.anchorMax = new Vector2(0.5f, 0.5f);
        w1Rt.anchoredPosition = Vector2.zero;
        w1Rt.sizeDelta = new Vector2(21f, 21f);
        speakerWaveInnerImg = wave1Obj.GetComponent<Image>();
        speakerWaveInnerImg.sprite = speakerWaveArcInnerSprite;
        speakerWaveInnerImg.color = accentPrimaryColor;
        speakerWaveInnerImg.raycastTarget = false;

        GameObject wave2Obj = new GameObject("WaveOuter", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        wave2Obj.transform.SetParent(muteBtnObj.transform, false);
        RectTransform w2Rt = wave2Obj.GetComponent<RectTransform>();
        w2Rt.anchorMin = new Vector2(0.5f, 0.5f);
        w2Rt.anchorMax = new Vector2(0.5f, 0.5f);
        w2Rt.anchoredPosition = Vector2.zero;
        w2Rt.sizeDelta = new Vector2(21f, 21f);
        speakerWaveOuterImg = wave2Obj.GetComponent<Image>();
        speakerWaveOuterImg.sprite = speakerWaveArcOuterSprite;
        speakerWaveOuterImg.color = accentPrimaryColor;
        speakerWaveOuterImg.raycastTarget = false;

        GameObject crossObj = new GameObject("MuteSlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        crossObj.transform.SetParent(muteBtnObj.transform, false);
        speakerMuteCrossRt = crossObj.GetComponent<RectTransform>();
        speakerMuteCrossRt.anchorMin = new Vector2(0.5f, 0.5f);
        speakerMuteCrossRt.anchorMax = new Vector2(0.5f, 0.5f);
        speakerMuteCrossRt.anchoredPosition = new Vector2(5f, 0f);
        speakerMuteCrossRt.sizeDelta = new Vector2(10f, 2.2f);
        speakerMuteCrossRt.localRotation = Quaternion.Euler(0f, 0f, -45f);
        Image crossImg = crossObj.GetComponent<Image>();
        crossImg.sprite = capsuleFillSprite;
        crossImg.type = Image.Type.Sliced;
        crossImg.pixelsPerUnitMultiplier = 64f / 2.2f;
        crossImg.color = wrongColor;
        crossImg.raycastTarget = false;

        // Suwak głośności
        GameObject sliderObj = new GameObject("VolumeSlider", typeof(RectTransform), typeof(Slider));
        sliderObj.transform.SetParent(volumeWidgetRootRt, false);
        RectTransform sRt = sliderObj.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0f, 0.5f);
        sRt.anchorMax = new Vector2(1f, 0.5f);
        sRt.offsetMin = new Vector2(46f, -14f);
        sRt.offsetMax = new Vector2(-54f, 14f);

        const float trackH = 6f;
        float trackPpu = 64f / trackH;

        // Gładki tor kapsułowy
        GameObject trackObj = new GameObject("TrackBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        trackObj.transform.SetParent(sliderObj.transform, false);
        RectTransform trRt = trackObj.GetComponent<RectTransform>();
        trRt.anchorMin = new Vector2(0f, 0.5f);
        trRt.anchorMax = new Vector2(1f, 0.5f);
        trRt.offsetMin = new Vector2(0f, -trackH * 0.5f);
        trRt.offsetMax = new Vector2(0f, trackH * 0.5f);
        Image trImg = trackObj.GetComponent<Image>();
        trImg.sprite = capsuleFillSprite;
        trImg.type = Image.Type.Sliced;
        trImg.pixelsPerUnitMultiplier = trackPpu;
        trImg.color = new Color(0.038f, 0.044f, 0.072f, 0.98f);
        trImg.raycastTarget = false;

        // Maska kapsuły dla wypełnienia
        GameObject fillAreaObj = new GameObject("FillArea", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
        fillAreaObj.transform.SetParent(sliderObj.transform, false);
        RectTransform faRt = fillAreaObj.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.5f);
        faRt.anchorMax = new Vector2(1f, 0.5f);
        faRt.offsetMin = new Vector2(0f, -trackH * 0.5f);
        faRt.offsetMax = new Vector2(0f, trackH * 0.5f);

        Image faMaskImg = fillAreaObj.GetComponent<Image>();
        faMaskImg.sprite = capsuleFillSprite;
        faMaskImg.type = Image.Type.Sliced;
        faMaskImg.pixelsPerUnitMultiplier = trackPpu;
        faMaskImg.color = Color.white;
        faMaskImg.raycastTarget = false;
        fillAreaObj.GetComponent<Mask>().showMaskGraphic = false;

        GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        fillObj.transform.SetParent(fillAreaObj.transform, false);
        RectTransform fRt = fillObj.GetComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = Vector2.zero;
        volumeSliderFillImg = fillObj.GetComponent<RawImage>();
        if (vibrantBarGradientSprite != null) volumeSliderFillImg.texture = vibrantBarGradientSprite.texture;
        volumeSliderFillImg.color = Color.white;
        volumeSliderFillImg.raycastTarget = false;

        // Subtelna obwódka toru
        GameObject trackRimObj = new GameObject("TrackRim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        trackRimObj.transform.SetParent(trackObj.transform, false);
        RectTransform trRimRt = trackRimObj.GetComponent<RectTransform>();
        trRimRt.anchorMin = Vector2.zero;
        trRimRt.anchorMax = Vector2.one;
        trRimRt.offsetMin = Vector2.zero;
        trRimRt.offsetMax = Vector2.zero;
        Image trRimImg = trackRimObj.GetComponent<Image>();
        trRimImg.sprite = capsuleBorderSprite;
        trRimImg.type = Image.Type.Sliced;
        trRimImg.pixelsPerUnitMultiplier = trackPpu;
        trRimImg.color = new Color(1f, 1f, 1f, 0.09f);
        trRimImg.raycastTarget = false;

        // Gałka suwaka (dokładne koło 12x12 px z miękką poświatą)
        GameObject handleAreaObj = new GameObject("HandleSlideArea", typeof(RectTransform));
        handleAreaObj.transform.SetParent(sliderObj.transform, false);
        RectTransform haRt = handleAreaObj.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(6f, 8f);
        haRt.offsetMax = new Vector2(-6f, -8f);

        GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handleObj.transform.SetParent(handleAreaObj.transform, false);
        RectTransform hRt = handleObj.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(12f, 0f);
        volumeHandleImg = handleObj.GetComponent<Image>();
        volumeHandleImg.sprite = circleFillSprite;
        volumeHandleImg.color = new Color(0.96f, 0.97f, 0.99f, 1f);

        GameObject handleGlowObj = new GameObject("HandleGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handleGlowObj.transform.SetParent(handleObj.transform, false);
        handleGlowObj.transform.SetAsFirstSibling();
        RectTransform glowRt = handleGlowObj.GetComponent<RectTransform>();
        glowRt.anchorMin = new Vector2(0.5f, 0.5f);
        glowRt.anchorMax = new Vector2(0.5f, 0.5f);
        glowRt.pivot = new Vector2(0.5f, 0.5f);
        glowRt.anchoredPosition = Vector2.zero;
        glowRt.sizeDelta = new Vector2(24f, 24f);
        volumeHandleGlowImg = handleGlowObj.GetComponent<Image>();
        volumeHandleGlowImg.sprite = radialGlowSprite;
        volumeHandleGlowImg.color = new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.45f);
        volumeHandleGlowImg.raycastTarget = false;

        volumeSliderUI = sliderObj.GetComponent<Slider>();
        volumeSliderUI.fillRect = fRt;
        volumeSliderUI.handleRect = hRt;
        volumeSliderUI.targetGraphic = volumeHandleImg;
        volumeSliderUI.direction = Slider.Direction.LeftToRight;
        volumeSliderUI.minValue = 0f;
        volumeSliderUI.maxValue = 1f;
        volumeSliderUI.wholeNumbers = false;
        volumeSliderUI.value = EffectiveVolume;
        volumeSliderUI.onValueChanged.AddListener(SetMasterVolume);

        // Etykieta procentowa po prawej stronie
        GameObject pctObj = new GameObject("VolumePercentLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        pctObj.transform.SetParent(volumeWidgetRootRt, false);
        RectTransform pRt = pctObj.GetComponent<RectTransform>();
        pRt.anchorMin = new Vector2(1f, 0f);
        pRt.anchorMax = new Vector2(1f, 1f);
        pRt.pivot = new Vector2(1f, 0.5f);
        pRt.anchoredPosition = new Vector2(-12f, 0f);
        pRt.sizeDelta = new Vector2(40f, 0f);

        volumePercentTmp = pctObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) volumePercentTmp.font = runtimeCrispFont;
        volumePercentTmp.fontSize = 12f;
        volumePercentTmp.fontStyle = FontStyles.Bold;
        volumePercentTmp.color = colTextPrimary;
        volumePercentTmp.alignment = TextAlignmentOptions.MidlineRight;
        volumePercentTmp.textWrappingMode = TextWrappingModes.NoWrap;
        volumePercentTmp.raycastTarget = false;
        SharpenSingleTMP(volumePercentTmp);

        RefreshVolumeWidgetUI();
    }

    // =========================================================================
    // PRZYCISK WYJŚCIA Z APLIKACJI (PRAWY DOLNY RÓG)
    // =========================================================================

    private void ApplyQuitButtonTransform()
    {
        if (quitButtonRootRt == null) return;

        float safeScale = Mathf.Clamp(quitButtonScale, 0.3f, 4.0f);
        quitButtonRootRt.localScale = new Vector3(safeScale, safeScale, 1f);
        quitButtonRootRt.anchoredPosition = new Vector2(-44f, 44f) + quitButtonOffset;
    }

    public void QuitApplication()
    {
        PlayerPrefs.Save();
        Debug.Log("<color=cyan>[SYSTEM] Zamykanie aplikacji PONUTCE...</color>");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void BuildQuitApplicationButton(Canvas rootCanvas)
    {
        if (rootCanvas == null || quitButtonRootRt != null) return;

        GameObject btnObj = new GameObject("QuitApplicationCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(rootCanvas.transform, false);

        quitButtonRootRt = btnObj.GetComponent<RectTransform>();
        quitButtonRootRt.anchorMin = new Vector2(1f, 0f);
        quitButtonRootRt.anchorMax = new Vector2(1f, 0f);
        quitButtonRootRt.pivot = new Vector2(1f, 0f);
        quitButtonRootRt.sizeDelta = new Vector2(142f, 48f);
        ApplyQuitButtonTransform();

        ApplyGlassSurface(
            btnObj,
            new Color(0.11f, 0.085f, 0.115f, 0.94f),
            new Color(wrongColor.r, wrongColor.g, wrongColor.b, 0.32f),
            false
        );

        Button quitBtn = btnObj.GetComponent<Button>();
        ColorBlock cb = quitBtn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.28f, 1.08f, 1.12f, 1f);
        cb.pressedColor = new Color(0.86f, 0.78f, 0.80f, 1f);
        cb.selectedColor = Color.white;
        cb.fadeDuration = 0.08f;
        quitBtn.colors = cb;
        quitBtn.onClick.AddListener(QuitApplication);

        // Proceduralna ikona wyjścia (futryna + strzałka)
        GameObject iconHolder = new GameObject("ExitIcon", typeof(RectTransform));
        iconHolder.transform.SetParent(quitButtonRootRt, false);
        RectTransform ihRt = iconHolder.GetComponent<RectTransform>();
        ihRt.anchorMin = new Vector2(0f, 0.5f);
        ihRt.anchorMax = new Vector2(0f, 0.5f);
        ihRt.pivot = new Vector2(0f, 0.5f);
        ihRt.anchoredPosition = new Vector2(18f, 0f);
        ihRt.sizeDelta = new Vector2(22f, 22f);

        CreateExitIconPart(iconHolder.transform, "DoorLeft", pillFillSprite, new Vector2(-7f, 0f), new Vector2(2.4f, 16f), wrongColor);
        CreateExitIconPart(iconHolder.transform, "DoorTop", pillFillSprite, new Vector2(-3.5f, 7f), new Vector2(9f, 2.4f), wrongColor);
        CreateExitIconPart(iconHolder.transform, "DoorBottom", pillFillSprite, new Vector2(-3.5f, -7f), new Vector2(9f, 2.4f), wrongColor);
        CreateExitIconPart(iconHolder.transform, "ArrowShaft", pillFillSprite, new Vector2(2f, 0f), new Vector2(9f, 2.4f), colTextPrimary);
        CreateExitIconPart(iconHolder.transform, "ArrowHead", playTriangleSprite, new Vector2(7.5f, 0f), new Vector2(8f, 9f), colTextPrimary);

        // Etykieta "WYJDŹ"
        GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(quitButtonRootRt, false);
        txtObj.transform.SetAsLastSibling();
        RectTransform tRt = txtObj.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = new Vector2(46f, 2f);
        tRt.offsetMax = new Vector2(-14f, -2f);

        TextMeshProUGUI quitTmp = txtObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) quitTmp.font = runtimeCrispFont;
        quitTmp.text = "WYJDŹ";
        quitTmp.fontSize = 14f;
        quitTmp.fontStyle = FontStyles.Bold;
        quitTmp.characterSpacing = 1.6f;
        quitTmp.color = colTextPrimary;
        quitTmp.alignment = TextAlignmentOptions.MidlineLeft;
        quitTmp.textWrappingMode = TextWrappingModes.NoWrap;
        quitTmp.raycastTarget = false;
        SharpenSingleTMP(quitTmp);
    }

    private void CreateExitIconPart(Transform parent, string partName, Sprite sprite, Vector2 pos, Vector2 size, Color col)
    {
        GameObject go = new GameObject(partName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = col;
        img.raycastTarget = false;
    }

    private void RefreshVolumeWidgetUI()
    {
        float eff = EffectiveVolume;
        bool mutedOrZero = isAudioMuted || eff <= 0.005f;

        if (volumeSliderUI != null)
        {
            ignoreVolumeSliderCallback = true;
            volumeSliderUI.value = eff;
            ignoreVolumeSliderCallback = false;
        }

        if (volumeSliderFillImg != null)
        {
            volumeSliderFillImg.uvRect = new Rect(0f, 0f, Mathf.Max(0.001f, eff), 1f);
            volumeSliderFillImg.color = mutedOrZero
                ? new Color(0.42f, 0.46f, 0.55f, 0.35f)
                : Color.white;
        }

        if (volumeHandleImg != null)
        {
            volumeHandleImg.color = mutedOrZero
                ? new Color(0.68f, 0.72f, 0.80f, 1f)
                : new Color(0.96f, 0.97f, 0.99f, 1f);
        }

        if (volumeHandleGlowImg != null)
        {
            volumeHandleGlowImg.color = mutedOrZero
                ? new Color(wrongColor.r, wrongColor.g, wrongColor.b, 0.25f)
                : new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.48f);
        }

        if (volumePercentTmp != null)
        {
            int pct = Mathf.RoundToInt(eff * 100f);
            volumePercentTmp.text = isAudioMuted ? "MUTE" : $"{pct}%";
            volumePercentTmp.color = isAudioMuted ? wrongColor : colTextPrimary;
        }

        if (speakerBodyImg != null)
        {
            speakerBodyImg.color = mutedOrZero ? colTextSecondary : colTextPrimary;
        }

        if (speakerWaveInnerImg != null)
        {
            speakerWaveInnerImg.color = accentPrimaryColor;
            speakerWaveInnerImg.gameObject.SetActive(!isAudioMuted && eff > 0.02f);
        }

        if (speakerWaveOuterImg != null)
        {
            speakerWaveOuterImg.color = accentPrimaryColor;
            speakerWaveOuterImg.gameObject.SetActive(!isAudioMuted && eff > 0.48f);
        }

        if (speakerMuteCrossRt != null)
        {
            speakerMuteCrossRt.gameObject.SetActive(isAudioMuted || eff <= 0.02f);
        }
    }

    // =========================================================================
    // TRYB OD TYŁU (REVERSE AUDIO + MNOŻNIK PUNKTÓW)
    // =========================================================================

    private AudioClip CreateReversedAudioClip(AudioClip source)
    {
        if (source == null || source.samples <= 0) return null;

        int channels = Mathf.Max(1, source.channels);
        int sampleCount = source.samples;
        float[] samples = new float[sampleCount * channels];
        source.GetData(samples, 0);

        float[] reversedSamples = new float[samples.Length];

        for (int i = 0; i < sampleCount; i++)
        {
            int dstFrame = sampleCount - 1 - i;
            for (int ch = 0; ch < channels; ch++)
            {
                reversedSamples[dstFrame * channels + ch] = samples[i * channels + ch];
            }
        }

        AudioClip revClip = AudioClip.Create(
            source.name + "_Reversed",
            sampleCount,
            channels,
            source.frequency,
            false
        );
        revClip.SetData(reversedSamples, 0);
        return revClip;
    }

    private void ApplyClipForCurrentState(bool forceForward = false)
    {
        if (audioSource == null) return;

        bool useReverse = !forceForward && reverseModeEnabled && !won && !lost;
        if (useReverse && reversedClip != null)
        {
            audioSource.clip = reversedClip;
        }
        else if (forwardClip != null)
        {
            audioSource.clip = forwardClip;
        }
    }

    private void ClearLoadedClips()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
        }

        if (forwardClip != null)
        {
            Destroy(forwardClip);
            forwardClip = null;
        }

        if (reversedClip != null)
        {
            Destroy(reversedClip);
            reversedClip = null;
        }
    }

    public void ToggleReverseMode()
    {
        if (won || lost) return;

        if (!reverseModeEnabled && playedForwardInThisRound)
        {
            ShowFeedback("Słuchałeś już normalnie — tryb od tyłu zablokowany", wrongColor, false);
            UpdateReverseButtonUI();
            return;
        }

        reverseModeEnabled = !reverseModeEnabled;

        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            playRoutine = null;
        }
        if (audioSource != null)
        {
            audioSource.Stop();
        }

        ApplyClipForCurrentState();
        UpdateProgress(0f);
        UpdateReverseButtonUI();

        ShowFeedback(
            reverseModeEnabled
                ? $"Tryb OD TYŁU włączony (x{reversePointsMultiplier:0.#} pkt)"
                : "Tryb normalny włączony",
            reverseModeEnabled ? new Color(0.62f, 0.56f, 1.00f) : colTextSecondary,
            false
        );
    }

    private void BuildReverseModeButton(Canvas rootCanvas)
    {
        if (rootCanvas == null || reverseToggleBtn != null) return;

        GameObject btnObj = new GameObject("ReverseModeButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(rootCanvas.transform, false);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        Vector2 basePos = proceduralPlayBtnRt != null
            ? proceduralPlayBtnRt.anchoredPosition + new Vector2(165f, 26f)
            : new Vector2(165f, 106f + centralControlsOffsetY);

        rt.anchoredPosition = basePos;
        rt.sizeDelta = new Vector2(164f, 48f);

        ApplyModeButtonSurface(btnObj);

        GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(btnObj.transform, false);
        txtObj.transform.SetAsLastSibling();
        RectTransform tRt = txtObj.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = new Vector2(10f, 2f);
        tRt.offsetMax = new Vector2(-10f, -2f);

        reverseToggleTmp = txtObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) reverseToggleTmp.font = runtimeCrispFont;
        reverseToggleTmp.fontSize = 13f;
        reverseToggleTmp.fontStyle = FontStyles.Bold;
        reverseToggleTmp.alignment = TextAlignmentOptions.Center;
        reverseToggleTmp.textWrappingMode = TextWrappingModes.NoWrap;
        reverseToggleTmp.raycastTarget = false;
        SharpenSingleTMP(reverseToggleTmp);

        reverseToggleBtn = btnObj.GetComponent<Button>();
        ColorBlock cb = reverseToggleBtn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.20f, 1.22f, 1.32f, 1f);
        cb.pressedColor = new Color(0.86f, 0.88f, 0.94f, 1f);
        cb.selectedColor = Color.white;
        cb.fadeDuration = 0.08f;
        reverseToggleBtn.colors = cb;
        reverseToggleBtn.onClick.AddListener(ToggleReverseMode);

        UpdateReverseButtonUI();
    }

    private void UpdateReverseButtonUI()
    {
        if (reverseToggleTmp == null || reverseToggleBtn == null) return;

        Image bg = reverseToggleBtn.GetComponent<Image>();
        int bonusPercent = Mathf.RoundToInt((reversePointsMultiplier - 1f) * 100f);
        bool lockedByNormalPlay = !reverseModeEnabled && playedForwardInThisRound && !won && !lost;

        reverseToggleBtn.interactable = !won && !lost && !lockedByNormalPlay;

        if (reverseModeEnabled)
        {
            reverseToggleTmp.text = $"OD TYŁU (x{reversePointsMultiplier:0.#})";
            reverseToggleTmp.color = Color.white;
            if (bg != null) bg.color = new Color(accentPrimaryColor.r * 0.55f, accentPrimaryColor.g * 0.45f, accentPrimaryColor.b * 0.95f, 0.95f);
        }
        else if (lockedByNormalPlay)
        {
            reverseToggleTmp.text = "OD TYŁU (ZABLOK.)";
            reverseToggleTmp.color = new Color(0.42f, 0.45f, 0.54f, 0.75f);
            if (bg != null) bg.color = new Color(0.06f, 0.07f, 0.10f, 0.75f);
        }
        else
        {
            reverseToggleTmp.text = $"OD TYŁU (+{bonusPercent}%)";
            reverseToggleTmp.color = colTextSecondary;
            if (bg != null) bg.color = colSurfaceDark;
        }
    }

    // =========================================================================
    // TRYB 8-BIT (RETRO BITCRUSHER & DOWNSAMPLER DSP + MNOŻNIK PUNKTÓW)
    // =========================================================================

    private void EnsureAudioFilterListener()
    {
        if (audioSource == null) return;

        isAudioSourceOnSameObject = (audioSource.gameObject == this.gameObject);

        if (!isAudioSourceOnSameObject)
        {
            EightBitAudioRelay relay = audioSource.GetComponent<EightBitAudioRelay>();
            if (relay == null)
            {
                relay = audioSource.gameObject.AddComponent<EightBitAudioRelay>();
            }
            relay.owner = this;
        }
    }

    private void OnAudioFilterRead(float[] data, int channels)
    {
        if (isAudioSourceOnSameObject)
        {
            ProcessEightBitAudioBuffer(data, channels);
        }
    }

    public void ProcessEightBitAudioBuffer(float[] data, int channels)
    {
        if (!eightBitModeEnabled || won || lost) return;
        if (data == null || data.Length == 0 || channels <= 0) return;

        int stepSize = Mathf.Clamp(eightBitDownsample, 2, 32);
        int bitDepth = Mathf.Clamp(eightBitDepth, 2, 8);
        float quantLevels = (1 << bitDepth) * 0.5f;

        if (eightBitHeldSamples == null || eightBitHeldSamples.Length < channels)
        {
            eightBitHeldSamples = new float[channels];
        }

        int frameCount = data.Length / channels;
        for (int f = 0; f < frameCount; f++)
        {
            bool captureNewSample = (eightBitHoldCounter <= 0);
            if (captureNewSample)
            {
                eightBitHoldCounter = stepSize;
            }
            eightBitHoldCounter--;

            int baseIdx = f * channels;
            for (int ch = 0; ch < channels; ch++)
            {
                if (captureNewSample)
                {
                    float s = Mathf.Clamp(data[baseIdx + ch], -1f, 1f);
                    eightBitHeldSamples[ch] = Mathf.Round(s * quantLevels) / quantLevels;
                }
                data[baseIdx + ch] = eightBitHeldSamples[ch];
            }
        }
    }

    public void ToggleEightBitMode()
    {
        if (won || lost) return;

        if (!eightBitModeEnabled && playedCleanAudioInThisRound)
        {
            ShowFeedback("Słuchałeś już czystej wersji — tryb 8-bit zablokowany", wrongColor, false);
            UpdateEightBitButtonUI();
            return;
        }

        eightBitModeEnabled = !eightBitModeEnabled;
        eightBitHoldCounter = 0;

        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            playRoutine = null;
        }
        if (audioSource != null)
        {
            audioSource.Stop();
        }

        UpdateProgress(0f);
        UpdateEightBitButtonUI();

        ShowFeedback(
            eightBitModeEnabled
                ? $"Tryb 8-BIT włączony (x{eightBitPointsMultiplier:0.#} pkt)"
                : "Tryb 8-BIT wyłączony",
            eightBitModeEnabled ? colEightBitAccent : colTextSecondary,
            false
        );
    }

    private void BuildEightBitModeButton(Canvas rootCanvas)
    {
        if (rootCanvas == null || eightBitToggleBtn != null) return;

        GameObject btnObj = new GameObject("EightBitModeButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(rootCanvas.transform, false);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        Vector2 basePos = proceduralPlayBtnRt != null
            ? proceduralPlayBtnRt.anchoredPosition + new Vector2(165f, -26f)
            : new Vector2(165f, 54f + centralControlsOffsetY);

        rt.anchoredPosition = basePos;
        rt.sizeDelta = new Vector2(164f, 48f);

        ApplyModeButtonSurface(btnObj);

        GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(btnObj.transform, false);
        txtObj.transform.SetAsLastSibling();
        RectTransform tRt = txtObj.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = new Vector2(10f, 2f);
        tRt.offsetMax = new Vector2(-10f, -2f);

        eightBitToggleTmp = txtObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) eightBitToggleTmp.font = runtimeCrispFont;
        eightBitToggleTmp.fontSize = 13f;
        eightBitToggleTmp.fontStyle = FontStyles.Bold;
        eightBitToggleTmp.alignment = TextAlignmentOptions.Center;
        eightBitToggleTmp.textWrappingMode = TextWrappingModes.NoWrap;
        eightBitToggleTmp.raycastTarget = false;
        SharpenSingleTMP(eightBitToggleTmp);

        eightBitToggleBtn = btnObj.GetComponent<Button>();
        ColorBlock cb = eightBitToggleBtn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.20f, 1.22f, 1.32f, 1f);
        cb.pressedColor = new Color(0.86f, 0.88f, 0.94f, 1f);
        cb.selectedColor = Color.white;
        cb.fadeDuration = 0.08f;
        eightBitToggleBtn.colors = cb;
        eightBitToggleBtn.onClick.AddListener(ToggleEightBitMode);

        UpdateEightBitButtonUI();
    }

    private void UpdateEightBitButtonUI()
    {
        if (eightBitToggleTmp == null || eightBitToggleBtn == null) return;

        Image bg = eightBitToggleBtn.GetComponent<Image>();
        int bonusPercent = Mathf.RoundToInt((eightBitPointsMultiplier - 1f) * 100f);
        bool lockedByCleanPlay = !eightBitModeEnabled && playedCleanAudioInThisRound && !won && !lost;

        eightBitToggleBtn.interactable = !won && !lost && !lockedByCleanPlay;

        if (eightBitModeEnabled)
        {
            eightBitToggleTmp.text = $"8-BIT (x{eightBitPointsMultiplier:0.#})";
            eightBitToggleTmp.color = Color.white;
            if (bg != null) bg.color = new Color(colEightBitAccent.r * 0.62f, colEightBitAccent.g * 0.62f, colEightBitAccent.b * 0.68f, 0.95f);
        }
        else if (lockedByCleanPlay)
        {
            eightBitToggleTmp.text = "8-BIT (ZABLOK.)";
            eightBitToggleTmp.color = new Color(0.42f, 0.45f, 0.54f, 0.75f);
            if (bg != null) bg.color = new Color(0.06f, 0.07f, 0.10f, 0.75f);
        }
        else
        {
            eightBitToggleTmp.text = $"8-BIT (+{bonusPercent}%)";
            eightBitToggleTmp.color = colTextSecondary;
            if (bg != null) bg.color = colSurfaceDark;
        }
    }

    private float GetActiveModeMultiplier()
    {
        float mult = 1f;
        if (reverseModeEnabled) mult *= reversePointsMultiplier;
        if (eightBitModeEnabled) mult *= eightBitPointsMultiplier;
        return mult;
    }
    // =========================================================================
    // ODTWARZANIE AUDIO I EFEKTY EKRANOWE
    // =========================================================================

    public void PlaySnippet()
    {
        if (isPlaylistDropdownOpen) SetPlaylistDropdownOpen(false);

        if (!isLoaded)
        {
            Debug.LogWarning($"[PLAY] Nie można teraz odtworzyć (isLoaded={isLoaded})");
            return;
        }

        // Po zakończeniu rundy przycisk Play działa jako Pauza / Wznów dla 30s fragmentu
        if (won || lost)
        {
            ToggleEndRoundSnippetPause();
            return;
        }

        ApplyClipForCurrentState();

        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            audioSource.Stop();
        }
        playRoutine = StartCoroutine(PlayForSeconds());
    }

    private void ToggleEndRoundSnippetPause()
    {
        if (audioSource == null) return;

        if (playRoutine != null)
        {
            if (isFullSnippetPaused)
            {
                isFullSnippetPaused = false;
                audioSource.UnPause();
            }
            else if (audioSource.isPlaying)
            {
                isFullSnippetPaused = true;
                audioSource.Pause();
            }
        }
        else
        {
            // Jeśli 30-sekundowy fragment dobiegł już do końca, ponowne kliknięcie puści go od nowa
            isFullSnippetPaused = false;
            playRoutine = StartCoroutine(PlayFullSnippetOnEnd());
        }
    }

    private IEnumerator PlayForSeconds()
    {
        if (audioSource == null || audioSource.clip == null) yield break;

        if (!reverseModeEnabled)
        {
            playedForwardInThisRound = true;
            UpdateReverseButtonUI();
        }

        if (!eightBitModeEnabled)
        {
            playedCleanAudioInThisRound = true;
            UpdateEightBitButtonUI();
        }

        eightBitHoldCounter = 0;
        currentBarMaxDuration = MaxPlayTime;
        SetBarStageMarkersVisible(true);
        audioSource.Stop();
        audioSource.volume = EffectiveVolume;
        audioSource.Play();

        float elapsed = 0f;
        while (elapsed < CurrentPlayTime)
        {
            elapsed += Time.deltaTime;
            UpdateProgress(Mathf.Min(elapsed, CurrentPlayTime));
            yield return null;
        }

        yield return StartCoroutine(FadeOutAudio());

        UpdateProgress(0f);
        playRoutine = null;
    }

    private IEnumerator PlayFullSnippetOnEnd()
    {
        isFullSnippetPaused = false;
        ApplyClipForCurrentState(forceForward: true);
        if (audioSource == null || audioSource.clip == null) yield break;

        float duration = Mathf.Min(30f, audioSource.clip.length);
        currentBarMaxDuration = duration;
        SetBarStageMarkersVisible(false);

        if (customUnlockedFillImg != null)
        {
            customUnlockedFillImg.fillAmount = 1f;
        }

        audioSource.Stop();
        audioSource.volume = EffectiveVolume;
        audioSource.Play();

        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (isFullSnippetPaused)
            {
                yield return null;
                continue;
            }

            elapsed += Time.deltaTime;
            float clamped = Mathf.Min(elapsed, duration);

            if (customPlaybackFillImg != null)
            {
                float ratio = duration > 0.001f ? Mathf.Clamp01(clamped / duration) : 0f;
                customPlaybackFillImg.fillAmount = ratio;
            }

            if (timeBarLabel != null)
            {
                timeBarLabel.text = $"<color=#F4F6FA><b>{clamped:0.0}</b></color> <color=#586074>/</color> {duration:0.0} s";
            }
            yield return null;
        }

        yield return StartCoroutine(FadeOutAudio());
        isFullSnippetPaused = false;
        UpdateProgress(0f);
        playRoutine = null;
    }

    private IEnumerator FadeOutAudio()
    {
        float fadeDuration = 0.45f;
        float t = 0f;

        while (t < fadeDuration)
        {
            if (isFullSnippetPaused)
            {
                yield return null;
                continue;
            }

            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / fadeDuration);
            audioSource.volume = Mathf.Lerp(EffectiveVolume, 0f, k);
            yield return null;
        }

        audioSource.Stop();
        audioSource.volume = EffectiveVolume;
    }

    private void ShowFeedback(string message, Color color, bool keepVisibleOnScreen)
    {
        if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
        feedbackRoutine = StartCoroutine(FeedbackAnimation(message, color, keepVisibleOnScreen));
    }

    private IEnumerator FeedbackAnimation(string message, Color color, bool keepVisibleOnScreen)
    {
        RectTransform animRt = feedbackBannerRt != null ? feedbackBannerRt : feedbackText.rectTransform;

        feedbackText.text = message;
        feedbackText.color = Color.Lerp(color, Color.white, 0.32f);
        feedbackText.alpha = 1f;
        feedbackText.ForceMeshUpdate();

        if (feedbackBannerRt != null)
        {
            float bannerW = Mathf.Clamp(feedbackText.preferredWidth + 56f, 240f, 720f);
            float bannerH = Mathf.Max(feedbackText.preferredHeight + 22f, 44f);
            feedbackBannerRt.sizeDelta = new Vector2(bannerW, bannerH);
        }

        if (feedbackBannerFillImg != null)
        {
            feedbackBannerFillImg.color = new Color(
                0.06f + color.r * 0.14f,
                0.07f + color.g * 0.14f,
                0.10f + color.b * 0.14f,
                0.95f
            );
        }

        if (feedbackBannerBorderImg != null)
        {
            feedbackBannerBorderImg.color = new Color(color.r, color.g, color.b, 0.55f);
        }

        if (feedbackCanvasGroup != null)
        {
            feedbackCanvasGroup.alpha = 1f;
        }

        animRt.anchoredPosition = feedbackStartPos;
        animRt.localScale = Vector3.one;
        StartCoroutine(Flash(color));

        if (keepVisibleOnScreen)
        {
            float t = 0f, duration = 0.4f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                animRt.localScale = Vector3.one * Mathf.LerpUnclamped(0.72f, 1f, EaseOutBack(k));
                yield return null;
            }
            animRt.localScale = Vector3.one;
        }
        else
        {
            float t = 0f, duration = 0.36f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = t / duration;
                float offset = Mathf.Sin(k * 36f) * (1f - k) * 12f;
                animRt.anchoredPosition = feedbackStartPos + new Vector2(offset, 0f);
                yield return null;
            }
            animRt.anchoredPosition = feedbackStartPos;

            if (!lost)
            {
                yield return new WaitForSeconds(1.6f);
                float fade = 0.45f;
                t = 0f;
                while (t < fade)
                {
                    t += Time.deltaTime;
                    float a = 1f - Mathf.Clamp01(t / fade);
                    if (feedbackCanvasGroup != null)
                        feedbackCanvasGroup.alpha = a;
                    else
                        feedbackText.alpha = a;
                    yield return null;
                }

                if (feedbackCanvasGroup != null)
                    feedbackCanvasGroup.alpha = 0f;
                else
                    feedbackText.alpha = 0f;
            }
        }
        feedbackRoutine = null;
    }

    private void ShakeBackground()
    {
        if (backgroundImage == null) return;
        if (bgShakeRoutine != null) StopCoroutine(bgShakeRoutine);
        bgShakeRoutine = StartCoroutine(BackgroundShakeAnimation());
    }

    private IEnumerator BackgroundShakeAnimation()
    {
        float t = 0f, duration = 0.35f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = t / duration;
            float fade = 1f - k;
            float x = Mathf.Sin(k * 42f) * backgroundShakeStrength * fade;
            float y = Mathf.Cos(k * 35f) * backgroundShakeStrength * 0.5f * fade;
            backgroundImage.anchoredPosition = backgroundStartPos + new Vector2(x, y);
            yield return null;
        }
        backgroundImage.anchoredPosition = backgroundStartPos;
        bgShakeRoutine = null;
    }

    private IEnumerator Flash(Color color)
    {
        if (flashOverlay == null) yield break;
        float t = 0f, duration = 0.35f, startAlpha = 0.16f;
        while (t < duration)
        {
            t += Time.deltaTime;
            Color c = color;
            c.a = Mathf.Lerp(startAlpha, 0f, t / duration);
            flashOverlay.color = c;
            yield return null;
        }
        Color end = color; end.a = 0f;
        flashOverlay.color = end;
    }

    private float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    private void SetupBars()
    {
        currentBarMaxDuration = MaxPlayTime;
        SetBarStageMarkersVisible(true);

        for (int i = 0; i < barSegmentUnlockedImgs.Count; i++)
        {
            if (barSegmentUnlockedImgs[i] == null) continue;
            Color c = barSegmentUnlockedImgs[i].color;
            c.a = (i <= timeIndex) ? 0.26f : 0f;
            barSegmentUnlockedImgs[i].color = c;
        }

        for (int i = 0; i < barSegmentBorderImgs.Count; i++)
        {
            if (barSegmentBorderImgs[i] == null) continue;
            barSegmentBorderImgs[i].color = (i == timeIndex)
                ? new Color(1f, 1f, 1f, 0.22f)
                : new Color(1f, 1f, 1f, 0.08f);
        }

        if (customUnlockedFillImg != null)
        {
            float unlockedRatio = MaxPlayTime > 0.001f ? Mathf.Clamp01(CurrentPlayTime / MaxPlayTime) : 0f;
            customUnlockedFillImg.fillAmount = unlockedRatio;
        }

        UpdateProgress(0f);
    }

    private void UpdateProgress(float elapsed)
    {
        if (barSegmentsModeActive && barSegmentPlaybackFillImgs.Count == playTimes.Length)
        {
            for (int i = 0; i < playTimes.Length; i++)
            {
                RawImage segFillImg = barSegmentPlaybackFillImgs[i];
                if (segFillImg == null) continue;

                float segStart = (i == 0) ? 0f : playTimes[i - 1];
                float segEnd = playTimes[i];
                float segSpan = Mathf.Max(0.0001f, segEnd - segStart);
                float fill = Mathf.Clamp01((elapsed - segStart) / segSpan);

                RectTransform fRt = segFillImg.rectTransform;
                fRt.anchorMax = new Vector2(fill, 1f);

                if (i < barSegmentStartNorms.Count && i < barSegmentWidthNorms.Count)
                {
                    segFillImg.uvRect = new Rect(
                        barSegmentStartNorms[i],
                        0f,
                        barSegmentWidthNorms[i] * fill,
                        1f
                    );
                }
            }
        }
        else if (customPlaybackFillImg != null)
        {
            float ratio = currentBarMaxDuration > 0.001f ? Mathf.Clamp01(elapsed / currentBarMaxDuration) : 0f;
            customPlaybackFillImg.fillAmount = ratio;
        }

        if (timeBarLabel != null)
        {
            timeBarLabel.text = $"<color=#F4F6FA><b>{elapsed:0.0}</b></color> <color=#586074>/</color> {CurrentPlayTime:0.0} s";
        }
    }
}
