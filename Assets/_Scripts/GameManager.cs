using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TrEnMemoryGame.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Kartlar ve Jokerler")]
    public List<Card> allCards = new List<Card>();
    public int scoreMultiplier = 1; 

    [Header("RekabetÃƒÂ§i Mod AyarlarÃ„Â±")]
    public TMPro.TextMeshProUGUI scoreText;
    private int currentScore = 0;
    private int scoreInTransit;
    private OctopusPairCollector pairCollector;

    [Header("Ayarlar")]
    public LevelData levelData;
    public GameObject cardPrefab;
    public Transform gridContainer;
    public Sprite panelSprite; // Inspector'dan atanacak platform gÃƒÂ¶rseli
    
    [Header("Manuel Platform (Raf) AyarlarÃ„Â±")]
    public Transform[] rowPanels;              // Unity'den elle sÃƒÂ¼rÃƒÂ¼klenecek paneller
    public float cardSizeMultiplier = 0.5f;    // KartlarÃ„Â±n boyutu (0.5 = YarÃ„Â± yarÃ„Â±ya)
    public float cardSpacingX = 15f;           // Kartlar arasÃ„Â± yatay mesafe
    public float panelEntrySpeed = 3.2f;

    [Header("UI")]
    public GameObject gameOverPanel;
    public TextMeshProUGUI resultText;
    public TextMeshProUGUI timerText;
    [SerializeField] private GameObject timerBadge;
    [SerializeField] private GameSummaryView gameSummary;
    [SerializeField] private IntroTutorialView introTutorial;
    [SerializeField] private GamePauseView pauseView;
    [SerializeField] private ComboHudView comboHud;

    private const float ComboWindow = 6f;
    private const int MaxComboBonusSteps = 3;
    private int _comboStreak;
    private float _comboRemaining;
    private int _comboGold;
    private int _comboExperience;

    private bool _isTutorial;
    private bool sceneTransitionInProgress;
    private bool _pauseOpen;
    private bool _ownsTimeScale;
    private float _resumeTimeScale;
    private int _runCardCount;
    private BoosterKind _runBooster;
    private int _runMatches;
    private int _runMistakes;
    private WordLanguagePair _wordLanguages;
    private TMP_FontAsset _wordFont;
    private readonly List<LevelData.WordPair> _playedPairs = new List<LevelData.WordPair>();

    private Card _firstCard;
    private Card _secondCard;
    private bool _isProcessing = false;
    private int _totalPairs;
    private int _currentMatches;

    private string _currentMode;
    private string _currentCategory;
    private float _boardStartedAt = -1f;
    private bool _usedJoker;
    private string onlineRunAccount;
    private bool _isMemoryPreview;
    private Card _hintedCard;
    private int completedBoards;
    private bool IsAcceptedMatch => _isProcessing && _firstCard != null && _secondCard != null &&
        _firstCard.GetID() == _secondCard.GetID();
    private float _doubleScoreTimeLeft;
    private const float DoubleScoreDuration = 10f;
    private bool IsTimedMode => _currentMode == "TimeAttack" || _currentMode == "Competitive";
    private bool CanAcceptInput => _isGameActive && !_pauseOpen && !_isDealingCards && !_isFinishingBoard && !_isProcessing && !_isMemoryPreview && (!IsTimedMode || _timeLeft > 0f);
    private bool HoldsComboClock => _isProcessing && _firstCard != null && _secondCard != null &&
        (_firstCard.GetID() == _secondCard.GetID() || (_runBooster == BoosterKind.TidalShield && _runMistakes == 0));
    private float _timeLeft = 60f;
    private bool _isGameActive = false;
    private bool _isDealingCards = false;
    private bool _isFinishingBoard;
    private bool _skipPanelAnimation = false; // RekabetÃƒÂ§i modda tur geÃƒÂ§iÃ…Å¸lerinde paneller animasyon yapmaz

    [Header("Joker ArayÃƒÂ¼zÃƒÂ¼")]
    public GameObject jokerListPanel;
    private bool _isJokerMenuOpen = false;
    private bool _jokerProtectionActive;
    public TextMeshProUGUI[] jokerBadgeTexts;
    
    [Header("SeÃƒÂ§ili Jokerler (Alt Bar)")]
    public Transform selectedJokerBar; // Oyun sahnesinin altÃ„Â±nda 3 joker ikonu gÃƒÂ¶sterecek panel
    public Sprite[] jokerBarSprites;   // Inspector'dan atanacak joker gÃƒÂ¶rselleri (sÃ„Â±rayla: ExtraTime, Memory, Hint, AI, HalfOpen, DoubleScore, Risk)
    [SerializeField] private TextMeshProUGUI jokerStockLabelPrefab;
    private readonly List<(string inventoryKey, Button button, TextMeshProUGUI label)> selectedJokerCounts =
        new List<(string inventoryKey, Button button, TextMeshProUGUI label)>();
    
    private static readonly string[] _jokerBarKeys = {
        "Joker_ExtraTime", "Joker_Memory", "Joker_Hint", "Joker_AI",
        "Joker_HalfOpen", "Joker_DoubleScore", "Joker_Risk", "Joker_Koruma"
    };

    private GameObject _darkOverlay;

    private void Awake()
    {
        Instance = this;
    }

    public class CardData
    {
        public int id;
        public string word;
        public int matchId;
    }

    [System.Serializable]
    public class CategoryDataList
    {
        public List<LevelData.WordPair> wordPairs;
    }

    private void Start()
    {
        // Eski joker menÃƒÂ¼sÃƒÂ¼nÃƒÂ¼ tamamen kapat
        if (jokerListPanel != null) jokerListPanel.SetActive(false);
        if (jokerListPanel != null && jokerListPanel.transform.parent != null)
            jokerListPanel.transform.parent.gameObject.SetActive(false);

        var entry = IntroTutorialView.TakeEntry();
        bool introFlow = entry != IntroTutorialView.Entry.NormalGame;
        _isTutorial = entry == IntroTutorialView.Entry.Demo || entry == IntroTutorialView.Entry.DemoReplay;
        _currentMode = introFlow ? "Classic" : PlayerPrefs.GetString("GameMode", "Classic");
        GameFeedback.UseGameMusic(_currentMode);
        if (comboHud != null)
        {
            comboHud.gameObject.SetActive(!introFlow);
            if (_currentMode == "Competitive" && scoreText != null)
                comboHud.AlignWithScore(scoreText.rectTransform);
        }
        if (entry == IntroTutorialView.Entry.AccountChoice && selectedJokerBar != null)
            selectedJokerBar.gameObject.SetActive(false);

        if (_currentMode == "TimeAttack")
        {
            _timeLeft = 60f; 
            (timerBadge != null ? timerBadge : timerText.gameObject).SetActive(true);
            ToggleScoreVisibility(false);
        }
        else if (_currentMode == "Competitive")
        {
            _timeLeft = 60f;
            (timerBadge != null ? timerBadge : timerText.gameObject).SetActive(true);

            currentScore = 0;
            ToggleScoreVisibility(true);
            UpdateScoreText();
        }
        else
        {
            (timerBadge != null ? timerBadge : timerText.gameObject).SetActive(false);
            ToggleScoreVisibility(false);
        }

        if (entry == IntroTutorialView.Entry.AccountChoice)
        {
            introTutorial.ShowAccountOffer();
            return;
        }
        if (_isTutorial)
        {
            PrepareJokerBar();
            var ai = CreateJokerButton("Tutorial AI", "Joker_AI", UseJoker_AI);
            var memory = CreateJokerButton("Tutorial Memory", "Joker_Memory", UseJoker_Memory);
            introTutorial.Begin(entry == IntroTutorialView.Entry.DemoReplay, ai, memory);
        }
        else
        {
            SetupSelectedJokerBar();
        }
        pairCollector = OctopusPairCollector.Create(gridContainer, scoreText, _currentMode == "Competitive", _isTutorial);
        StartGame();
    }

    private void ToggleScoreVisibility(bool isVisible)
    {
        if (scoreText != null)
        {
            scoreText.gameObject.SetActive(isVisible);
            if (scoreText.transform.parent != null)
            {
                Transform skorboard = scoreText.transform.parent.Find("skorboard");
                if (skorboard != null)
                {
                    skorboard.gameObject.SetActive(isVisible);
                }
            }
        }
    }

    private void UpdateScoreText()
    {
        if (scoreText != null) scoreText.text = Mathf.Max(0, currentScore - scoreInTransit).ToString();
    }

    private void SetupSelectedJokerBar()
    {
        if (selectedJokerBar == null) return;
        PrepareJokerBar();

        var jokerMethods = new Dictionary<string, System.Action>
        {
            { "Joker_ExtraTime", UseJoker_ExtraTime },
            { "Joker_Memory", UseJoker_Memory },
            { "Joker_Hint", UseJoker_Hint },
            { "Joker_AI", UseJoker_AI },
            { "Joker_HalfOpen", UseJoker_HalfOpen },
            { "Joker_DoubleScore", UseJoker_DoubleScore },
            { "Joker_Risk", UseJoker_Risk },
            { "Joker_Koruma", UseJoker_Protection },
        };

        for (int i = 0; i < 3; i++)
        {
            string jokerKey = PlayerPrefs.GetString("SelectedJoker_" + i, "");
            if (string.IsNullOrEmpty(jokerKey) || !IsJokerAllowedInMode(jokerKey, _currentMode)) continue;
            if (!jokerMethods.TryGetValue(jokerKey, out var action)) continue;

            var button = CreateJokerButton("SelJoker_" + i, jokerKey, action);
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            selectedJokerCounts.Add((jokerKey, button, label));
        }

        RefreshSelectedJokerBadges();
    }

    private void PrepareJokerBar()
    {
        selectedJokerCounts.Clear();
        for (int i = selectedJokerBar.childCount - 1; i >= 0; i--)
            Destroy(selectedJokerBar.GetChild(i).gameObject);

        var layout = selectedJokerBar.GetComponent<HorizontalLayoutGroup>();
        if (layout == null) layout = selectedJokerBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 30;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
    }

    private Button CreateJokerButton(string name, string jokerKey, System.Action action)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(selectedJokerBar, false);
        obj.GetComponent<RectTransform>().sizeDelta = new Vector2(164f, 195f);

        var image = obj.GetComponent<Image>();
        int index = System.Array.IndexOf(_jokerBarKeys, jokerKey);
        if (jokerBarSprites != null && index >= 0 && index < jokerBarSprites.Length)
        {
            image.sprite = jokerBarSprites[index];
            image.preserveAspect = true;
        }

        if (jokerStockLabelPrefab != null)
        {
            var label = Instantiate(jokerStockLabelPrefab, obj.transform, false);
            var lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0.60f, 0.74f);
            lrt.anchorMax = new Vector2(0.89f, 0.88f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            if (_isTutorial) label.text = StoreProductInfo.FormatQuantity(1);
        }

        var button = obj.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action());
        UiButtonFeedback.Attach(button);
        return button;
    }

    /// <summary>
    /// SeÃƒÂ§ili joker bar'daki badge (adet) yazÃ„Â±larÃ„Â±nÃ„Â± gÃƒÂ¼nceller.
    /// </summary>
    private void RefreshSelectedJokerBadges()
    {
        foreach (var badge in selectedJokerCounts)
        {
            string key = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(badge.inventoryKey);
            int count = PlayerPrefs.GetInt(key, 0);
            if (badge.label != null) badge.label.text = StoreProductInfo.FormatQuantity(count);
            badge.button.interactable = count > 0;
            badge.button.image.color = count > 0 ? Color.white : new Color32(137, 163, 179, 187);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_pauseOpen) ResumeGame();
            else PauseGame();
        }

        if (!_isTutorial && Input.GetKeyDown(KeyCode.J))
        {
            onlineRunAccount = null;
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_ExtraTime"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_Memory"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_Hint"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_AI"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_HalfOpen"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_DoubleScore"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_Risk"), 5);
            PlayerPrefs.Save();

            RefreshSelectedJokerBadges();
            if (_isJokerMenuOpen) UpdateJokerBadges();
            Debug.Log("HÃ„Â°LE AKTÃ„Â°F: TÃƒÂ¼m jokerlerden 5'er adet eklendi!");
        }

        if (_isGameActive && !_isDealingCards && !_isFinishingBoard && !HoldsComboClock && !_pauseOpen)
            AdvanceCombo(Time.deltaTime);

        if (IsTimedMode && _isGameActive && !_isDealingCards && !_isFinishingBoard && !_pauseOpen)
        {
            if (_doubleScoreTimeLeft > 0f)
            {
                _doubleScoreTimeLeft = Mathf.Max(0f, _doubleScoreTimeLeft - Time.deltaTime);
                if (_doubleScoreTimeLeft == 0f) scoreMultiplier = 1;
            }

            int previousSeconds = Mathf.CeilToInt(_timeLeft);
            _timeLeft = Mathf.Max(0f, _timeLeft - Time.deltaTime);
            int seconds = Mathf.CeilToInt(_timeLeft);
            timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            timerText.color = seconds <= 5 ? new Color32(255, 144, 120, 255) : Color.white;
            if (seconds != previousSeconds && seconds > 0 && seconds <= 5)
                GameFeedback.Play(GameFeedback.Sound.TimerTick, volumeScale: 0.72f);

            if (_timeLeft <= 0f && !IsAcceptedMatch)
            {
                GameOver(false);
            }
        }
    }

    public void PauseGame()
    {
        if (!_isGameActive || _isTutorial || _pauseOpen || pauseView == null) return;

        _pauseOpen = true;
        _resumeTimeScale = Time.timeScale;
        _ownsTimeScale = true;
        Time.timeScale = 0f;
        pauseView.Show(_currentMode, currentScore, _currentMatches, _totalPairs, _runMistakes, _timeLeft);
    }

    public void ResumeGame()
    {
        if (!_pauseOpen) return;
        _pauseOpen = false;
        RestoreTimeScale();
        if (pauseView != null) pauseView.Hide();
    }

    private void RestoreTimeScale()
    {
        if (!_ownsTimeScale) return;
        Time.timeScale = _resumeTimeScale;
        _ownsTimeScale = false;
    }

    private void OnDestroy() => RestoreTimeScale();

    private void OnApplicationPause(bool paused)
    {
        if (paused) PauseGame();
    }

    void StartGame(bool isNewRound = false)
    {
        StopAllCoroutines();
        _skipPanelAnimation = isNewRound || _isTutorial;

        _isGameActive = true;
        _isDealingCards = false;
        _isFinishingBoard = false;
        _currentMatches = 0;
        _firstCard = null;
        _secondCard = null;
        _isProcessing = false;
        _isMemoryPreview = false;
        _hintedCard = null;

        _boardStartedAt = -1f;
        if (!isNewRound)
        {
            ResetCombo();
            _comboGold = 0;
            _comboExperience = 0;
            _usedJoker = false;
            _runMatches = 0;
            completedBoards = 0;
            _runMistakes = 0;
            _playedPairs.Clear();
            _wordLanguages = _isTutorial ? WordLanguagePair.Default : GamePreferences.LanguagePair;
            _wordFont = Resources.Load<TMP_FontAsset>("WordDeckText");
            _runBooster = _isTutorial ? BoosterKind.None : BoosterInventory.ActiveForGame(_currentMode);
            onlineRunAccount = !_isTutorial && _currentMode == "Competitive" && _runBooster == BoosterKind.None &&
                TrEnMemoryGame.Auth.PlayGamesServices.Connected
                ? TrEnMemoryGame.Auth.AuthManager.Instance.LoggedInEmail : null;
            if (_runBooster == BoosterKind.OxygenTank) _timeLeft += 20f;
            if (!_isTutorial) PlayerPrefs.SetInt("CurrentMistakes", 0);
            _doubleScoreTimeLeft = 0f;
            scoreMultiplier = 1;
        }
        _currentCategory = WordDeckCatalog.NormalizeCategory(PlayerPrefs.GetString("SelectedCategory", WordDeckCatalog.MixedCategory));
        string selectedLevel = PlayerPrefs.GetString("SelectedLanguage", "A1");
        List<LevelData.WordPair> activePairs;
        if (_isTutorial)
        {
            activePairs = new List<LevelData.WordPair>
            {
                new LevelData.WordPair { turkishWord = "Kedi", englishWord = "Cat" },
                new LevelData.WordPair { turkishWord = "Elma", englishWord = "Apple" },
                new LevelData.WordPair { turkishWord = "Kitap", englishWord = "Book" },
                new LevelData.WordPair { turkishWord = "Balık", englishWord = "Fish" },
                new LevelData.WordPair { turkishWord = "Güneş", englishWord = "Sun" },
                new LevelData.WordPair { turkishWord = "Süt", englishWord = "Milk" },
            };
        }
        else
        {
            activePairs = WordDeckCatalog.Load(_currentCategory, selectedLevel, _wordLanguages);
            if (activePairs.Count == 0 && _currentCategory != WordDeckCatalog.MixedCategory)
                activePairs = WordDeckCatalog.Load(WordDeckCatalog.MixedCategory, selectedLevel, _wordLanguages);
            if (activePairs.Count == 0 && _wordLanguages.IsEnglishTurkish &&
                selectedLevel == "A1" && levelData?.wordPairs != null)
                activePairs = new List<LevelData.WordPair>(levelData.wordPairs);

            var seen = new HashSet<LevelData.WordPair>();
            if (isNewRound)
            {
                var played = new HashSet<(string, string)>();
                foreach (var pair in _playedPairs)
                    played.Add((WordDeckCatalog.Translate(pair, _wordLanguages.First),
                        WordDeckCatalog.Translate(pair, _wordLanguages.Second)));
                foreach (var pair in activePairs)
                    if (played.Contains((WordDeckCatalog.Translate(pair, _wordLanguages.First),
                        WordDeckCatalog.Translate(pair, _wordLanguages.Second))))
                        seen.Add(pair);
            }

            for (int i = 0; i < activePairs.Count; i++)
            {
                int randomIndex = Random.Range(i, activePairs.Count);
                (activePairs[i], activePairs[randomIndex]) = (activePairs[randomIndex], activePairs[i]);
            }
            if (seen.Count > 0 && seen.Count < activePairs.Count)
            {
                var unseenFirst = activePairs.FindAll(pair => !seen.Contains(pair));
                unseenFirst.AddRange(activePairs.FindAll(seen.Contains));
                activePairs = unseenFirst;
            }
        }

        if (!isNewRound)
        {
            _runCardCount = _isTutorial ? IntroTutorialView.PairCount * 2 :
                CompetitiveScores.NormalizeCardCount(PlayerPrefs.GetInt("SelectedCardCount", 12));
        }
        _totalPairs = Mathf.Min(_runCardCount / 2, activePairs.Count);
        if (_totalPairs == 0)
        {
            _isGameActive = false;
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            if (resultText != null) resultText.text = "Kelime destesi yüklenemedi.";
            if (gameSummary != null) gameSummary.gameObject.SetActive(false);
            return;
        }

        if (!isNewRound && _currentMode == "Competitive" && !PearlWallet.TrySpendCompetitiveEntry())
        {
            _isGameActive = false;
            ReturnToPearlStore();
            return;
        }

        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        // 1. Arka planı karartan katman
        if (_darkOverlay == null && gridContainer.parent != null)
        {
            _darkOverlay = new GameObject("DarkOverlay", typeof(RectTransform), typeof(Image));
            _darkOverlay.transform.SetParent(gridContainer.parent, false);
            _darkOverlay.transform.SetSiblingIndex(gridContainer.GetSiblingIndex());
            
            RectTransform overlayRT = _darkOverlay.GetComponent<RectTransform>();
            overlayRT.anchorMin = Vector2.zero;
            overlayRT.anchorMax = Vector2.one;
            overlayRT.sizeDelta = Vector2.zero;
            overlayRT.offsetMin = new Vector2(-3000, -3000); 
            overlayRT.offsetMax = new Vector2(3000, 3000);
            
            Image img = _darkOverlay.GetComponent<Image>();
            img.color = new Color(0, 0, 0, 0.65f);
        }
        if (_darkOverlay != null) _darkOverlay.SetActive(true);

        allCards.Clear();

        // Desteyi oluştur
        var deck = new List<CardData>();
        for (int i = 0; i < _totalPairs; i++)
        {
            var pair = activePairs[i];
            string first = WordDeckCatalog.Translate(pair, _wordLanguages.First);
            string second = WordDeckCatalog.Translate(pair, _wordLanguages.Second);
            if (!_isTutorial && !_playedPairs.Exists(played =>
                WordDeckCatalog.Translate(played, _wordLanguages.First) == first &&
                WordDeckCatalog.Translate(played, _wordLanguages.Second) == second))
            {
                _playedPairs.Add(pair);
            }
            deck.Add(new CardData { id = deck.Count, word = first, matchId = i });
            deck.Add(new CardData { id = deck.Count, word = second, matchId = i });
        }

        for (int i = 0; i < deck.Count; i++)
        {
            CardData temp = deck[i];
            int randomIndex = Random.Range(i, deck.Count);
            deck[i] = deck[randomIndex];
            deck[randomIndex] = temp;
        }

        // 2. Oyun moduna gÃƒÂ¶re satÃ„Â±r/sÃƒÂ¼tun belirle
        // 12 kart (3x4) -> 3 satÃ„Â±r, 4 sÃƒÂ¼tun | 16 kart (4x4) -> 4 satÃ„Â±r, 4 sÃƒÂ¼tun | 20 kart (4x5) -> 4 satÃ„Â±r, 5 sÃƒÂ¼tun
        int totalCards = deck.Count;
        int columns;
        int rows;

        if (totalCards == 20)      { columns = 5; rows = 4; }
        else if (totalCards == 16) { columns = 4; rows = 4; }
        else                       { columns = 4; rows = 3; } // 12 kart = 3x4

        // 3. Panelleri bul (referans kaybolmuÃ…Å¸sa isme gÃƒÂ¶re ara)
        if (rowPanels == null || rowPanels.Length < 4 || rowPanels[0] == null)
        {
            rowPanels = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                Transform found = gridContainer.Find("CardRowPanel_" + i);
                if (found != null) rowPanels[i] = found;
            }

            if (rowPanels[0] == null)
            {
                Debug.LogError("Sahnedeki CardRowPanel objeleri eksik! LÃƒÂ¼tfen sahnede 4 adet paneli oluÃ…Å¸turun.");
                return;
            }
        }

        // 4. Panelleri etkinleÃ…Å¸tir/gizle ve eski kartlarÃ„Â± temizle
        for (int i = 0; i < rowPanels.Length; i++)
        {
            if (rowPanels[i] == null) continue;

            if (i < rows)
            {
                rowPanels[i].gameObject.SetActive(true);
                // Sadece CardGridArea iÃƒÂ§indeki kartlarÃ„Â± sil (BackgroundImage'a dokunma)
                Transform gridArea = rowPanels[i].Find("CardGridArea");
                if (gridArea != null)
                {
                    for (int c = gridArea.childCount - 1; c >= 0; c--)
                        Destroy(gridArea.GetChild(c).gameObject);
                }
            }
            else
            {
                // 3x4 modunda 4. panel (index 3) gizlenir
                rowPanels[i].gameObject.SetActive(false);
            }
        }

        // 5. KartlarÃ„Â± CardGridArea'lara daÃ„Å¸Ã„Â±t
        for (int i = 0; i < deck.Count; i++)
        {
            int panelIndex = i / columns;
            if (panelIndex >= rows) panelIndex = rows - 1;
            if (rowPanels[panelIndex] == null) continue;

            Transform targetGrid = rowPanels[panelIndex].Find("CardGridArea");
            if (targetGrid == null) targetGrid = rowPanels[panelIndex];

            GameObject newCardObj = Instantiate(cardPrefab, targetGrid);
            Card newCardScript = newCardObj.GetComponent<Card>();
            newCardScript.Setup(deck[i].matchId, deck[i].word, this, _wordFont,
                preferWordFont: !_wordLanguages.IsEnglishTurkish);
            allCards.Add(newCardScript);
            
            CanvasGroup cg = newCardScript.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = GameFeedback.ReducedMotion ? 1f : 0f;
        }

        AdjustGridSize(deck.Count);

        StartCoroutine(DealCardsRoutine(allCards));
    }

    private void AdjustGridSize(int cardCount)
    {
        if (rowPanels == null || rowPanels.Length == 0) return;
        
        Canvas.ForceUpdateCanvases();
        
        int columns = _isTutorial ? 3 : cardCount == 20 ? 5 : 4;
        
        float spacingX = cardSpacingX; 
        
        float cardAspect = 0.75f; 
        if (cardPrefab != null)
        {
            RectTransform prefabRT = cardPrefab.GetComponent<RectTransform>();
            if (prefabRT.rect.height > 0) cardAspect = prefabRT.rect.width / prefabRT.rect.height;
        }

        foreach (Transform panel in rowPanels)
        {
            if (panel == null || !panel.gameObject.activeSelf) continue;
            
            Transform gridArea = panel.Find("CardGridArea");
            if (gridArea == null) gridArea = panel;

            RectTransform areaRT = gridArea.GetComponent<RectTransform>();
            float areaWidth = areaRT.rect.width;
            float areaHeight = areaRT.rect.height;
            
            float cellWidth = (areaWidth - (spacingX * (columns - 1))) / columns;
            float cellHeight = areaHeight;
            
            float size = Mathf.Min(cellWidth, cellHeight);
            Vector2 finalCellSize = new Vector2(size, size / cardAspect);
            
            if (finalCellSize.y > cellHeight)
            {
                finalCellSize.y = cellHeight;
                finalCellSize.x = cellHeight * cardAspect;
            }

            finalCellSize *= cardSizeMultiplier;

            GridLayoutGroup grid = gridArea.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
                grid.padding = new RectOffset(0, 0, 0, 0);
                grid.spacing = new Vector2(spacingX, 0);
                grid.cellSize = finalCellSize;
            }
        }
    }

    private IEnumerator DealCardsRoutine(List<Card> newCards)
    {
        _isDealingCards = true;

        yield return null;
        Canvas.ForceUpdateCanvases();

        if (GameFeedback.ReducedMotion)
        {
            foreach (Card c in newCards)
            {
                if (c != null && c.TryGetComponent(out CanvasGroup cg))
                    cg.alpha = 1f;
            }
            GameFeedback.Play(GameFeedback.Sound.CardPlace);
            MarkBoardReady();
            yield break;
        }

        // Capture layout positions before temporarily moving the shelves and cards.
        List<Transform> activePanels = new List<Transform>();
        List<Vector3> originalLocalPositions = new List<Vector3>();

        for (int i = 0; i < rowPanels.Length; i++)
        {
            if (rowPanels[i] != null && rowPanels[i].gameObject.activeSelf)
            {
                activePanels.Add(rowPanels[i]);
                originalLocalPositions.Add(rowPanels[i].localPosition);
            }
        }

        // 2. KartlarÃ„Â±n hedef pozisyonlarÃ„Â±nÃ„Â± kaydet (grid layout aÃƒÂ§Ã„Â±kken)
        List<Vector3> cardTargetWorldPositions = new List<Vector3>();
        List<Transform> cardOriginalParents = new List<Transform>();
        List<int> cardSiblingIndices = new List<int>();

        foreach (Card c in newCards)
        {
            if (c == null) continue;
            cardTargetWorldPositions.Add(c.transform.position);
            cardOriginalParents.Add(c.transform.parent);
            cardSiblingIndices.Add(c.transform.GetSiblingIndex());
        }

        // 3. Grid layoutlarÃ„Â± geÃƒÂ§ici kapat (animasyon sÃ„Â±rasÃ„Â±nda)
        foreach (Transform panel in activePanels)
        {
            Transform gridArea = panel.Find("CardGridArea");
            if (gridArea == null) gridArea = panel;
            GridLayoutGroup g = gridArea.GetComponent<GridLayoutGroup>();
            if (g != null) g.enabled = false;
        }

        var deal = DOTween.Sequence().SetLink(gameObject);
        if (!_skipPanelAnimation)
        {
            for (int i = 0; i < activePanels.Count; i++)
            {
                Vector3 offscreenPos = originalLocalPositions[i];
                offscreenPos.x += i % 2 == 0 ? -2500f : 2500f;
                activePanels[i].localPosition = offscreenPos;
                deal.Insert(0f, activePanels[i].DOLocalMoveX(originalLocalPositions[i].x, panelEntrySpeed)
                    .SetEase(Ease.OutCubic));
            }
        }

        OctopusCardDeal dealer = null;
        if (newCards.Count > 0)
        {
            bool repeat = _skipPanelAnimation && !_isTutorial;
            float entranceAt = _skipPanelAnimation ? 0f : Mathf.Max(0f, panelEntrySpeed - .32f);
            dealer = OctopusCardDeal.Insert(deal, (RectTransform)gridContainer, newCards,
                cardTargetWorldPositions, selectedJokerBar, entranceAt, repeat);
        }

        yield return deal.WaitForCompletion();
        if (dealer != null) Destroy(dealer.gameObject);

        // 9. KartlarÃ„Â± orijinal CardGridArea parent'larÃ„Â±na geri koy
        for (int i = 0; i < newCards.Count; i++)
        {
            if (newCards[i] == null) continue;
            newCards[i].transform.SetParent(cardOriginalParents[i], true);
            newCards[i].transform.SetSiblingIndex(cardSiblingIndices[i]);
        }

        // 10. Grid layoutlarÃ„Â± tekrar aÃƒÂ§
        foreach (Transform panel in activePanels)
        {
            Transform gridArea = panel.Find("CardGridArea");
            if (gridArea == null) gridArea = panel;
            GridLayoutGroup g = gridArea.GetComponent<GridLayoutGroup>();
            if (g != null) g.enabled = true;
        }

        MarkBoardReady();
    }

    private void MarkBoardReady()
    {
        _isDealingCards = false;
        _boardStartedAt = Time.time;
        if (_isTutorial) introTutorial.BoardReady(allCards);
    }

    public void CardClicked(Card clickedCard)
    {
        if (!CanAcceptInput || clickedCard == _firstCard) return;
        if (_isTutorial && !introTutorial.CanSelect(clickedCard)) return;

        clickedCard.isHalfOpen = false;
        clickedCard.OpenCard();
        GameFeedback.Play(GameFeedback.Sound.CardFlip);
        GameFeedback.Haptic(GameFeedback.HapticType.Selection);

        if (_firstCard == null)
        {
            _firstCard = clickedCard;
        }
        else
        {
            _secondCard = clickedCard;
            _isProcessing = true;
            StartCoroutine(CheckMatch());
        }
    }

    IEnumerator CheckMatch()
    {
        bool matched = IsAcceptedMatch;
        float acceptedAt = Time.time;
        int acceptedMultiplier = scoreMultiplier;
        bool inkApplies = !matched && _runBooster == BoosterKind.OctopusInk && _runMistakes < 2;
        yield return new WaitForSeconds(matched ? .34f : inkApplies ? 1.65f : 1f);
        if (!_isGameActive || _firstCard == null || _secondCard == null)
        {
            _firstCard = null;
            _secondCard = null;
            _isProcessing = false;
            yield break;
        }

        if (matched)
        {
            Card first = _firstCard;
            Card second = _secondCard;
            _firstCard = null;
            _secondCard = null;
            _isProcessing = false;
            ResolveMatch(first, second, automatic: false, acceptedAt: acceptedAt, acceptedMultiplier: acceptedMultiplier);
            yield break;
        }
        _firstCard.FlashMismatch();
        _secondCard.FlashMismatch();
        _firstCard.CloseCard();
        _secondCard.CloseCard();
        GameFeedback.Play(GameFeedback.Sound.Mismatch, volumeScale: 0.85f);
        GameFeedback.Haptic(GameFeedback.HapticType.Warning);

        if (_currentMode == "Competitive")
        {
            if (_jokerProtectionActive)
                _jokerProtectionActive = false;
            else
                currentScore = Mathf.Max(0, currentScore - 20);
            UpdateScoreText();
        }

        if (!_isTutorial)
        {
            _runMistakes++;
            PlayerPrefs.SetInt("CurrentMistakes", _runMistakes);
        }

        _firstCard = null;
        _secondCard = null;
        _isProcessing = false;
    }

    private void CountRewardMatch()
    {
        _runMatches++;
        if (_runBooster == BoosterKind.CoralClock && _runMatches <= 6) _timeLeft += 2f;
    }

    private void ResetCombo()
    {
        _comboStreak = 0;
        _comboRemaining = 0f;
        comboHud?.Display(_comboStreak, _comboRemaining, ComboWindow);
    }

    private void AdvanceCombo(float elapsed)
    {
        if (_comboRemaining <= 0f || elapsed <= 0f) return;

        _comboRemaining -= elapsed;
        if (_comboRemaining <= 0f)
            ResetCombo();
        else
            comboHud?.Display(_comboStreak, _comboRemaining, ComboWindow);
    }

    private int ContinueCombo(bool competitive)
    {
        _comboRemaining = ComboWindow;
        _comboStreak++;
        comboHud?.Display(_comboStreak, _comboRemaining, ComboWindow);
        if (_comboStreak == 5) AchievementManager.AddProgress("Ach_x5Combos");

        int steps = Mathf.Min(_comboStreak - 1, MaxComboBonusSteps);
        if (!competitive)
        {
            _comboGold += steps;
            _comboExperience += steps * 2;
        }
        return steps;
    }

    private void ResolveMatch(Card first, Card second, bool automatic, float? acceptedAt = null, int? acceptedMultiplier = null)
    {
        first.Match();
        second.Match();
        int matches = ++_currentMatches;
        bool lastPair = matches == _totalPairs;
        if (_isTutorial && !lastPair) introTutorial.PairMatched(matches);
        bool competitive = _currentMode == "Competitive";
        bool nextRound = lastPair && competitive;
        if (lastPair) _isFinishingBoard = true;

        int comboSteps = 0;
        if (!_isTutorial)
        {
            CountRewardMatch();
            comboSteps = ContinueCombo(competitive);
            if (!automatic) AchievementManager.AddProgress("Ach_CardMatches", 1);
        }
        if (comboSteps > 0)
        {
            GameFeedback.PlayCombo(comboSteps);
        }
        else
        {
            GameFeedback.Play(GameFeedback.Sound.Match);
            GameFeedback.Haptic(GameFeedback.HapticType.MediumImpact);
        }
        comboHud?.ShowGain(competitive ? 25 * comboSteps * (acceptedMultiplier ?? scoreMultiplier) : comboSteps);

        int points = competitive ? (100 + 25 * comboSteps) * (acceptedMultiplier ?? scoreMultiplier) + (lastPair ? 250 : 0) : 0;
        // Keep the earned score for timeout and leaderboard saves while the HUD waits for the cards.
        currentScore += points;
        scoreInTransit += points;
        float seconds = _boardStartedAt >= 0f ? (acceptedAt ?? Time.time) - _boardStartedAt : -1f;
        System.Action begin = nextRound ? () => CompleteBoard(seconds) : (System.Action)null;
        void Arrived()
        {
            if (points > 0)
            {
                scoreInTransit -= points;
                UpdateScoreText();
            }
            if (lastPair && !nextRound) CompleteBoard(seconds);
            else if (_isTutorial) introTutorial.PairCollected(matches);
        }

        if (pairCollector != null)
        {
            pairCollector.Collect(first, second, points, automatic, begin, Arrived);
        }
        else
        {
            begin?.Invoke();
            Arrived();
        }
    }

    private void CompleteBoard(float seconds)
    {
        if (!_isGameActive || _isDealingCards) return;
        if (_isTutorial)
        {
            _isGameActive = false;
            if (pairCollector != null) pairCollector.gameObject.SetActive(false);
            GameFeedback.Play(GameFeedback.Sound.GameWin, vibrate: true);
            introTutorial.FinishDemo();
            return;
        }

        AchievementManager.RecordCompletedBoard(_currentMode, _totalPairs * 2, seconds);
        completedBoards++;
        if (_currentMode != "Competitive")
            GameOver(true);
        else if (_timeLeft > 0f)
            StartGame(true);
        else
            GameOver(false);
    }

    void GameOver(bool isWin)
    {
        if (!_isGameActive) return;
        _isGameActive = false;
        if (pairCollector != null) pairCollector.gameObject.SetActive(false);
        if (comboHud != null) comboHud.gameObject.SetActive(false);
        scoreInTransit = 0;
        UpdateScoreText();
        ResumeGame();
        if (pauseView != null) pauseView.pauseButton.gameObject.SetActive(false);
        _doubleScoreTimeLeft = 0f;
        scoreMultiplier = 1;

        BoosterKind booster = _runBooster;
        bool doubledExperience = booster == BoosterKind.ExperienceBook;
        bool masteryBonus = booster == BoosterKind.MasteryMedal && isWin && _runMistakes == 0;
        _runBooster = BoosterKind.None;

        int expGained = ((isWin ? 50 : 10) + _comboExperience) * (doubledExperience ? 2 : 1) + (masteryBonus ? 60 : 0);
        PlayerProgress.AddExperience(expGained);
        
        AchievementManager.RecordCompletedGame(_currentMode, _currentCategory, isWin, _usedJoker, _runMistakes);

        bool competitive = _currentMode == "Competitive";
        bool newRecord = competitive && currentScore > CompetitiveScores.ReadBest(
            TrEnMemoryGame.Auth.AuthManager.Instance.LoggedInEmail, _runCardCount);
        if (competitive)
        {
            CompetitiveScores.Record(_runCardCount, currentScore);
            if (!_usedJoker)
                TrEnMemoryGame.Auth.PlayGamesServices.QueueScore(onlineRunAccount, _runCardCount, currentScore);
        }

        bool doubledGold = _runMatches > 0 && booster == BoosterKind.GoldPearl;
        int bonusGold = 0;
        if (booster == BoosterKind.VictoryChest && isWin) bonusGold = 6;
        if (booster == BoosterKind.MatchPouch) bonusGold = Mathf.Min(_runMatches, 12);
        int comboGold = _comboGold * (doubledGold ? 2 : 1);
        int streakGold = _isTutorial ? 0 : DailyStreak.Complete(DailyStreak.Today, _runMatches);
        int reward = GameGoldReward.Award(_runMatches, isWin, doubledGold, bonusGold + comboGold + streakGold);
        GameFeedback.Play(isWin || newRecord ? GameFeedback.Sound.GameWin : competitive ? GameFeedback.Sound.Match : GameFeedback.Sound.Lose, vibrate: reward > 0);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            if (_currentMode == "Competitive")
            {
                var restart = gameOverPanel.transform.Find("PopupCard/RestartButton/Label")?.GetComponent<TextMeshProUGUI>();
                if (restart != null) restart.text = PearlWallet.CanEnterCompetitive
                    ? $"TEKRAR · {PearlWallet.CompetitiveEntryCost} İNCİ" : "İNCİ AL";
            }

            if (gameSummary != null)
            {
                gameSummary.gameObject.SetActive(true);
                int? score = _currentMode == "Competitive" ? currentScore : (int?)null;
                gameSummary.Show(_runMatches, expGained, reward, score, _playedPairs, _wordLanguages, _wordFont, doubledExperience, doubledGold,
                    masteryBonus, bonusGold > 0, comboExperience: _comboExperience > 0, comboGold: comboGold > 0,
                    boards: completedBoards, newRecord: newRecord, streakGold: streakGold);
            }

            if (resultText != null)
            {
                resultText.text = newRecord ? "YENİ REKOR" : competitive ? "TUR TAMAMLANDI"
                    : isWin ? "OYUN TAMAMLANDI" : "SÜRE BİTTİ";
                if ((isWin || newRecord) && !GameFeedback.ReducedMotion)
                {
                    resultText.rectTransform.DOPunchScale(new Vector3(.13f, .13f, 0), .46f, 4, .5f)
                        .SetUpdate(true).SetLink(resultText.gameObject);
                }
            }
        }
    }

    public void RestartGame()
    {
        if (sceneTransitionInProgress) return;
        if (_currentMode == "Competitive" && !PearlWallet.CanEnterCompetitive)
        {
            ReturnToPearlStore();
            return;
        }

        sceneTransitionInProgress = true;
        ResumeGame();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ReturnToPearlStore()
    {
        MainMenuUIManager.RequestPearlStore();
        ReturnToMainMenu();
    }

    public void ReturnToMainMenu()
    {
        if (sceneTransitionInProgress) return;
        sceneTransitionInProgress = true;
        ResumeGame();
        SceneManager.LoadScene("MenuScene");
    }

    public void ToggleJokerMenu()
    {
        if (_isDealingCards) return; // Kart dağıtılırken joker menüsü açılamaz
        _isJokerMenuOpen = !_isJokerMenuOpen;
        jokerListPanel.SetActive(_isJokerMenuOpen);
        if (_isJokerMenuOpen) UpdateJokerBadges();
    }

    public void UpdateJokerBadges()
    {
        if (jokerBadgeTexts.Length >= 7)
        {
            jokerBadgeTexts[0].text = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_ExtraTime"), 0).ToString();
            jokerBadgeTexts[1].text = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_Memory"), 0).ToString();
            jokerBadgeTexts[2].text = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_Hint"), 0).ToString();
            jokerBadgeTexts[3].text = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_AI"), 0).ToString();
            jokerBadgeTexts[4].text = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_HalfOpen"), 0).ToString();
            jokerBadgeTexts[5].text = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_DoubleScore"), 0).ToString();
            jokerBadgeTexts[6].text = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_Risk"), 0).ToString();
        }
    }

    internal static bool IsJokerAllowedInMode(string jokerKey, string mode)
    {
        switch (jokerKey)
        {
            case "Joker_ExtraTime":
                return mode == "TimeAttack" || mode == "Competitive";
            case "Joker_DoubleScore":
            case "Joker_Koruma":
                return mode == "Competitive";
            default:
                return true;
        }
    }

    private bool TryConsumeJoker(string jokerKey)
    {
        if (_isTutorial || !CanAcceptInput || !IsJokerAllowedInMode(jokerKey, _currentMode)) return false;

        string inventoryKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(jokerKey);
        int count = PlayerPrefs.GetInt(inventoryKey, 0);
        if (count <= 0) return false;

        PlayerPrefs.SetInt(inventoryKey, count - 1);
        _usedJoker = true;
        PlayerPrefs.Save();
        RefreshSelectedJokerBadges();
        GameFeedback.Play(GameFeedback.Sound.Activate);
        GameFeedback.Haptic(GameFeedback.HapticType.Success);
        return true;
    }

    private bool IsClosedJokerTarget(Card card)
    {
        return card != _firstCard && card.cardButton.interactable && card.cardBack.activeSelf;
    }

    public void UseJoker_ExtraTime()
    {
        if (TryConsumeJoker("Joker_ExtraTime")) _timeLeft += 15f;
    }

    public void UseJoker_Memory()
    {
        if (!CanAcceptInput) return;
        var hiddenCards = allCards.FindAll(IsClosedJokerTarget);
        if (hiddenCards.Count == 0) return;
        bool accepted = _isTutorial ? introTutorial.TryUseMemoryJoker() : TryConsumeJoker("Joker_Memory");
        if (_isTutorial && accepted)
        {
            GameFeedback.Play(GameFeedback.Sound.Activate);
            GameFeedback.Haptic(GameFeedback.HapticType.Success);
        }
        if (accepted) StartCoroutine(PreviewCards(hiddenCards, 2.5f));
    }

    private IEnumerator PreviewCards(List<Card> hiddenCards, float duration)
    {
        _isMemoryPreview = true;
        foreach (Card card in hiddenCards) card.OpenCard();

        if (_isTutorial)
        {
            yield return new WaitForSeconds(0.3f);
            introTutorial.ExplainPreview();
            yield return new WaitWhile(() => introTutorial.IsExaminingCards);
        }
        else
        {
            yield return new WaitForSeconds(duration);
        }

        foreach (Card card in hiddenCards) card.CloseCard();
        yield return new WaitForSeconds(0.3f);
        if (_isTutorial) introTutorial.ShowFreePlay(_currentMatches);
        _isMemoryPreview = false;
    }

    public void UseJoker_Hint()
    {
        if (!CanAcceptInput || _hintedCard != null) return;
        if (_firstCard == null)
        {
            comboHud?.ShowNotice("ÖNCE BİR KART AÇ");
            GameFeedback.Play(GameFeedback.Sound.Denied, volumeScale: .6f);
            return;
        }

        Card matchCard = allCards.Find(card => card != _firstCard && card.cardButton.interactable &&
            card.GetID() == _firstCard.GetID());
        if (matchCard != null && TryConsumeJoker("Joker_Hint"))
            StartCoroutine(HintJokerRoutine(matchCard));
    }

    private IEnumerator HintJokerRoutine(Card matchCard)
    {
        _hintedCard = matchCard;
        Vector3 initialScale = matchCard.transform.localScale;
        matchCard.transform.localScale = initialScale * 1.15f;
        yield return new WaitForSeconds(1.5f);
        matchCard.transform.localScale = initialScale;
        _hintedCard = null;
    }

    public void UseJoker_AI()
    {
        if (!CanAcceptInput || !TryFindAutomaticPair(out Card first, out Card second)) return;
        bool accepted = _isTutorial ? introTutorial.TryUseAiJoker() : TryConsumeJoker("Joker_AI");
        if (_isTutorial && accepted)
        {
            GameFeedback.Play(GameFeedback.Sound.Activate);
            GameFeedback.Haptic(GameFeedback.HapticType.Success);
        }
        if (accepted) ApplyAutomaticMatch(first, second);
    }

    private bool TryFindAutomaticPair(out Card first, out Card second, Card excludedPair = null)
    {
        first = allCards.Find(card => card.cardButton.interactable &&
            (excludedPair == null || card.GetID() != excludedPair.GetID()));
        Card candidate = first;
        second = candidate == null ? null : allCards.Find(card => card != candidate &&
            card.GetID() == candidate.GetID() && card.cardButton.interactable);
        return second != null;
    }

    private void ApplyAutomaticMatch(Card first, Card second)
    {
        if (_firstCard == first || _firstCard == second) _firstCard = null;
        ResolveMatch(first, second, automatic: true);
    }

    public void UseJoker_HalfOpen()
    {
        if (!CanAcceptInput) return;
        var closedCards = allCards.FindAll(IsClosedJokerTarget);
        if (closedCards.Count < 2 || !TryConsumeJoker("Joker_HalfOpen")) return;

        int firstIndex = Random.Range(0, closedCards.Count);
        int secondIndex = Random.Range(0, closedCards.Count - 1);
        if (secondIndex >= firstIndex) secondIndex++;
        Card first = closedCards[firstIndex];
        Card second = closedCards[secondIndex];

        if (first.GetID() == second.GetID())
        {
            ApplyAutomaticMatch(first, second);
        }
        else
        {
            first.SetHalfOpen();
            second.SetHalfOpen();
        }
    }

    public void UseJoker_DoubleScore()
    {
        if (_doubleScoreTimeLeft > 0f || !TryConsumeJoker("Joker_DoubleScore")) return;
        scoreMultiplier = 2;
        _doubleScoreTimeLeft = DoubleScoreDuration;
    }

    public void UseJoker_Protection()
    {
        if (!_jokerProtectionActive && TryConsumeJoker("Joker_Koruma"))
            _jokerProtectionActive = true;
    }

    public void UseJoker_Risk()
    {
        if (!CanAcceptInput) return;
        if (Random.Range(0, 100) < 50)
        {
            if (!TryFindAutomaticPair(out Card first, out Card second)) return;
            bool hasSecondPair = TryFindAutomaticPair(out Card nextFirst, out Card nextSecond, first);
            if (!TryConsumeJoker("Joker_Risk")) return;

            ApplyAutomaticMatch(first, second);
            if (hasSecondPair && _isGameActive && !_isDealingCards)
                ApplyAutomaticMatch(nextFirst, nextSecond);
            return;
        }

        var activeCards = allCards.FindAll(card => card.cardButton.interactable);
        if (activeCards.Count < 2 || !TryConsumeJoker("Joker_Risk")) return;

        // Swap each remaining position with an earlier one so a shuffle always moves the cards.
        for (int i = activeCards.Count - 1; i > 0; i--)
        {
            Transform first = activeCards[i].transform;
            Transform second = activeCards[Random.Range(0, i)].transform;
            Transform firstParent = first.parent;
            Transform secondParent = second.parent;
            int firstIndex = first.GetSiblingIndex();
            int secondIndex = second.GetSiblingIndex();

            if (firstParent != secondParent)
            {
                first.SetParent(secondParent, false);
                second.SetParent(firstParent, false);
            }
            first.SetSiblingIndex(secondIndex);
            second.SetSiblingIndex(firstIndex);
        }
        Canvas.ForceUpdateCanvases();
    }
}
