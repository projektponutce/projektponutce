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

[System.Serializable]
public class DeezerUserPlaylistsResponse
{
    public List<DeezerPlaylistInfo> data;
}

[System.Serializable]
public class DeezerPlaylistInfo
{
    public long id;
    public string title;
    public int nb_tracks;
    public bool is_loved_track;
    public string picture;
    public string picture_small;
    public string picture_medium;
    public DeezerPlaylistCreator creator;
}

[System.Serializable]
public class DeezerPlaylistCreator
{
    public string name;
}

[System.Serializable]
public class DeezerPlaylistFullResponse
{
    public string title;
    public DeezerTracksWrapper tracks;
}

[System.Serializable]
public class DeezerTracksWrapper
{
    public List<DeezerTrack> data;
}

[System.Serializable]
public class DeezerTrack
{
    public long id;
    public string title;
    public string preview;
    public DeezerArtist artist;
    public DeezerAlbum album;
}

[System.Serializable]
public class DeezerArtist
{
    public string name;
}

[System.Serializable]
public class DeezerAlbum
{
    public string cover_medium;
}

public class MusicPlayer : MonoBehaviour
{
    public AudioSource audioSource;
    public TMP_InputField guessInputField;
    public TMP_Text feedbackText;

    [Header("Deezer User & Playlist Settings")]
    public string userId = "TUTAJ_WPISZ_SWOJ_USER_ID";
    public string targetPlaylistName = "UsRap";
    public List<string> availablePlaylists = new List<string> { "UsRap", "Pop", "Rock", "PolskiRap" };
    public bool autoLoadAllUserPlaylistsFromDeezer = true;
    public TMP_Text loadingText;

    [Header("Głośność Audio")]
    [Range(0f, 1f)]
    public float masterVolume = 0.85f;
    public Vector2 volumeWidgetOffset = Vector2.zero;
    [Range(0.5f, 2.5f)]
    public float volumeWidgetScale = 1.0f;

    [Header("Przycisk Wyjścia")]
    public Vector2 quitButtonOffset = Vector2.zero;
    [Range(0.5f, 2.5f)]
    public float quitButtonScale = 1.0f;

    private RectTransform quitButtonRootRt;

    [Header("Tryb Od Tyłu (Więcej Punktów)")]
    public bool reverseModeEnabled = false;
    [Range(1.1f, 3.0f)]
    public float reversePointsMultiplier = 1.5f;

    [Header("Tryb 8-Bit (Retro Chiptune)")]
    public bool eightBitModeEnabled = false;
    [Range(1.1f, 3.0f)]
    public float eightBitPointsMultiplier = 1.3f;
    [Range(4, 20)]
    public int eightBitDownsample = 8;
    [Range(2, 6)]
    public int eightBitDepth = 4;

    [Header("Dekoracje Świąteczne")]
    public bool enableChristmasDecorations = true;

    [Header("Menu Wyboru Playlisty")]
    [Range(0.5f, 2.5f)]
    public float playlistMenuScale = 1.0f;
    public Vector2 playlistMenuOffset = Vector2.zero;

    [Header("Nagłówek Aplikacji")]
    public string appTitle = "PONUTCE";

    [Header("Układ Ekranu")]
    public float centralControlsOffsetY = 108f;

    [Header("Okładka Albumu")]
    public RawImage albumCover;

    [Header("Okienko Tytułu Piosenki")]
    public TMP_Text songTitleDisplay;

    [Header("Punktacja i Combo")]
    public TMP_Text scoreText;
    public TMP_Text streakText;
    public TMP_Text highScoreText;

    [Header("Opcjonalne - paski i napis")]
    public Slider playbackBar;
    public Slider unlockedBar;
    public TMP_Text timeBarLabel;

    [Header("Opcjonalne - efekty odpowiedzi")]
    public Image flashOverlay;
    public Color correctColor = new Color(0.18f, 0.88f, 0.54f);
    public Color partialColor = new Color(0.98f, 0.78f, 0.26f);
    public Color wrongColor = new Color(0.96f, 0.34f, 0.38f);

    [Header("Opcjonalne - trzęsące się tło")]
    public RectTransform backgroundImage;
    public float backgroundShakeStrength = 14f;

    [Header("Czcionka i Wygląd UI")]
    public TMP_FontAsset customFontAsset;
    public int maxVisibleSuggestions = 4;
    public int maxSearchResults = 25;
    public float itemHeight = 38f;
    public float scrollSensitivity = 7f;
    public bool styleSceneControls = true;

    [Header("Pole Wpisywania i Przycisk Akcji")]
    public float actionButtonWidth = 148f;
    public float inputButtonGap = 12f;

    [Header("Nowoczesny Styl Minimalistyczny")]
    public bool enableDynamicAlbumColors = true;
    public bool enableLiveVisualizer = true;
    public Color accentPrimaryColor = new Color(0.49f, 0.36f, 1.00f, 1f);

    [Header("Szafa Grająca (Historia Piosenek)")]
    public int maxHistoryItems = 3;
    public Vector2 jukeboxOffset = Vector2.zero;
    public float jukeboxScale = 1.0f;

    [Header("Kolory Pasków Czasu")]
    public Color sliderTrackBgColor = new Color(0.10f, 0.12f, 0.18f, 0.95f);
    public Color unlockedBarColor = new Color(0.49f, 0.36f, 1.00f, 0.35f);
    public Color playbackBarColor = new Color(0.49f, 0.36f, 1.00f, 1.00f);
    public Color sliderOutlineColor = new Color(1.00f, 1.00f, 1.00f, 0.14f);

    // Paleta Midnight Glass
    private readonly Color colBackdropObsidian = new Color(0.026f, 0.030f, 0.048f, 1.00f);
    private readonly Color colSurfaceDark = new Color(0.08f, 0.09f, 0.13f, 0.92f);
    private readonly Color colSurfaceElevated = new Color(0.11f, 0.13f, 0.18f, 0.96f);
    private readonly Color colBorderSubtle = new Color(1.00f, 1.00f, 1.00f, 0.10f);
    private readonly Color colTextPrimary = new Color(0.95f, 0.96f, 0.98f, 1.00f);
    private readonly Color colTextSecondary = new Color(0.56f, 0.60f, 0.69f, 1.00f);

    // Kontrolka głośności (suwak + przycisk wyciszenia)
    private const string VOLUME_PREFS_KEY = "Ponutce_MasterVolume";
    private const string MUTED_PREFS_KEY = "Ponutce_IsMuted";
    private bool isAudioMuted = false;
    private float volumeBeforeMute = 0.85f;
    private RectTransform volumeWidgetRootRt;
    private Slider volumeSliderUI;
    private Image volumeSliderFillImg;
    private Image volumeHandleImg;
    private TextMeshProUGUI volumePercentTmp;
    private Image speakerWaveOuterImg;
    private Image speakerWaveInnerImg;
    private RectTransform speakerMuteCrossRt;
    private bool ignoreVolumeSliderCallback = false;

    // Klipy audio (normalny oraz odwrócony) i przycisk trybu od tyłu
    private AudioClip forwardClip;
    private AudioClip reversedClip;
    private Button reverseToggleBtn;
    private TMP_Text reverseToggleTmp;

    // Tryb 8-Bit (przycisk + DSP bitcrusher / downsampler)
    private Button eightBitToggleBtn;
    private TMP_Text eightBitToggleTmp;
    private readonly Color colEightBitAccent = new Color(0.14f, 0.78f, 0.68f, 1f);
    private float[] eightBitHeldSamples = new float[8];
    private int eightBitHoldCounter = 0;
    private bool isAudioSourceOnSameObject = false;

    // Statystyki gracza i panel modalny
    [System.Serializable]
    private class PlaylistStatEntry
    {
        public string name;
        public int count;
    }

    [System.Serializable]
    private class PlayerStatsData
    {
        public int totalGamesPlayed;
        public int totalGamesWon;
        public int bestStreak;
        public long totalScoreAccumulated;
        public float fastestGuessSeconds = -1f;
        public string fastestSongDisplay = "";
        public int reverseWins;
        public int eightBitWins;
        public int[] winsByAttempt = new int[5];
        public List<PlaylistStatEntry> playlistCounts = new List<PlaylistStatEntry>();
    }

    private PlayerStatsData playerStats = new PlayerStatsData();
    private const string STATS_PREFS_KEY = "Ponutce_PlayerStats_v1";
    private GameObject statsModalBackdropObj;
    private RectTransform statsModalCardRt;
    private bool isStatsModalOpen = false;
    private bool confirmStatsResetPending = false;
    private TextMeshProUGUI statsResetBtnTmp;
    private Image statsResetBtnBg;
    private readonly List<TextMeshProUGUI> statsMetricValueTmps = new List<TextMeshProUGUI>();
    private readonly List<TextMeshProUGUI> statsMetricSubTmps = new List<TextMeshProUGUI>();
    private readonly List<Image> statsAttemptBarFills = new List<Image>();
    private readonly List<TextMeshProUGUI> statsAttemptCountTmps = new List<TextMeshProUGUI>();
    private readonly List<Image> statsBadgeBorders = new List<Image>();
    private readonly List<Image> statsBadgeFills = new List<Image>();
    private readonly List<TextMeshProUGUI> statsBadgeTmps = new List<TextMeshProUGUI>();

    // Dekoracje świąteczne (lampki, śnieg, spadająca gwiazda)
    private class SnowflakeParticle
    {
        public RectTransform rt;
        public Image img;
        public float x;
        public float y;
        public float fallSpeed;
        public float swayAmp;
        public float swayFreq;
        public float phase;
        public float baseAlpha;
    }

    private class FairyLightBulb
    {
        public Image coreImg;
        public Image haloImg;
        public Color baseColor;
        public float phase;
        public float speed;
    }

    private Sprite shootingStarSprite;
    private Sprite fairyWireSprite;
    private RectTransform christmasDecorRootRt;
    private CanvasGroup christmasDecorCanvasGroup;
    private float christmasDecorTargetAlpha = 0f;
    private readonly List<SnowflakeParticle> snowflakes = new List<SnowflakeParticle>();
    private readonly List<FairyLightBulb> fairyBulbs = new List<FairyLightBulb>();

    private RectTransform shootingStarRt;
    private Image shootingStarImg;
    private float shootingStarTimer = 3.5f;
    private float shootingStarElapsed = 0f;
    private float shootingStarDuration = 1.0f;
    private bool isShootingStarActive = false;
    private Vector2 shootingStarStartPos;
    private Vector2 shootingStarVelocity;

    // Animacja ładowania utworu (Midnight Glass)
    private Sprite loadingArcSprite;
    private RectTransform playLoadingArcRt;
    private Image playLoadingArcImg;
    private RectTransform loadingBannerRt;
    private CanvasGroup loadingBannerCanvasGroup;
    private RectTransform loadingMiniSpinnerRt;
    private Image loadingMiniSpinnerImg;
    private RectTransform loadingShimmerRt;
    private Image loadingShimmerImg;
    private TextMeshProUGUI loadingBannerTmp;
    private string currentLoadingBaseMessage = "Ładowanie utworu";

    // Proceduralne sprite'y generowane wyłącznie w skrypcie
    private Sprite roundedCardFillSprite;
    private Sprite roundedCardBorderSprite;
    private Sprite roundedSmallFillSprite;
    private Sprite pillFillSprite;
    private Sprite pillBorderSprite;
    private Sprite circleFillSprite;
    private Sprite circleBorderSprite;
    private Sprite radialGlowSprite;
    private Sprite playTriangleSprite;
    private Sprite pauseBarsSprite;
    private Sprite chevronDownSprite;
    private Sprite backdropGradientSprite;
    private Sprite vibrantBarGradientSprite;

    // Elementy oprawy dynamicznej
    private Image ambientBackdropGlowImg;
    private Image coverAmbientGlowImg;
    private Image coverFrameBorderImg;
    private Image customPlaybackFillImg;
    private Image customUnlockedFillImg;
    private Color targetAmbientColor;
    private Color currentAmbientColor;

    // Górny nagłówek ("PONUTCE" + poziome statystyki)
    private RectTransform topHeaderContainerRt;
    private RectTransform statsRowContainerRt;
    private TextMeshProUGUI appTitleTmp;

    // Menu wyboru playlisty (lewy górny róg)
    private RectTransform playlistMenuRootRt;
    private Image playlistButtonBadgeImg;
    private RawImage playlistButtonCoverRawImg;
    private TextMeshProUGUI playlistButtonBadgeTmp;
    private TextMeshProUGUI playlistButtonLabelTmp;
    private RectTransform playlistButtonChevronRt;
    private GameObject playlistDropdownPanel;
    private RectTransform playlistDropdownPanelRt;
    private RectTransform playlistDropdownContentRt;
    private ScrollRect playlistDropdownScrollRect;
    private bool isPlaylistDropdownOpen = false;
    private Coroutine syncPlaylistsCoroutine;
    private readonly Dictionary<string, DeezerPlaylistInfo> cachedUserPlaylists = new Dictionary<string, DeezerPlaylistInfo>(System.StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<long, Texture2D> playlistCoverById = new Dictionary<long, Texture2D>();
    private readonly Dictionary<string, Texture2D> playlistCoverByName = new Dictionary<string, Texture2D>(System.StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<long> downloadingPlaylistCoverIds = new HashSet<long>();

    // Tabela 5 prób pod polem wpisywania
    private class GuessAttemptRowUI
    {
        public GameObject rowObj;
        public Image bgImg;
        public Image borderImg;
        public TextMeshProUGUI indexTmp;
        public TextMeshProUGUI guessTmp;
        public TextMeshProUGUI stageTmp;
    }

    private RectTransform guessTableRootRt;
    private readonly List<GuessAttemptRowUI> guessAttemptRows = new List<GuessAttemptRowUI>();

    // Proceduralny przycisk Play i wizualizer
    private RectTransform proceduralPlayBtnRt;
    private RectTransform playButtonHaloRt;
    private Image proceduralPlayIconImg;
    private Image proceduralPlayBorderImg;
    private readonly List<RectTransform> visualizerBars = new List<RectTransform>();
    private readonly List<Image> visualizerBarImages = new List<Image>();
    private readonly float[] spectrumSamples = new float[64];

    // Znaczniki czasu na pasku postępu
    private readonly List<GameObject> barStageMarkers = new List<GameObject>();
    private readonly List<TextMeshProUGUI> barStageLabels = new List<TextMeshProUGUI>();

    // Bloczek tła pod komunikatami feedbackText
    private RectTransform feedbackBannerRt;
    private Image feedbackBannerFillImg;
    private Image feedbackBannerBorderImg;
    private CanvasGroup feedbackCanvasGroup;

    private readonly float[] playTimes = { 0.1f, 1f, 3f, 5f, 10f };
    private int timeIndex = 0;
    private Coroutine playRoutine;
    private Coroutine feedbackRoutine;
    private Coroutine titleAnimRoutine;
    private Coroutine bgShakeRoutine;
    private Coroutine loadTrackRoutine;
    private Coroutine coverRoutine;
    private Vector2 feedbackStartPos;
    private Vector2 backgroundStartPos;
    private bool won = false;
    private bool lost = false;
    private bool isLoaded = false;
    private bool artistGuessedInThisRound = false;
    private bool playedForwardInThisRound = false;
    private bool playedCleanAudioInThisRound = false;

    private int currentScore = 0;
    private int currentStreak = 0;
    private int highScore = 0;

    private List<DeezerTrack> cachedValidTracks = new List<DeezerTrack>();

    [Header("System Anty-Powtórkowy")]
    [Tooltip("Ile ostatnich utworów z danej playlisty ma być blokowanych przed ponownym wylosowaniem (działa też po restarcie gry).")]
    [Range(0, 100)]
    public int noRepeatHistorySize = 25;

    private readonly List<long> shuffledTrackBag = new List<long>();
    private readonly List<long> recentlyPlayedTrackIds = new List<long>();
    private const string RECENT_TRACKS_PREFS_PREFIX = "Ponutce_RecentTracks_";

    [System.Serializable]
    private class RecentTracksWrapper
    {
        public List<long> ids = new List<long>();
    }

    private RectTransform customBarContainer;
    private float currentBarMaxDuration = 10f;

    private Button guessActionBtn;
    private Button nextRoundSceneBtn;
    private TMP_Text guessActionBtnTmp;
    private Text guessActionBtnLegacyText;
    private Image guessActionBtnImg;

    private Dictionary<TMP_Text, RectTransform> statBadges = new Dictionary<TMP_Text, RectTransform>();

    private Texture2D currentFullCoverTex;
    private Texture2D currentPixelatedCoverTex;
    private GameObject coverFrameObj;
    private Vector3 initialCoverFrameScale = Vector3.one;
    private TMP_Text coverMysteryQuestionText;
    private TMP_FontAsset runtimeCrispFont;

    private long currentTrackId = 0;

    private class PlayedSongRecord
    {
        public long trackId;
        public string artist;
        public string title;
        public bool wasWon;
        public float guessedInSeconds;
        public int pointsEarned;
        public Texture2D coverTexture;
    }

    private class HistorySlotUI
    {
        public GameObject rootObj;
        public RawImage coverImg;
        public TMP_Text infoText;
        public Image borderImg;
        public Image statusPillImg;
        public Button openUrlBtn;
    }

    private List<PlayedSongRecord> songHistory = new List<PlayedSongRecord>();
    private List<HistorySlotUI> historySlots = new List<HistorySlotUI>();
    private GameObject jukeboxPanelObj;

    private class SongSuggestion
    {
        public string artist;
        public string title;
        public string displayText;
        public string normalizedSearch;
        public string normalizedArtist;
    }

    private List<SongSuggestion> allSuggestions = new List<SongSuggestion>();
    private List<SongSuggestion> currentMatches = new List<SongSuggestion>();
    private GameObject dropdownPanel;
    private ScrollRect dropdownScrollRect;
    private RectTransform contentRect;
    private List<Button> suggestionButtons = new List<Button>();
    private List<TMP_Text> suggestionLabels = new List<TMP_Text>();
    private bool ignoreInputCallback = false;

    [HideInInspector]
    public string correctAnswer = "";
    private string rawArtistName = "";
    private string rawSongTitle = "";

    public float CurrentPlayTime => playTimes[timeIndex];
    public float MaxPlayTime => playTimes[playTimes.Length - 1];

    void Start()
    {
        Debug.Log("<color=cyan>[START] Skrypt MusicPlayer został uruchomiony.</color>");

        if (audioSource == null) Debug.LogError("[BŁĄD] Brak przypisanego AudioSource w inspektorze!");
        if (guessInputField == null) Debug.LogError("[BŁĄD] Brak przypisanego TMP_InputField w inspektorze!");
        if (feedbackText == null) Debug.LogError("[BŁĄD] Brak przypisanego FeedbackText w inspektorze!");

        InitializePlaylistSelection();
        LoadVolumeSettings();
        LoadPlayerStats();
        EnsureAudioFilterListener();

        currentAmbientColor = accentPrimaryColor;
        targetAmbientColor = accentPrimaryColor;

        GenerateProceduralUISprites();
        SetupCrispModernFont();

        if (flashOverlay != null)
        {
            flashOverlay.raycastTarget = false;
            Color c = flashOverlay.color;
            c.a = 0f;
            flashOverlay.color = c;
        }

        if (songTitleDisplay != null)
        {
            songTitleDisplay.raycastTarget = false;
            songTitleDisplay.text = "";
            songTitleDisplay.alpha = 0f;
        }

        if (loadingText != null)
        {
            loadingText.raycastTarget = false;
        }

        if (albumCover != null)
        {
            albumCover.raycastTarget = false;
        }

        if (backgroundImage != null)
        {
            backgroundStartPos = backgroundImage.anchoredPosition;
            Image bgImg = backgroundImage.GetComponent<Image>();
            if (bgImg != null) bgImg.raycastTarget = false;
        }

        if (styleSceneControls)
        {
            ApplyMinimalistThemeToUI();
        }

        SetupBars();
        UpdateProgress(0f);

        if (guessInputField != null)
        {
            guessInputField.interactable = true;
            CreateScrollableAutoCompleteUI();
            guessInputField.onValueChanged.AddListener(OnGuessInputChanged);
            guessInputField.onSubmit.AddListener(OnGuessSubmitted);
        }

        highScore = PlayerPrefs.GetInt("HighScore", 0);
        UpdateScoreUI();

        CreateJukeboxHistoryUI();
        ApplyCrispFontToAllSceneTexts();
        UpdateGuessButtonLabel();
        UpdateReverseButtonUI();
        UpdateEightBitButtonUI();
        ApplyEffectiveVolumeToAudioSource();

        StartCoroutine(FetchSpecificPlaylistAndPickSong(userId, targetPlaylistName));
    }

    void Update()
    {
        if (coverMysteryQuestionText != null && coverMysteryQuestionText.gameObject.activeSelf && !won && !lost)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 2.8f) * 0.06f;
            coverMysteryQuestionText.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
        }

        ApplyPlaylistMenuTransform();
        ApplyVolumeWidgetTransform();
        UpdateDynamicAmbientColors();
        UpdateLiveVisualizerAndPlayButton();
        UpdateLoadingAnimation();
        UpdateChristmasDecorations();
        ApplyVolumeWidgetTransform();
        ApplyQuitButtonTransform();
    }

    private void OnValidate()
    {
        ApplyPlaylistMenuTransform();
        ApplyVolumeWidgetTransform();
        UpdateReverseButtonUI();
        UpdateEightBitButtonUI();
        ApplyEffectiveVolumeToAudioSource();
        RefreshVolumeWidgetUI();
        ApplyVolumeWidgetTransform();
        ApplyQuitButtonTransform();
    }

    private void ApplyPlaylistMenuTransform()
    {
        if (playlistMenuRootRt == null) return;

        float safeScale = Mathf.Clamp(playlistMenuScale, 0.3f, 4.0f);
        playlistMenuRootRt.localScale = new Vector3(safeScale, safeScale, 1f);
        playlistMenuRootRt.anchoredPosition = new Vector2(44f, -68f) + playlistMenuOffset;
    }

    // =========================================================================
    // KONTROLA GŁOŚNOŚCI (SUWAK + MUTE W STYLU MIDNIGHT GLASS)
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

    private void BuildVolumeSliderWidget(Canvas rootCanvas)
    {
        if (rootCanvas == null || volumeWidgetRootRt != null) return;

        GameObject rootObj = new GameObject("VolumeControlPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        rootObj.transform.SetParent(rootCanvas.transform, false);

        volumeWidgetRootRt = rootObj.GetComponent<RectTransform>();
        volumeWidgetRootRt.anchorMin = new Vector2(0f, 0f);
        volumeWidgetRootRt.anchorMax = new Vector2(0f, 0f);
        volumeWidgetRootRt.pivot = new Vector2(0f, 0f);
        volumeWidgetRootRt.sizeDelta = new Vector2(246f, 48f);
        ApplyVolumeWidgetTransform();

        ApplyGlassSurface(rootObj, colSurfaceDark, new Color(1f, 1f, 1f, 0.14f), true);

        // Przycisk wyciszenia z proceduralną ikoną głośnika
        GameObject muteBtnObj = new GameObject("MuteToggleButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        muteBtnObj.transform.SetParent(volumeWidgetRootRt, false);
        RectTransform mRt = muteBtnObj.GetComponent<RectTransform>();
        mRt.anchorMin = new Vector2(0f, 0.5f);
        mRt.anchorMax = new Vector2(0f, 0.5f);
        mRt.pivot = new Vector2(0f, 0.5f);
        mRt.anchoredPosition = new Vector2(10f, 0f);
        mRt.sizeDelta = new Vector2(32f, 32f);

        Image muteBtnBg = muteBtnObj.GetComponent<Image>();
        muteBtnBg.sprite = circleFillSprite;
        muteBtnBg.color = new Color(1f, 1f, 1f, 0.06f);

        Button muteBtn = muteBtnObj.GetComponent<Button>();
        ColorBlock mCb = muteBtn.colors;
        mCb.normalColor = Color.white;
        mCb.highlightedColor = new Color(1.3f, 1.35f, 1.5f, 1f);
        mCb.pressedColor = new Color(0.85f, 0.88f, 0.95f, 1f);
        mCb.fadeDuration = 0.06f;
        muteBtn.colors = mCb;
        muteBtn.onClick.AddListener(ToggleMuteAudio);

        // Korpus głośnika (prostokąt + stożek)
        GameObject spkBodyObj = new GameObject("SpeakerBody", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        spkBodyObj.transform.SetParent(muteBtnObj.transform, false);
        RectTransform sbRt = spkBodyObj.GetComponent<RectTransform>();
        sbRt.anchorMin = new Vector2(0.5f, 0.5f);
        sbRt.anchorMax = new Vector2(0.5f, 0.5f);
        sbRt.anchoredPosition = new Vector2(-5f, 0f);
        sbRt.sizeDelta = new Vector2(5f, 7f);
        Image sbImg = spkBodyObj.GetComponent<Image>();
        sbImg.color = colTextPrimary;
        sbImg.raycastTarget = false;

        GameObject spkConeObj = new GameObject("SpeakerCone", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        spkConeObj.transform.SetParent(muteBtnObj.transform, false);
        RectTransform scRt = spkConeObj.GetComponent<RectTransform>();
        scRt.anchorMin = new Vector2(0.5f, 0.5f);
        scRt.anchorMax = new Vector2(0.5f, 0.5f);
        scRt.anchoredPosition = new Vector2(-2f, 0f);
        scRt.sizeDelta = new Vector2(11f, 13f);
        scRt.localRotation = Quaternion.Euler(0f, 0f, 180f);
        Image scImg = spkConeObj.GetComponent<Image>();
        scImg.sprite = playTriangleSprite;
        scImg.color = colTextPrimary;
        scImg.raycastTarget = false;

        // Fale dźwięku (2 paski obok głośnika)
        GameObject wave1Obj = new GameObject("WaveInner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        wave1Obj.transform.SetParent(muteBtnObj.transform, false);
        RectTransform w1Rt = wave1Obj.GetComponent<RectTransform>();
        w1Rt.anchorMin = new Vector2(0.5f, 0.5f);
        w1Rt.anchorMax = new Vector2(0.5f, 0.5f);
        w1Rt.anchoredPosition = new Vector2(4.5f, 0f);
        w1Rt.sizeDelta = new Vector2(2.2f, 7f);
        speakerWaveInnerImg = wave1Obj.GetComponent<Image>();
        speakerWaveInnerImg.sprite = pillFillSprite;
        speakerWaveInnerImg.color = accentPrimaryColor;
        speakerWaveInnerImg.raycastTarget = false;

        GameObject wave2Obj = new GameObject("WaveOuter", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        wave2Obj.transform.SetParent(muteBtnObj.transform, false);
        RectTransform w2Rt = wave2Obj.GetComponent<RectTransform>();
        w2Rt.anchorMin = new Vector2(0.5f, 0.5f);
        w2Rt.anchorMax = new Vector2(0.5f, 0.5f);
        w2Rt.anchoredPosition = new Vector2(8f, 0f);
        w2Rt.sizeDelta = new Vector2(2.2f, 12f);
        speakerWaveOuterImg = wave2Obj.GetComponent<Image>();
        speakerWaveOuterImg.sprite = pillFillSprite;
        speakerWaveOuterImg.color = accentPrimaryColor;
        speakerWaveOuterImg.raycastTarget = false;

        // Przekreślenie przy wyciszeniu
        GameObject crossObj = new GameObject("MuteSlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        crossObj.transform.SetParent(muteBtnObj.transform, false);
        speakerMuteCrossRt = crossObj.GetComponent<RectTransform>();
        speakerMuteCrossRt.anchorMin = new Vector2(0.5f, 0.5f);
        speakerMuteCrossRt.anchorMax = new Vector2(0.5f, 0.5f);
        speakerMuteCrossRt.anchoredPosition = new Vector2(5.5f, 0f);
        speakerMuteCrossRt.sizeDelta = new Vector2(10f, 2.2f);
        speakerMuteCrossRt.localRotation = Quaternion.Euler(0f, 0f, -45f);
        Image crossImg = crossObj.GetComponent<Image>();
        crossImg.sprite = pillFillSprite;
        crossImg.color = wrongColor;
        crossImg.raycastTarget = false;

        // Suwak głośności
        GameObject sliderObj = new GameObject("VolumeSlider", typeof(RectTransform), typeof(Slider));
        sliderObj.transform.SetParent(volumeWidgetRootRt, false);
        RectTransform sRt = sliderObj.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0f, 0.5f);
        sRt.anchorMax = new Vector2(1f, 0.5f);
        sRt.offsetMin = new Vector2(48f, -12f);
        sRt.offsetMax = new Vector2(-52f, 12f);

        // Tło toru suwaka
        GameObject trackObj = new GameObject("TrackBackground", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        trackObj.transform.SetParent(sliderObj.transform, false);
        RectTransform trRt = trackObj.GetComponent<RectTransform>();
        trRt.anchorMin = new Vector2(0f, 0.5f);
        trRt.anchorMax = new Vector2(1f, 0.5f);
        trRt.offsetMin = new Vector2(0f, -3.5f);
        trRt.offsetMax = new Vector2(0f, 3.5f);
        Image trImg = trackObj.GetComponent<Image>();
        trImg.sprite = pillFillSprite;
        trImg.type = Image.Type.Sliced;
        trImg.color = new Color(1f, 1f, 1f, 0.12f);

        // Obszar wypełnienia
        GameObject fillAreaObj = new GameObject("FillArea", typeof(RectTransform));
        fillAreaObj.transform.SetParent(sliderObj.transform, false);
        RectTransform faRt = fillAreaObj.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.5f);
        faRt.anchorMax = new Vector2(1f, 0.5f);
        faRt.offsetMin = new Vector2(0f, -3.5f);
        faRt.offsetMax = new Vector2(0f, 3.5f);

        GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillObj.transform.SetParent(fillAreaObj.transform, false);
        RectTransform fRt = fillObj.GetComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = Vector2.zero;
        volumeSliderFillImg = fillObj.GetComponent<Image>();
        volumeSliderFillImg.sprite = vibrantBarGradientSprite;
        volumeSliderFillImg.type = Image.Type.Simple;
        volumeSliderFillImg.color = Color.white;

        // Obszar uchwytu (Handle)
        GameObject handleAreaObj = new GameObject("HandleSlideArea", typeof(RectTransform));
        handleAreaObj.transform.SetParent(sliderObj.transform, false);
        RectTransform haRt = handleAreaObj.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(6f, 0f);
        haRt.offsetMax = new Vector2(-6f, 0f);

        GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handleObj.transform.SetParent(handleAreaObj.transform, false);
        RectTransform hRt = handleObj.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(14f, 14f);
        volumeHandleImg = handleObj.GetComponent<Image>();
        volumeHandleImg.sprite = circleFillSprite;
        volumeHandleImg.color = Color.white;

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
        pRt.sizeDelta = new Vector2(38f, 0f);

        volumePercentTmp = pctObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) volumePercentTmp.font = runtimeCrispFont;
        volumePercentTmp.fontSize = 12.5f;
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

        GameObject btnObj = new GameObject("QuitApplicationPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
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
            true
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

        if (volumeSliderUI != null)
        {
            ignoreVolumeSliderCallback = true;
            volumeSliderUI.value = eff;
            ignoreVolumeSliderCallback = false;
        }

        if (volumeSliderFillImg != null)
        {
            volumeSliderFillImg.color = isAudioMuted ? new Color(0.45f, 0.48f, 0.56f, 0.45f) : Color.white;
        }

        if (volumeHandleImg != null)
        {
            volumeHandleImg.color = isAudioMuted ? colTextSecondary : Color.white;
        }

        if (volumePercentTmp != null)
        {
            int pct = Mathf.RoundToInt(eff * 100f);
            volumePercentTmp.text = isAudioMuted ? "MUTE" : $"{pct}%";
            volumePercentTmp.color = isAudioMuted ? wrongColor : colTextPrimary;
        }

        if (speakerWaveInnerImg != null)
        {
            speakerWaveInnerImg.gameObject.SetActive(!isAudioMuted && eff > 0.02f);
        }

        if (speakerWaveOuterImg != null)
        {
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
        rt.sizeDelta = new Vector2(164f, 44f);

        ApplyGlassSurface(btnObj, colSurfaceDark, colBorderSubtle, true);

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
        rt.sizeDelta = new Vector2(164f, 44f);

        ApplyGlassSurface(btnObj, colSurfaceDark, colBorderSubtle, true);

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
                : playerStats.fastestSongDisplay;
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

    private void ApplyAchievementCardVisual(int idx, bool unlocked, string title, string desc, string progress, Color accent)
    {
        if (idx < 0 || idx >= statsBadgeTmps.Count) return;

        if (unlocked)
        {
            statsBadgeFills[idx].color = new Color(accent.r * 0.16f + 0.06f, accent.g * 0.16f + 0.07f, accent.b * 0.16f + 0.10f, 0.96f);
            statsBadgeBorders[idx].color = new Color(accent.r, accent.g, accent.b, 0.62f);
            statsBadgeTmps[idx].text = $"<color=#{ColorUtility.ToHtmlStringRGB(accent)}><b>★ {title}</b></color>\n<size=86%><color=#DCE2F0>{desc}</color></size>\n<size=80%><color=#8EE8B8>{progress}</color></size>";
        }
        else
        {
            statsBadgeFills[idx].color = new Color(0.07f, 0.08f, 0.12f, 0.78f);
            statsBadgeBorders[idx].color = new Color(1f, 1f, 1f, 0.08f);
            statsBadgeTmps[idx].text = $"<color=#6A7288><b>{title}</b></color>\n<size=86%><color=#545B6E>{desc}</color></size>\n<size=80%><color=#7A8299>{progress}</color></size>";
        }
    }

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

    private void BuildPlaylistSelectorMenu(Canvas rootCanvas)
    {
        if (rootCanvas == null) return;

        GameObject rootObj = new GameObject("PlaylistSelectorRoot", typeof(RectTransform));
        rootObj.transform.SetParent(rootCanvas.transform, false);

        playlistMenuRootRt = rootObj.GetComponent<RectTransform>();
        playlistMenuRootRt.anchorMin = new Vector2(0f, 1f);
        playlistMenuRootRt.anchorMax = new Vector2(0f, 1f);
        playlistMenuRootRt.pivot = new Vector2(0f, 1f);
        playlistMenuRootRt.sizeDelta = new Vector2(348f, 74f);
        ApplyPlaylistMenuTransform();

        GameObject btnObj = new GameObject("PlaylistTriggerButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(playlistMenuRootRt, false);

        RectTransform btnRt = btnObj.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0f, 1f);
        btnRt.anchorMax = new Vector2(1f, 1f);
        btnRt.pivot = new Vector2(0.5f, 1f);
        btnRt.anchoredPosition = Vector2.zero;
        btnRt.sizeDelta = new Vector2(0f, 74f);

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
        badgeRt.anchoredPosition = new Vector2(14f, 0f);
        badgeRt.sizeDelta = new Vector2(48f, 48f);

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
        playlistButtonBadgeTmp.fontSize = 22f;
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
        lblRt.offsetMin = new Vector2(76f, 6f);
        lblRt.offsetMax = new Vector2(-42f, -6f);

        playlistButtonLabelTmp = labelObj.GetComponent<TextMeshProUGUI>();
        if (runtimeCrispFont != null) playlistButtonLabelTmp.font = runtimeCrispFont;
        playlistButtonLabelTmp.fontSize = 18.5f;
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
        playlistButtonChevronRt.anchoredPosition = new Vector2(-24f, 0f);
        playlistButtonChevronRt.sizeDelta = new Vector2(18f, 18f);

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
        playlistDropdownPanelRt.anchoredPosition = new Vector2(0f, -82f);
        playlistDropdownPanelRt.sizeDelta = new Vector2(0f, 320f);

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
        vpRt.offsetMin = new Vector2(8f, 8f);
        vpRt.offsetMax = new Vector2(-14f, -8f);
        viewportObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

        GameObject sbObj = new GameObject("Scrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
        sbObj.transform.SetParent(playlistDropdownPanel.transform, false);
        RectTransform sbRt = sbObj.GetComponent<RectTransform>();
        sbRt.anchorMin = new Vector2(1f, 0f);
        sbRt.anchorMax = new Vector2(1f, 1f);
        sbRt.pivot = new Vector2(1f, 1f);
        sbRt.offsetMin = new Vector2(-10f, 8f);
        sbRt.offsetMax = new Vector2(-5f, -8f);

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
        vlg.spacing = 6f;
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
            playlistButtonLabelTmp.text = $"<size=70%><color=#7D8599>PLAYLISTA</color></size>\n<b>{targetPlaylistName}</b>";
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

        float rowHeight = 62f;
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
                mcRt.anchoredPosition = new Vector2(11f, 0f);
                mcRt.sizeDelta = new Vector2(44f, 44f);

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
                mbRt.anchoredPosition = new Vector2(11f, 0f);
                mbRt.sizeDelta = new Vector2(44f, 44f);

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
            tRt.offsetMin = new Vector2(66f, 4f);
            tRt.offsetMax = new Vector2(-32f, -4f);

            string subtitle = "od Ponutce";
            if (cachedUserPlaylists.TryGetValue(plName.Trim(), out DeezerPlaylistInfo plInfo))
            {
                string author = (plInfo.creator != null && !string.IsNullOrWhiteSpace(plInfo.creator.name)) ? plInfo.creator.name : "Ponutce";
                subtitle = plInfo.nb_tracks > 0 ? $"od {author} · {plInfo.nb_tracks} utw." : $"od {author}";
            }

            TextMeshProUGUI optTmp = txtObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) optTmp.font = runtimeCrispFont;
            optTmp.text = $"<b>{plName}</b>\n<size=76%><color=#8E96AA>{subtitle}</color></size>";
            optTmp.fontSize = 16.5f;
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
                cRt.anchoredPosition = new Vector2(-14f, 0f);
                cRt.sizeDelta = new Vector2(10f, 10f);

                Image dotImg = checkObj.GetComponent<Image>();
                dotImg.sprite = circleFillSprite;
                dotImg.color = correctColor;
                dotImg.raycastTarget = false;
            }
        }

        if (playlistDropdownPanelRt != null)
        {
            int visibleRows = Mathf.Clamp(renderedCount, 1, 6);
            float panelH = visibleRows * rowHeight + Mathf.Max(0, visibleRows - 1) * 6f + 16f;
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
        ClearLoadedClips();

        won = false;
        lost = false;
        isLoaded = false;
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
    // PROCEDURALNA GRAFIKA WEKTOROWA (SDF) I GRADIENTY
    // =========================================================================

    private void GenerateProceduralUISprites()
    {
        roundedCardFillSprite = CreateRoundedRectSprite(64, 14f, 0f, false);
        roundedCardBorderSprite = CreateRoundedRectSprite(64, 14f, 1.5f, true);
        roundedSmallFillSprite = CreateRoundedRectSprite(48, 9f, 0f, false);
        pillFillSprite = CreateRoundedRectSprite(48, 24f, 0f, false);
        pillBorderSprite = CreateRoundedRectSprite(48, 24f, 1.4f, true);
        circleFillSprite = CreateCircleSprite(128, 0f, false);
        circleBorderSprite = CreateCircleSprite(128, 1.8f, true);
        radialGlowSprite = CreateRadialGlowSprite(128);
        playTriangleSprite = CreatePlayTriangleSprite(112);
        pauseBarsSprite = CreatePauseBarsSprite(112);
        chevronDownSprite = CreateChevronDownSprite(64);
        backdropGradientSprite = CreateBackdropGradientSprite(512);
        vibrantBarGradientSprite = CreateVibrantBarGradientSprite(512);
        shootingStarSprite = CreateShootingStarSprite(160, 18);
        fairyWireSprite = CreateFairyWireSprite(512, 52);
        loadingArcSprite = CreateLoadingArcSprite(128, 8.5f);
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
        float r = Mathf.Min(radius, half - 1f);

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
                    float outer = Mathf.Clamp01(0.5f - dist);
                    float inner = Mathf.Clamp01(0.5f - (dist + borderThickness));
                    alpha = Mathf.Clamp01(outer - inner);
                }
                else
                {
                    alpha = Mathf.Clamp01(0.5f - dist);
                }

                float shade = borderOnly ? 1f : Mathf.Lerp(0.92f, 1.04f, (float)y / size);
                tex.SetPixel(x, y, new Color(shade, shade, shade, alpha));
            }
        }

        tex.Apply();
        int b = Mathf.CeilToInt(r + 2f);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    private Sprite CreateCircleSprite(int size, float borderThickness, bool borderOnly)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float half = size * 0.5f;
        float r = half - 1.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - half;
                float py = (y + 0.5f) - half;
                float dist = Mathf.Sqrt(px * px + py * py) - r;

                float alpha;
                if (borderOnly)
                {
                    float outer = Mathf.Clamp01(0.5f - dist);
                    float inner = Mathf.Clamp01(0.5f - (dist + borderThickness));
                    alpha = Mathf.Clamp01(outer - inner);
                }
                else
                {
                    alpha = Mathf.Clamp01(0.5f - dist);
                }

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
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
        float cornerRadius = size * 0.045f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float dist = SdTriangle(p, a, b, c) - cornerRadius;
                float alpha = Mathf.Clamp01(0.5f - dist);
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
        float r = size * 0.04f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = (x + 0.5f) - half;
                float py = (y + 0.5f) - half;

                float dLeft = SdBox(new Vector2(px + offsetX, py), new Vector2(barW * 0.5f, barH * 0.5f)) - r;
                float dRight = SdBox(new Vector2(px - offsetX, py), new Vector2(barW * 0.5f, barH * 0.5f)) - r;
                float dist = Mathf.Min(dLeft, dRight);

                float alpha = Mathf.Clamp01(0.5f - dist);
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
        bg.pixelsPerUnitMultiplier = 1f;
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
        borderImg.pixelsPerUnitMultiplier = 1f;
        borderImg.color = borderCol;

        return borderImg;
    }

    // =========================================================================
    // CZCIONKI I OSTROŚĆ TEKSTU
    // =========================================================================

    private void SetupCrispModernFont()
    {
        if (customFontAsset != null)
        {
            runtimeCrispFont = customFontAsset;
            return;
        }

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
                if (runtimeCrispFont != null && runtimeCrispFont.material != null)
                {
                    runtimeCrispFont.TryAddCharacters("AĄBCĆDEĘFGHIJKLŁMNŃOÓPQRSŚTUVWXYZŹŻaąbcćdeęfghijklłmnńoópqrsśtuvwxyzźż0123456789!@#$%^&*()-_=+[]{};:'\",.<>/?♪—•→✓✕↺★");
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[FONT] Nie udało się wygenerować czcionki systemowej HD: {ex.Message}");
        }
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
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        GameObject headerObj = new GameObject("Header", typeof(RectTransform), typeof(TextMeshProUGUI));
        headerObj.transform.SetParent(jukeboxPanelObj.transform, false);
        RectTransform headerRt = headerObj.GetComponent<RectTransform>();
        headerRt.sizeDelta = new Vector2(cardWidth, 22f);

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
            GameObject cardObj = new GameObject($"HistoryCard_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            cardObj.transform.SetParent(jukeboxPanelObj.transform, false);

            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(cardWidth, cardHeight);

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
            pillRt.anchorMin = new Vector2(0f, 0.5f);
            pillRt.anchorMax = new Vector2(0f, 0.5f);
            pillRt.pivot = new Vector2(0f, 0.5f);
            pillRt.anchoredPosition = new Vector2(7f, 0f);
            pillRt.sizeDelta = new Vector2(3.5f, 44f);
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
            infoTmp.fontSize = 14f;
            infoTmp.color = colTextPrimary;
            infoTmp.alignment = TextAlignmentOptions.MidlineLeft;
            infoTmp.textWrappingMode = TextWrappingModes.NoWrap;
            infoTmp.overflowMode = TextOverflowModes.Ellipsis;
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
        if (string.IsNullOrEmpty(rawSongTitle) && string.IsNullOrEmpty(rawArtistName))
            return;

        if (songHistory.Count > 0 && songHistory[0].trackId == currentTrackId && currentTrackId > 0)
            return;

        PlayedSongRecord record = new PlayedSongRecord
        {
            trackId = currentTrackId,
            artist = rawArtistName,
            title = rawSongTitle,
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

                slot.infoText.text = $"<size=102%><b>{rec.title}</b></size>\n<size=88%><color=#9AA2B8>{rec.artist}</color></size>\n<size=80%>{statusLine}</size>";

                Color statusCol = rec.wasWon ? correctColor : wrongColor;
                if (slot.statusPillImg != null) slot.statusPillImg.color = statusCol;
                if (slot.borderImg != null) slot.borderImg.color = new Color(statusCol.r, statusCol.g, statusCol.b, 0.28f);
            }
            else
            {
                historySlots[i].rootObj.SetActive(false);
            }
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
            if (inRt != null) inRt.anchoredPosition += new Vector2(0f, centralControlsOffsetY);

            ApplyGlassSurface(guessInputField.gameObject, colSurfaceElevated, new Color(1f, 1f, 1f, 0.14f), false);

            guessInputField.customCaretColor = true;
            guessInputField.caretColor = accentPrimaryColor;
            guessInputField.selectionColor = new Color(accentPrimaryColor.r, accentPrimaryColor.g, accentPrimaryColor.b, 0.35f);

            if (guessInputField.textComponent != null)
            {
                guessInputField.textComponent.color = colTextPrimary;
                SharpenSingleTMP(guessInputField.textComponent);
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
                if (btnRt != null) btnRt.anchoredPosition += new Vector2(0f, centralControlsOffsetY);

                Image btnImg = btn.GetComponent<Image>();
                ApplyGlassSurface(btn.gameObject, colSurfaceElevated, colBorderSubtle, false);

                if (btn.name.ToLower().Contains("guess") || rawLabel.ToUpper().Contains("ZGADNIJ") || rawLabel.ToUpper().Contains("POMI"))
                {
                    guessActionBtn = btn;
                    guessActionBtnTmp = btnText;
                    guessActionBtnLegacyText = legacyText;
                    guessActionBtnImg = btnImg;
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



        Vector2 playButtonCanvasPos = new Vector2(barCanvasPos.x, barCanvasPos.y + 236f);

        BuildPerfectProgressBar();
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

        Vector3[] inCorners = new Vector3[4];
        Vector3[] actionCorners = new Vector3[4];
        inRt.GetWorldCorners(inCorners);
        actionRt.GetWorldCorners(actionCorners);

        float inLeftX = commonParent.InverseTransformPoint(inCorners[0]).x;
        float inRightX = commonParent.InverseTransformPoint(inCorners[2]).x;
        float actionLeftX = commonParent.InverseTransformPoint(actionCorners[0]).x;
        float actionRightX = commonParent.InverseTransformPoint(actionCorners[2]).x;

        float rowLeftX = Mathf.Min(inLeftX, actionLeftX);
        float rowRightX = Mathf.Max(inRightX, actionRightX);

        if (nextRoundSceneBtn != null)
        {
            RectTransform nextRt = nextRoundSceneBtn.GetComponent<RectTransform>();
            Vector3[] nextCorners = new Vector3[4];
            nextRt.GetWorldCorners(nextCorners);
            float nextRightX = commonParent.InverseTransformPoint(nextCorners[2]).x;
            if (nextRightX > rowRightX)
            {
                rowRightX = nextRightX;
            }
        }

        float totalRowWidth = rowRightX - rowLeftX;
        if (totalRowWidth <= 120f) return;

        float gap = Mathf.Clamp(inputButtonGap, 6f, 40f);
        float targetBtnWidth = Mathf.Clamp(actionButtonWidth, 110f, totalRowWidth * 0.35f);
        float targetInputWidth = Mathf.Max(180f, totalRowWidth - targetBtnWidth - gap);

        // 1. Rozszerz pole wpisywania od lewej krawędzi wiersza
        float currentInWidth = inRightX - inLeftX;
        float inDeltaW = targetInputWidth - currentInWidth;
        inRt.sizeDelta = new Vector2(inRt.sizeDelta.x + inDeltaW, inRt.sizeDelta.y);
        float newInLeftX = inLeftX - inDeltaW * inRt.pivot.x;
        inRt.anchoredPosition += new Vector2(rowLeftX - newInLeftX, 0f);

        // 2. Zwęź i przesuń przycisk akcji do prawej krawędzi z wyraźnym odstępem (gap)
        float desiredActionLeftInCommon = rowLeftX + targetInputWidth + gap;
        Vector3 desiredActionLeftWorld = commonParent.TransformPoint(new Vector3(desiredActionLeftInCommon, 0f, 0f));
        float desiredActionLeftInOwnParent = actionParent.InverseTransformPoint(desiredActionLeftWorld).x;

        actionRt.GetWorldCorners(actionCorners);
        float ownActionLeftX = actionParent.InverseTransformPoint(actionCorners[0]).x;
        float ownActionRightX = actionParent.InverseTransformPoint(actionCorners[2]).x;
        float currentActionWidth = ownActionRightX - ownActionLeftX;

        float actionDeltaW = targetBtnWidth - currentActionWidth;
        actionRt.sizeDelta = new Vector2(actionRt.sizeDelta.x + actionDeltaW, actionRt.sizeDelta.y);
        float newOwnActionLeftX = ownActionLeftX - actionDeltaW * actionRt.pivot.x;
        actionRt.anchoredPosition += new Vector2(desiredActionLeftInOwnParent - newOwnActionLeftX, 0f);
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
        float tableWidth = customBarContainer != null ? customBarContainer.sizeDelta.x : 590f;
        float tableTopY = barCanvasPos.y - 98f;

        List<RectTransform> inputRowElements = new List<RectTransform>();
        if (guessInputField != null) inputRowElements.Add(guessInputField.GetComponent<RectTransform>());
        if (guessActionBtn != null) inputRowElements.Add(guessActionBtn.GetComponent<RectTransform>());
        if (nextRoundSceneBtn != null && nextRoundSceneBtn.gameObject.activeSelf)
            inputRowElements.Add(nextRoundSceneBtn.GetComponent<RectTransform>());

        if (inputRowElements.Count > 0)
        {
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;

            Vector3[] corners = new Vector3[4];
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
                tableWidth = Mathf.Clamp(maxX - minX, 460f, 760f);
                tableTopY = minY - 12f;
            }
        }

        float rowHeight = 35f;
        float rowSpacing = 5f;
        int totalRows = playTimes.Length;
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
            idxRt.anchoredPosition = new Vector2(14f, 0f);
            idxRt.sizeDelta = new Vector2(28f, 0f);

            TextMeshProUGUI idxTmp = idxObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) idxTmp.font = runtimeCrispFont;
            idxTmp.text = $"{i + 1}";
            idxTmp.fontSize = 13f;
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
            gRt.offsetMin = new Vector2(44f, 2f);
            gRt.offsetMax = new Vector2(-62f, -2f);

            TextMeshProUGUI guessTmp = guessTxtObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) guessTmp.font = runtimeCrispFont;
            guessTmp.text = "—";
            guessTmp.fontSize = 14f;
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
            sRt.anchoredPosition = new Vector2(-14f, 0f);
            sRt.sizeDelta = new Vector2(44f, 0f);

            TextMeshProUGUI stageTmp = stageObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) stageTmp.font = runtimeCrispFont;
            stageTmp.text = $"{playTimes[i]:0.#}s";
            stageTmp.fontSize = 12f;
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

        AttachStatTextToHorizontalPill(scoreText, colSurfaceDark, colBorderSubtle);
        AttachStatTextToHorizontalPill(streakText, colSurfaceDark, colBorderSubtle);
        AttachStatTextToHorizontalPill(highScoreText, colSurfaceDark, new Color(0.98f, 0.78f, 0.26f, 0.34f));
    }

    private void AttachStatTextToHorizontalPill(TMP_Text txt, Color bgCol, Color borderCol)
    {
        if (txt == null || statsRowContainerRt == null) return;

        GameObject pillObj = new GameObject($"StatPill_{txt.name}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        pillObj.transform.SetParent(statsRowContainerRt, false);

        RectTransform pillRt = pillObj.GetComponent<RectTransform>();
        pillRt.sizeDelta = new Vector2(190f, 48f);

        ApplyGlassSurface(pillObj, bgCol, borderCol, true);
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
        feedbackBannerBorderImg = ApplyGlassSurface(bannerObj, colSurfaceElevated, colBorderSubtle, true);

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

    private void UpdateGuessButtonLabel()
    {
        if (guessActionBtnTmp == null && guessActionBtnLegacyText == null) return;

        string targetText;

        if (won || lost)
        {
            targetText = "NAST.";
            if (guessActionBtnImg != null)
                guessActionBtnImg.color = accentPrimaryColor;
        }
        else
        {
            bool hasInput = guessInputField != null && !string.IsNullOrWhiteSpace(guessInputField.text);
            if (hasInput)
            {
                targetText = "ZGADNIJ";
                if (guessActionBtnImg != null)
                    guessActionBtnImg.color = accentPrimaryColor;
            }
            else
            {
                targetText = "POMIŃ";
                if (guessActionBtnImg != null)
                    guessActionBtnImg.color = colSurfaceElevated;
            }
        }

        if (guessActionBtnTmp != null)
        {
            guessActionBtnTmp.text = targetText;
            guessActionBtnTmp.enableAutoSizing = true;
            guessActionBtnTmp.fontSizeMin = 12f;
            guessActionBtnTmp.fontSizeMax = 16f;
        }

        if (guessActionBtnLegacyText != null)
        {
            guessActionBtnLegacyText.text = targetText;
        }
    }

    // =========================================================================
    // PASEK POSTĘPU Z GRADIENTEM I OPISAMI CZASU NAD BELKAMI
    // =========================================================================

    private void BuildPerfectProgressBar()
    {
        if (playbackBar == null && unlockedBar == null) return;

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

        GameObject containerObj = new GameObject("CustomProgressBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        containerObj.transform.SetParent(refRt.parent, false);
        containerObj.transform.SetSiblingIndex(refRt.GetSiblingIndex());

        customBarContainer = containerObj.GetComponent<RectTransform>();
        customBarContainer.anchorMin = refRt.anchorMin;
        customBarContainer.anchorMax = refRt.anchorMax;
        customBarContainer.pivot = refRt.pivot;
        customBarContainer.anchoredPosition = refRt.anchoredPosition;

        float barWidth = Mathf.Max(refRt.rect.width, 590f);
        float barHeight = 13f;
        customBarContainer.sizeDelta = new Vector2(barWidth, barHeight);
        customBarContainer.localScale = refRt.localScale;

        ApplyGlassSurface(containerObj, sliderTrackBgColor, sliderOutlineColor, true);

        GameObject innerArea = new GameObject("InnerMaskArea", typeof(RectTransform), typeof(RectMask2D));
        innerArea.transform.SetParent(customBarContainer, false);
        RectTransform innerRt = innerArea.GetComponent<RectTransform>();
        innerRt.anchorMin = Vector2.zero;
        innerRt.anchorMax = Vector2.one;
        innerRt.offsetMin = new Vector2(2f, 2f);
        innerRt.offsetMax = new Vector2(-2f, -2f);

        GameObject unlockedFillObj = new GameObject("UnlockedFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        unlockedFillObj.transform.SetParent(innerRt, false);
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
        customUnlockedFillImg.color = new Color(1f, 1f, 1f, 0.25f);
        customUnlockedFillImg.raycastTarget = false;

        GameObject playFillObj = new GameObject("PlaybackFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        playFillObj.transform.SetParent(innerRt, false);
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

        for (int i = 0; i < playTimes.Length; i++)
        {
            float tVal = playTimes[i];
            float ratio = (i == 0) ? 0f : Mathf.Clamp01(tVal / MaxPlayTime);
            bool isInnerTick = (i > 0 && i < playTimes.Length - 1);

            if (isInnerTick)
            {
                GameObject tickObj = new GameObject($"StageTick_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                tickObj.transform.SetParent(innerRt, false);

                RectTransform tickRt = tickObj.GetComponent<RectTransform>();
                tickRt.anchorMin = new Vector2(ratio, 0f);
                tickRt.anchorMax = new Vector2(ratio, 1f);
                tickRt.pivot = new Vector2(0.5f, 0.5f);
                tickRt.anchoredPosition = Vector2.zero;
                tickRt.sizeDelta = new Vector2(2f, 0f);

                Image tickImg = tickObj.GetComponent<Image>();
                tickImg.color = new Color(1f, 1f, 1f, 0.36f);
                tickImg.raycastTarget = false;

                barStageMarkers.Add(tickObj);
            }

            GameObject lblObj = new GameObject($"StageTimeLabel_{i}", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblObj.transform.SetParent(customBarContainer, false);

            RectTransform lblRt = lblObj.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(ratio, 1f);
            lblRt.anchorMax = new Vector2(ratio, 1f);

            if (i == 0)
                lblRt.pivot = new Vector2(0f, 0f);
            else if (i == playTimes.Length - 1)
                lblRt.pivot = new Vector2(1f, 0f);
            else
                lblRt.pivot = new Vector2(0.5f, 0f);

            lblRt.anchoredPosition = new Vector2(0f, 5f);
            lblRt.sizeDelta = new Vector2(48f, 18f);

            TextMeshProUGUI lblTmp = lblObj.GetComponent<TextMeshProUGUI>();
            if (runtimeCrispFont != null) lblTmp.font = runtimeCrispFont;
            lblTmp.text = $"{tVal:0.#}s";
            lblTmp.fontSize = 12f;
            lblTmp.fontStyle = FontStyles.Bold;
            lblTmp.color = new Color(0.54f, 0.58f, 0.68f, 0.85f);
            lblTmp.textWrappingMode = TextWrappingModes.NoWrap;
            lblTmp.overflowMode = TextOverflowModes.Overflow;
            lblTmp.raycastTarget = false;

            if (i == 0)
                lblTmp.alignment = TextAlignmentOptions.BottomLeft;
            else if (i == playTimes.Length - 1)
                lblTmp.alignment = TextAlignmentOptions.BottomRight;
            else
                lblTmp.alignment = TextAlignmentOptions.Bottom;

            SharpenSingleTMP(lblTmp);

            barStageMarkers.Add(lblObj);
            barStageLabels.Add(lblTmp);
        }
    }

    private void SetBarStageMarkersVisible(bool visible)
    {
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
                barStageLabels[i].color = isCurrent
                    ? new Color(0.95f, 0.96f, 0.99f, 1.0f)
                    : new Color(0.48f, 0.52f, 0.62f, 0.78f);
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

    // =========================================================================
    // AUTOCOMPLETE (LISTA PODPOWIEDZI)
    // =========================================================================

    private void OnGuessSubmitted(string text)
    {
        if (!isLoaded || won || lost) return;
        if (!string.IsNullOrWhiteSpace(text))
        {
            HideSuggestions();
            CheckAnswer();
        }
    }

    private void CreateScrollableAutoCompleteUI()
    {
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
            itemBg.color = new Color(1f, 1f, 1f, 0.04f);

            Button btn = itemObj.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(2.4f, 2.5f, 3.0f, 1f);
            cb.pressedColor = new Color(1.6f, 1.7f, 2.1f, 1f);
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
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.richText = true;
            tmp.extraPadding = true;
            tmp.raycastTarget = false;

            suggestionButtons.Add(btn);
            suggestionLabels.Add(tmp);
        }

        dropdownPanel.SetActive(false);
    }

    private void BuildSuggestionsList(List<DeezerTrack> tracks)
    {
        allSuggestions.Clear();
        HashSet<string> seen = new HashSet<string>();

        foreach (var t in tracks)
        {
            if (t == null) continue;
            string artist = t.artist != null && !string.IsNullOrEmpty(t.artist.name) ? t.artist.name.Trim() : "Nieznany";
            string title = !string.IsNullOrEmpty(t.title) ? Regex.Replace(t.title, @"\s*\(.*?\)", "").Trim() : "Nieznany";

            string display = $"{artist} - {title}";
            string norm = NormalizeForComparison(display);
            string normArtist = NormalizeForComparison(artist);

            if (!seen.Contains(norm))
            {
                seen.Add(norm);
                allSuggestions.Add(new SongSuggestion
                {
                    artist = artist,
                    title = title,
                    displayText = display,
                    normalizedSearch = norm,
                    normalizedArtist = normArtist
                });
            }
        }

        Debug.Log($"<color=cyan>[AUTOCOMPLETE] Zbudowano bazę {allSuggestions.Count} podpowiedzi.</color>");
    }

    private string FormatPrettySuggestion(SongSuggestion item, string rawInput)
    {
        string cleanInput = rawInput != null ? rawInput.Trim() : "";
        string artistPart = item.artist;
        string titlePart = item.title;

        if (cleanInput.Length >= 1)
        {
            string pattern = Regex.Escape(cleanInput);
            if (!artistGuessedInThisRound)
                artistPart = Regex.Replace(artistPart, pattern, "<color=#A594FF><b>$0</b></color>", RegexOptions.IgnoreCase);
            titlePart = Regex.Replace(titlePart, pattern, "<color=#A594FF><b>$0</b></color>", RegexOptions.IgnoreCase);
        }

        if (artistGuessedInThisRound)
        {
            return $"<color=#FAD05A>{artistPart}</color>  <color=#50586C>·</color>  <color=#F4F6FA><b>{titlePart}</b></color>";
        }

        return $"<color=#949CB2>{artistPart}</color>  <color=#50586C>·</color>  <color=#F4F6FA><b>{titlePart}</b></color>";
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

        if (currentMatches.Count == 0)
        {
            float emptyPanelHeight = itemHeight + 10f;
            panelRt.sizeDelta = new Vector2(0f, emptyPanelHeight);
            panelRt.anchoredPosition = new Vector2(0f, -6f);

            BringGuessInputAboveTable();
            dropdownPanel.SetActive(true);

            suggestionButtons[0].gameObject.SetActive(true);
            suggestionButtons[0].interactable = false;

            if (artistGuessedInThisRound)
                suggestionLabels[0].text = $"<color=#8E96AA><i>Brak utworów {rawArtistName} pasujących do wpisu...</i></color>";
            else
                suggestionLabels[0].text = "<color=#8E96AA><i>Brak pasujących utworów na playliście...</i></color>";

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

        int visibleCount = Mathf.Min(currentMatches.Count, maxVisibleSuggestions);
        float panelHeight = visibleCount * itemHeight + (visibleCount - 1) * 3f + 10f;

        panelRt.sizeDelta = new Vector2(0f, panelHeight);
        panelRt.anchoredPosition = new Vector2(0f, -6f);

        BringGuessInputAboveTable();
        dropdownPanel.SetActive(true);

        if (dropdownScrollRect != null)
        {
            dropdownScrollRect.scrollSensitivity = scrollSensitivity;
            dropdownScrollRect.StopMovement();
        }

        for (int i = 0; i < maxSearchResults; i++)
        {
            if (i < currentMatches.Count)
            {
                suggestionButtons[i].gameObject.SetActive(true);
                suggestionButtons[i].interactable = true;
                suggestionLabels[i].text = FormatPrettySuggestion(currentMatches[i], input);
            }
            else
            {
                suggestionButtons[i].gameObject.SetActive(false);
            }
        }

        if (contentRect != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            contentRect.anchoredPosition = Vector2.zero;
        }
        if (dropdownScrollRect != null)
        {
            dropdownScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void ApplySuggestion(string suggestionText)
    {
        ignoreInputCallback = true;
        guessInputField.text = suggestionText;
        guessInputField.caretPosition = suggestionText.Length;
        ignoreInputCallback = false;

        UpdateGuessButtonLabel();
        HideSuggestions();
        guessInputField.ActivateInputField();
    }

    private void HideSuggestions()
    {
        currentMatches.Clear();
        if (dropdownPanel != null) dropdownPanel.SetActive(false);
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
            rawArtistName = randomTrack.artist != null ? randomTrack.artist.name : "Nieznany";
            rawSongTitle = randomTrack.title != null ? Regex.Replace(randomTrack.title, @"\s*\(.*?\)", "").Trim() : "Nieznany";
            correctAnswer = $"<size=108%><b>{rawSongTitle}</b></size>\n<size=86%><color=#A4ACBE>{rawArtistName}</color></size>";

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
        string cleanFullMatch = $"{cleanArtist} {cleanTitle}";
        string cleanReverseMatch = $"{cleanTitle} {cleanArtist}";

        bool isFullWin = (playerGuess == cleanFullMatch) ||
                         (playerGuess == cleanReverseMatch) ||
                         (playerGuess == cleanTitle) ||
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
            SetGuessAttemptRow(timeIndex, $"{rawArtistName} - {rawSongTitle}", GuessRowVisualState.WonGreen);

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
        var normalizedString = text.Normalize(NormalizationForm.FormD);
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
    // ODTWARZANIE AUDIO I EFEKTY EKRANOWE
    // =========================================================================

    public void PlaySnippet()
    {
        if (isPlaylistDropdownOpen) SetPlaylistDropdownOpen(false);

        if (!isLoaded || won || lost)
        {
            Debug.LogWarning($"[PLAY] Nie można teraz odtworzyć (isLoaded={isLoaded}, won={won}, lost={lost})");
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
        UpdateProgress(0f);
        playRoutine = null;
    }

    private IEnumerator FadeOutAudio()
    {
        float fadeDuration = 0.45f;
        float t = 0f;

        while (t < fadeDuration)
        {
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

        if (customUnlockedFillImg != null)
        {
            float unlockedRatio = MaxPlayTime > 0.001f ? Mathf.Clamp01(CurrentPlayTime / MaxPlayTime) : 0f;
            customUnlockedFillImg.fillAmount = unlockedRatio;
        }

        if (customPlaybackFillImg != null)
        {
            customPlaybackFillImg.fillAmount = 0f;
        }
    }

    private void UpdateProgress(float elapsed)
    {
        if (customPlaybackFillImg != null)
        {
            float ratio = currentBarMaxDuration > 0.001f ? Mathf.Clamp01(elapsed / currentBarMaxDuration) : 0f;
            customPlaybackFillImg.fillAmount = ratio;
        }

        if (timeBarLabel != null)
        {
            timeBarLabel.text = $"<color=#F4F6FA><b>{elapsed:0.0}</b></color> <color=#586074>/</color> {CurrentPlayTime:0.0} s";
        }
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

    // =========================================================================
    // DEKORACJE ŚWIĄTECZNE (LAMPKI, ŚNIEG, SPADAJĄCA GWIAZDA)
    // =========================================================================

    private bool IsChristmasPlaylist(string playlistName)
    {
        if (!enableChristmasDecorations || string.IsNullOrWhiteSpace(playlistName))
            return false;

        string norm = NormalizeForComparison(playlistName);
        return norm.Contains("swiateczn") ||
               norm.Contains("christmas") ||
               norm.Contains("xmas") ||
               norm.Contains("koled") ||
               norm.Contains("zimow") ||
               norm.Contains("mikolaj") ||
               norm.Contains("santa");
    }

    private void UpdateChristmasThemeState(bool instant)
    {
        bool active = IsChristmasPlaylist(targetPlaylistName);
        christmasDecorTargetAlpha = active ? 1f : 0f;

        if (active && !won && !lost)
        {
            targetAmbientColor = new Color(0.92f, 0.34f, 0.38f, 1f);
        }

        if (christmasDecorCanvasGroup != null && instant)
        {
            christmasDecorCanvasGroup.alpha = christmasDecorTargetAlpha;
        }
    }

    private Sprite CreateFairyWireSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color clear = new Color(1f, 1f, 1f, 0f);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                tex.SetPixel(x, y, clear);

        for (int x = 0; x < width; x++)
        {
            float t = (float)x / (width - 1);
            float dropY = 6f + Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f)) * 22f;
            float centerY = (height - 1) - dropY;

            int yMin = Mathf.Max(0, Mathf.FloorToInt(centerY - 2f));
            int yMax = Mathf.Min(height - 1, Mathf.CeilToInt(centerY + 2f));

            for (int y = yMin; y <= yMax; y++)
            {
                float dist = Mathf.Abs(y - centerY);
                float alpha = Mathf.Clamp01(1.1f - dist * 0.75f) * 0.24f;
                tex.SetPixel(x, y, new Color(0.75f, 0.80f, 0.92f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite CreateShootingStarSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float headX = width * 0.88f;
        float midY = height * 0.5f;

        for (int y = 0; y < height; y++)
        {
            float dy = Mathf.Abs((y + 0.5f) - midY) / (height * 0.5f);
            float verticalFalloff = Mathf.Pow(Mathf.Clamp01(1f - dy), 2.2f);

            for (int x = 0; x < width; x++)
            {
                float px = x + 0.5f;
                float horizontalAlpha;

                if (px <= headX)
                {
                    float t = px / headX;
                    horizontalAlpha = Mathf.Pow(t, 2.6f);
                }
                else
                {
                    float t = 1f - (px - headX) / (width - headX);
                    horizontalAlpha = Mathf.Pow(Mathf.Clamp01(t), 1.6f);
                }

                float headBoost = Mathf.Exp(-Mathf.Pow((px - headX) / 5.5f, 2f)) * 0.45f;
                float alpha = Mathf.Clamp01(horizontalAlpha * verticalFalloff + headBoost * verticalFalloff);
                tex.SetPixel(x, y, new Color(1f, 0.98f, 0.92f, alpha));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }

    private void BuildChristmasDecorations(Canvas rootCanvas)
    {
        if (rootCanvas == null || christmasDecorRootRt != null) return;

        GameObject rootObj = new GameObject("ChristmasDecorationsLayer", typeof(RectTransform), typeof(CanvasGroup));
        rootObj.transform.SetParent(rootCanvas.transform, false);

        if (backgroundImage != null && backgroundImage.parent == rootCanvas.transform)
        {
            rootObj.transform.SetSiblingIndex(backgroundImage.GetSiblingIndex() + 1);
        }
        else
        {
            rootObj.transform.SetAsFirstSibling();
        }

        christmasDecorRootRt = rootObj.GetComponent<RectTransform>();
        christmasDecorRootRt.anchorMin = Vector2.zero;
        christmasDecorRootRt.anchorMax = Vector2.one;
        christmasDecorRootRt.offsetMin = Vector2.zero;
        christmasDecorRootRt.offsetMax = Vector2.zero;

        christmasDecorCanvasGroup = rootObj.GetComponent<CanvasGroup>();
        christmasDecorCanvasGroup.alpha = 0f;
        christmasDecorCanvasGroup.blocksRaycasts = false;
        christmasDecorCanvasGroup.interactable = false;

        // 1. Padający śnieg (2 warstwy głębi)
        snowflakes.Clear();
        GameObject snowLayer = new GameObject("SnowLayer", typeof(RectTransform));
        snowLayer.transform.SetParent(christmasDecorRootRt, false);
        RectTransform snowLayerRt = snowLayer.GetComponent<RectTransform>();
        snowLayerRt.anchorMin = Vector2.zero;
        snowLayerRt.anchorMax = Vector2.one;
        snowLayerRt.offsetMin = Vector2.zero;
        snowLayerRt.offsetMax = Vector2.zero;

        int totalFlakes = 52;
        for (int i = 0; i < totalFlakes; i++)
        {
            bool isSoftForeground = i >= 36;
            GameObject flakeObj = new GameObject($"Snowflake_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            flakeObj.transform.SetParent(snowLayerRt, false);

            RectTransform fRt = flakeObj.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.5f, 0.5f);
            fRt.anchorMax = new Vector2(0.5f, 0.5f);
            float size = isSoftForeground ? Random.Range(8.5f, 13.5f) : Random.Range(3.5f, 6.2f);
            fRt.sizeDelta = new Vector2(size, size);

            float startX = Random.Range(-1050f, 1050f);
            float startY = Random.Range(-580f, 580f);
            fRt.anchoredPosition = new Vector2(startX, startY);

            Image fImg = flakeObj.GetComponent<Image>();
            fImg.sprite = isSoftForeground ? radialGlowSprite : circleFillSprite;
            float alpha = isSoftForeground ? Random.Range(0.14f, 0.26f) : Random.Range(0.26f, 0.48f);
            fImg.color = new Color(0.92f, 0.96f, 1.00f, alpha);
            fImg.raycastTarget = false;

            snowflakes.Add(new SnowflakeParticle
            {
                rt = fRt,
                img = fImg,
                x = startX,
                y = startY,
                fallSpeed = isSoftForeground ? Random.Range(52f, 78f) : Random.Range(28f, 50f),
                swayAmp = Random.Range(14f, 34f),
                swayFreq = Random.Range(0.6f, 1.35f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                baseAlpha = alpha
            });
        }

        // 2. Spadająca gwiazda
        GameObject starObj = new GameObject("ShootingStar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        starObj.transform.SetParent(christmasDecorRootRt, false);
        shootingStarRt = starObj.GetComponent<RectTransform>();
        shootingStarRt.anchorMin = new Vector2(0.5f, 0.5f);
        shootingStarRt.anchorMax = new Vector2(0.5f, 0.5f);
        shootingStarRt.sizeDelta = new Vector2(170f, 18f);

        shootingStarImg = starObj.GetComponent<Image>();
        shootingStarImg.sprite = shootingStarSprite;
        shootingStarImg.color = new Color(1f, 0.98f, 0.90f, 0f);
        shootingStarImg.raycastTarget = false;
        shootingStarTimer = Random.Range(2.5f, 6.0f);

        // 3. Lampki choinkowe przy górnej krawędzi ekranu
        fairyBulbs.Clear();
        GameObject lightsRoot = new GameObject("FairyLightsTopBar", typeof(RectTransform));
        lightsRoot.transform.SetParent(christmasDecorRootRt, false);
        RectTransform lightsRt = lightsRoot.GetComponent<RectTransform>();
        lightsRt.anchorMin = new Vector2(0f, 1f);
        lightsRt.anchorMax = new Vector2(1f, 1f);
        lightsRt.pivot = new Vector2(0.5f, 1f);
        lightsRt.anchoredPosition = Vector2.zero;
        lightsRt.sizeDelta = new Vector2(0f, 52f);

        GameObject wireObj = new GameObject("FairyWire", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        wireObj.transform.SetParent(lightsRt, false);
        RectTransform wireRt = wireObj.GetComponent<RectTransform>();
        wireRt.anchorMin = Vector2.zero;
        wireRt.anchorMax = Vector2.one;
        wireRt.offsetMin = Vector2.zero;
        wireRt.offsetMax = Vector2.zero;

        Image wireImg = wireObj.GetComponent<Image>();
        wireImg.sprite = fairyWireSprite;
        wireImg.type = Image.Type.Simple;
        wireImg.color = Color.white;
        wireImg.raycastTarget = false;

        Color[] festivePalette = new Color[]
        {
            new Color(1.00f, 0.84f, 0.42f, 1f),
            new Color(1.00f, 0.38f, 0.46f, 1f),
            new Color(0.30f, 0.92f, 0.62f, 1f),
            new Color(0.42f, 0.82f, 1.00f, 1f),
            new Color(0.98f, 0.93f, 1.00f, 1f)
        };

        int bulbCount = 30;
        for (int i = 0; i < bulbCount; i++)
        {
            float t = Mathf.Lerp(0.02f, 0.98f, (float)i / (bulbCount - 1));
            float dropY = 6f + Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f)) * 22f;
            Color bulbCol = festivePalette[i % festivePalette.Length];

            GameObject bulbHolder = new GameObject($"FairyBulb_{i}", typeof(RectTransform));
            bulbHolder.transform.SetParent(lightsRt, false);
            RectTransform bRt = bulbHolder.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(t, 1f);
            bRt.anchorMax = new Vector2(t, 1f);
            bRt.pivot = new Vector2(0.5f, 0.5f);
            bRt.anchoredPosition = new Vector2(0f, -dropY);
            bRt.sizeDelta = new Vector2(28f, 28f);

            GameObject haloObj = new GameObject("Halo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            haloObj.transform.SetParent(bRt, false);
            RectTransform hRt = haloObj.GetComponent<RectTransform>();
            hRt.anchorMin = Vector2.zero;
            hRt.anchorMax = Vector2.one;
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;

            Image haloImg = haloObj.GetComponent<Image>();
            haloImg.sprite = radialGlowSprite;
            haloImg.color = new Color(bulbCol.r, bulbCol.g, bulbCol.b, 0.42f);
            haloImg.raycastTarget = false;

            GameObject coreObj = new GameObject("Core", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            coreObj.transform.SetParent(bRt, false);
            RectTransform cRt = coreObj.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(6.5f, 6.5f);

            Image coreImg = coreObj.GetComponent<Image>();
            coreImg.sprite = circleFillSprite;
            coreImg.color = Color.Lerp(bulbCol, Color.white, 0.35f);
            coreImg.raycastTarget = false;

            fairyBulbs.Add(new FairyLightBulb
            {
                coreImg = coreImg,
                haloImg = haloImg,
                baseColor = bulbCol,
                phase = i * 0.72f + Random.Range(0f, 1.2f),
                speed = Random.Range(1.8f, 3.1f)
            });
        }
    }

    private void UpdateChristmasDecorations()
    {
        if (christmasDecorCanvasGroup == null) return;

        float currentAlpha = christmasDecorCanvasGroup.alpha;
        if (!Mathf.Approximately(currentAlpha, christmasDecorTargetAlpha))
        {
            currentAlpha = Mathf.MoveTowards(currentAlpha, christmasDecorTargetAlpha, Time.deltaTime * 1.6f);
            christmasDecorCanvasGroup.alpha = currentAlpha;
        }

        if (currentAlpha <= 0.005f) return;

        for (int i = 0; i < fairyBulbs.Count; i++)
        {
            FairyLightBulb b = fairyBulbs[i];
            if (b.coreImg == null || b.haloImg == null) continue;

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * b.speed + b.phase);
            float haloAlpha = Mathf.Lerp(0.16f, 0.52f, wave);
            float coreAlpha = Mathf.Lerp(0.55f, 1.00f, wave);
            float haloScale = Mathf.Lerp(0.82f, 1.18f, wave);

            b.haloImg.color = new Color(b.baseColor.r, b.baseColor.g, b.baseColor.b, haloAlpha);
            b.haloImg.rectTransform.localScale = new Vector3(haloScale, haloScale, 1f);

            Color c = Color.Lerp(b.baseColor, Color.white, 0.25f + wave * 0.25f);
            c.a = coreAlpha;
            b.coreImg.color = c;
        }

        for (int i = 0; i < snowflakes.Count; i++)
        {
            SnowflakeParticle f = snowflakes[i];
            if (f.rt == null) continue;

            f.y -= f.fallSpeed * Time.deltaTime;
            if (f.y < -590f)
            {
                f.y = 590f;
                f.x = Random.Range(-1050f, 1050f);
            }

            float swayOffset = Mathf.Sin(Time.time * f.swayFreq + f.phase) * f.swayAmp;
            f.rt.anchoredPosition = new Vector2(f.x + swayOffset, f.y);
        }

        if (shootingStarRt != null && shootingStarImg != null)
        {
            if (!isShootingStarActive)
            {
                shootingStarTimer -= Time.deltaTime;
                if (shootingStarTimer <= 0f)
                {
                    isShootingStarActive = true;
                    shootingStarElapsed = 0f;
                    shootingStarDuration = Random.Range(0.85f, 1.15f);

                    bool leftToRight = Random.value > 0.35f;
                    float startX = leftToRight ? Random.Range(-780f, 120f) : Random.Range(-120f, 780f);
                    float startY = Random.Range(250f, 470f);
                    shootingStarStartPos = new Vector2(startX, startY);

                    float dirX = leftToRight ? Random.Range(620f, 820f) : Random.Range(-820f, -620f);
                    float dirY = Random.Range(-290f, -190f);
                    shootingStarVelocity = new Vector2(dirX, dirY);

                    float angle = Mathf.Atan2(dirY, dirX) * Mathf.Rad2Deg;
                    shootingStarRt.localRotation = Quaternion.Euler(0f, 0f, angle);
                    shootingStarRt.anchoredPosition = shootingStarStartPos;
                }
            }
            else
            {
                shootingStarElapsed += Time.deltaTime;
                float k = Mathf.Clamp01(shootingStarElapsed / shootingStarDuration);

                shootingStarRt.anchoredPosition = shootingStarStartPos + shootingStarVelocity * shootingStarElapsed;

                float fadeIn = Mathf.Clamp01(k / 0.22f);
                float fadeOut = Mathf.Clamp01((1f - k) / 0.38f);
                float starAlpha = fadeIn * fadeOut * 0.85f;

                shootingStarImg.color = new Color(1f, 0.98f, 0.90f, starAlpha);

                if (k >= 1f)
                {
                    isShootingStarActive = false;
                    shootingStarImg.color = new Color(1f, 0.98f, 0.90f, 0f);
                    shootingStarTimer = Random.Range(7f, 14f);
                }
            }
        }
    }
}

public class EightBitAudioRelay : MonoBehaviour
{
    [HideInInspector]
    public MusicPlayer owner;

    private void OnAudioFilterRead(float[] data, int channels)
    {
        if (owner != null)
        {
            owner.ProcessEightBitAudioBuffer(data, channels);
        }
    }
}