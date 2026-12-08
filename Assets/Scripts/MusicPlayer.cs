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

public partial class MusicPlayer : MonoBehaviour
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
    private RawImage volumeSliderFillImg;
    private Image volumeHandleImg;
    private Image volumeHandleGlowImg;
    private TextMeshProUGUI volumePercentTmp;
    private Image speakerBodyImg;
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
    private readonly List<Image> statsBadgeStars = new List<Image>();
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
    private Sprite modeButtonFillSprite;
    private Sprite modeButtonBorderSprite;
    private Sprite roundedSmallFillSprite;
    private Sprite pillFillSprite;
    private Sprite pillBorderSprite;
    private Sprite capsuleFillSprite;
    private Sprite capsuleBorderSprite;
    private Sprite circleFillSprite;
    private Sprite circleBorderSprite;
    private Sprite radialGlowSprite;
    private Sprite playTriangleSprite;
    private Sprite pauseBarsSprite;
    private Sprite chevronDownSprite;
    private Sprite backdropGradientSprite;
    private Sprite vibrantBarGradientSprite;
    private Sprite speakerConeSprite;
    private Sprite speakerWaveArcInnerSprite;
    private Sprite speakerWaveArcOuterSprite;
    private Sprite starIconSprite;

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
    private Coroutine enrichTracksCoroutine;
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
    private bool isFullSnippetPaused = false;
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
    private GameObject segmentedBarGroupObj;
    private GameObject continuousBarTrackObj;
    private bool barSegmentsModeActive = true;
    private readonly List<Image> barSegmentUnlockedImgs = new List<Image>();
    private readonly List<RawImage> barSegmentPlaybackFillImgs = new List<RawImage>();
    private readonly List<Image> barSegmentBorderImgs = new List<Image>();
    private readonly List<float> barSegmentStartNorms = new List<float>();
    private readonly List<float> barSegmentWidthNorms = new List<float>();

    private Button guessActionBtn;
    private Button nextRoundSceneBtn;
    private TMP_Text guessActionBtnTmp;
    private Text guessActionBtnLegacyText;
    private Image guessActionBtnImg;
    private Image guessInputBorderImg;
    private Image guessActionBtnBorderImg;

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
        public string fullSongTitle;
        public string cleanTitle;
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
    private string fullSongTitle = "";
    private string rawFeatText = "";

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
        HandleAutoCompleteKeyboardNavigation();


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
            UpdateInputFocusVisuals();
            UpdateLoadingAnimation();
            UpdateChristmasDecorations();
            ApplyVolumeWidgetTransform();
            ApplyQuitButtonTransform();
            HandleVolumeScrollWheel();
        }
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
}
