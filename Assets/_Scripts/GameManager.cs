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
    [SerializeField] private GameSummaryView gameSummary;
    [SerializeField] private IntroTutorialView introTutorial;
    [SerializeField] private GamePauseView pauseView;
    [SerializeField] private TextMeshProUGUI boosterStatusLabel;

    private bool _isTutorial;
    private bool _pauseOpen;
    private bool _ownsTimeScale;
    private float _resumeTimeScale;
    private double? _competitiveBackgroundSince;
    private int _runCardCount;
    private BoosterKind _runBooster;
    private int _runMatches;
    private int _runMistakes;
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
    private bool _isMemoryPreview;
    private Card _hintedCard;
    private float _doubleScoreTimeLeft;
    private const float DoubleScoreDuration = 10f;
    private bool IsTimedMode => _currentMode == "TimeAttack" || _currentMode == "Competitive";
    private bool CanAcceptInput => _isGameActive && !_pauseOpen && !_isDealingCards && !_isProcessing && !_isMemoryPreview;
    private float _timeLeft = 60f;
    private bool _isGameActive = false;
    private bool _isDealingCards = false;
    private bool _skipPanelAnimation = false; // RekabetÃƒÂ§i modda tur geÃƒÂ§iÃ…Å¸lerinde paneller animasyon yapmaz

    [Header("Joker ArayÃƒÂ¼zÃƒÂ¼")]
    public GameObject jokerListPanel;
    private bool _isJokerMenuOpen = false;
    private bool _jokerProtectionActive;
    public TextMeshProUGUI[] jokerBadgeTexts;
    
    [Header("SeÃƒÂ§ili Jokerler (Alt Bar)")]
    public Transform selectedJokerBar; // Oyun sahnesinin altÃ„Â±nda 3 joker ikonu gÃƒÂ¶sterecek panel
    public Sprite[] jokerBarSprites;   // Inspector'dan atanacak joker gÃƒÂ¶rselleri (sÃ„Â±rayla: ExtraTime, Memory, Hint, AI, HalfOpen, DoubleScore, Risk)
    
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
        _isTutorial = entry == IntroTutorialView.Entry.Demo;
        _currentMode = introFlow ? "Classic" : PlayerPrefs.GetString("GameMode", "Classic");
        GameFeedback.UseGameMusic(_currentMode);
        if (introFlow && selectedJokerBar != null) selectedJokerBar.gameObject.SetActive(false);

        if (_currentMode == "TimeAttack")
        {
            _timeLeft = 60f; 
            timerText.gameObject.SetActive(true);
            ToggleScoreVisibility(false);
        }
        else if (_currentMode == "Competitive")
        {
            _timeLeft = 60f;
            timerText.gameObject.SetActive(true);

            currentScore = 0;
            ToggleScoreVisibility(true);
            UpdateScoreText();
        }
        else
        {
            timerText.gameObject.SetActive(false);
            ToggleScoreVisibility(false);
        }

        if (entry == IntroTutorialView.Entry.AccountChoice)
        {
            introTutorial.ShowAccountOffer();
            return;
        }
        if (_isTutorial)
        {
            introTutorial.Begin();
        }
        else
        {
            SetupSelectedJokerBar();
        }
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
        if (scoreText != null) scoreText.text = "" + currentScore;
    }

    private void SetupSelectedJokerBar()
    {
        if (selectedJokerBar == null) return;

        // Mevcut ÃƒÂ§ocuklarÃ„Â± temizle
        for (int i = selectedJokerBar.childCount - 1; i >= 0; i--)
            Destroy(selectedJokerBar.GetChild(i).gameObject);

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

        // Sprite dictionary
        var spriteMap = new Dictionary<string, Sprite>();
        if (jokerBarSprites != null)
        {
            for (int j = 0; j < _jokerBarKeys.Length && j < jokerBarSprites.Length; j++)
            {
                if (jokerBarSprites[j] != null)
                    spriteMap[_jokerBarKeys[j]] = jokerBarSprites[j];
            }
        }

        // HorizontalLayoutGroup Ã¢â‚¬â€ bar'Ã„Â±n kendisine ekle
        var hlg = selectedJokerBar.GetComponent<HorizontalLayoutGroup>();
        if (hlg == null) hlg = selectedJokerBar.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 30;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        for (int i = 0; i < 3; i++)
        {
            string jokerKey = PlayerPrefs.GetString("SelectedJoker_" + i, "");
            if (string.IsNullOrEmpty(jokerKey)) continue;
            if (!IsJokerAllowedInMode(jokerKey, _currentMode)) continue;
            if (!jokerMethods.TryGetValue(jokerKey, out var action)) continue;

            int jokerCount = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(jokerKey), 0);

            // === Ana buton: Joker gÃƒÂ¶rseli doÃ„Å¸rudan butonun Image'i olacak ===
            GameObject btnObj = new GameObject("SelJoker_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(selectedJokerBar, false);

            var btnRt = btnObj.GetComponent<RectTransform>();
            btnRt.sizeDelta = new Vector2(170, 170);

            var btnImg = btnObj.GetComponent<Image>();
            // Joker sprite'Ã„Â± doÃ„Å¸rudan butonun gÃƒÂ¶rseli olsun
            if (spriteMap.ContainsKey(jokerKey))
            {
                btnImg.sprite = spriteMap[jokerKey];
                btnImg.preserveAspect = true;
                btnImg.color = Color.white;
            }

            // Badge (kalan adet) Ã¢â‚¬â€ saÃ„Å¸ alt kÃƒÂ¶Ã…Å¸e
            GameObject badgeObj = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            badgeObj.transform.SetParent(btnObj.transform, false);
            var badgeRt = badgeObj.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.65f, 0f);
            badgeRt.anchorMax = new Vector2(1f, 0.35f);
            badgeRt.offsetMin = Vector2.zero;
            badgeRt.offsetMax = Vector2.zero;
            var badgeImg = badgeObj.GetComponent<Image>();
            badgeImg.color = new Color(0.9f, 0.15f, 0.15f, 1f);

            GameObject badgeTxtObj = new GameObject("BadgeText", typeof(RectTransform));
            badgeTxtObj.transform.SetParent(badgeObj.transform, false);
            var badgeTxtRt = badgeTxtObj.GetComponent<RectTransform>();
            badgeTxtRt.anchorMin = Vector2.zero;
            badgeTxtRt.anchorMax = Vector2.one;
            badgeTxtRt.offsetMin = Vector2.zero;
            badgeTxtRt.offsetMax = Vector2.zero;
            var badgeTxt = badgeTxtObj.AddComponent<TextMeshProUGUI>();
            badgeTxt.text = jokerCount.ToString();
            badgeTxt.fontSize = 22;
            badgeTxt.fontStyle = FontStyles.Bold;
            badgeTxt.alignment = TextAlignmentOptions.Center;
            badgeTxt.color = Color.white;

            // Butona tÃ„Â±klama olayÃ„Â±
            var btn = btnObj.GetComponent<Button>();
            btn.targetGraphic = btnImg;
            btn.onClick.AddListener(() => action());
            UiButtonSound.Attach(btn);
        }
    }

    /// <summary>
    /// SeÃƒÂ§ili joker bar'daki badge (adet) yazÃ„Â±larÃ„Â±nÃ„Â± gÃƒÂ¼nceller.
    /// </summary>
    private void RefreshSelectedJokerBadges()
    {
        if (selectedJokerBar == null) return;
        for (int i = 0; i < selectedJokerBar.childCount; i++)
        {
            var child = selectedJokerBar.GetChild(i);
            // SelJoker_0, SelJoker_1, SelJoker_2
            if (!child.name.StartsWith("SelJoker_")) continue;
            int idx;
            if (!int.TryParse(child.name.Replace("SelJoker_", ""), out idx)) continue;

            string jokerKey = PlayerPrefs.GetString("SelectedJoker_" + idx, "");
            if (string.IsNullOrEmpty(jokerKey)) continue;

            int count = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(jokerKey), 0);
            var badge = child.Find("Badge");
            if (badge != null)
            {
                var txt = badge.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null) txt.text = count.ToString();
            }
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_pauseOpen) ResumeGame();
            else PauseGame();
        }

        if (Input.GetKeyDown(KeyCode.J))
        {
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_ExtraTime"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_Memory"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_Hint"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_AI"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_HalfOpen"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_DoubleScore"), 5);
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_Risk"), 5);
            PlayerPrefs.Save();

            if (_isJokerMenuOpen) UpdateJokerBadges();
            Debug.Log("HÃ„Â°LE AKTÃ„Â°F: TÃƒÂ¼m jokerlerden 5'er adet eklendi!");
        }

        if (IsTimedMode && _isGameActive && !_isDealingCards && !_competitiveBackgroundSince.HasValue)
        {
            if (_doubleScoreTimeLeft > 0f)
            {
                _doubleScoreTimeLeft = Mathf.Max(0f, _doubleScoreTimeLeft - Time.deltaTime);
                if (_doubleScoreTimeLeft == 0f) scoreMultiplier = 1;
            }

            int previousSeconds = Mathf.RoundToInt(_timeLeft);
            _timeLeft -= Time.deltaTime;
            int seconds = Mathf.RoundToInt(_timeLeft);
            timerText.text = _timeLeft.ToString("F0");
            if (seconds != previousSeconds && seconds > 0 && seconds <= 5)
                GameFeedback.Play(GameFeedback.Sound.TimerTick, volumeScale: 0.72f);

            if (_timeLeft <= 0)
            {
                GameOver(false);
            }
        }
    }

    public void PauseGame()
    {
        if (!_isGameActive || _isTutorial || _pauseOpen || pauseView == null) return;

        _pauseOpen = true;
        bool competitive = _currentMode == "Competitive";
        if (!competitive)
        {
            _resumeTimeScale = Time.timeScale;
            _ownsTimeScale = true;
            Time.timeScale = 0f;
        }
        pauseView.Show(competitive);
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
        if (!_isGameActive || _isTutorial) return;

        if (paused)
        {
            if (_currentMode == "Competitive" && !_competitiveBackgroundSince.HasValue)
                _competitiveBackgroundSince = Time.realtimeSinceStartupAsDouble;
            PauseGame();
        }
        else if (_competitiveBackgroundSince.HasValue)
        {
            _timeLeft -= (float)(Time.realtimeSinceStartupAsDouble - _competitiveBackgroundSince.Value);
            _competitiveBackgroundSince = null;
            if (_timeLeft <= 0f) GameOver(false);
        }
    }

    void StartGame(bool isNewRound = false)
    {
        StopAllCoroutines();
        _skipPanelAnimation = isNewRound || _isTutorial;

        _isGameActive = true;
        _isDealingCards = false;
        _currentMatches = 0;
        _firstCard = null;
        _secondCard = null;
        _isProcessing = false;
        _isMemoryPreview = false;
        _hintedCard = null;
        if (!_isTutorial) PlayerPrefs.SetInt("CurrentCombo", 0);

        _boardStartedAt = -1f;
        if (!isNewRound)
        {
            _usedJoker = false;
            _runMatches = 0;
            _runMistakes = 0;
            _playedPairs.Clear();
            _runBooster = _isTutorial ? BoosterKind.None : BoosterInventory.ActiveForGame(_currentMode);
            if (_runBooster == BoosterKind.OxygenTank) _timeLeft += 20f;
            if (!_isTutorial) PlayerPrefs.SetInt("CurrentMistakes", 0);
            _doubleScoreTimeLeft = 0f;
            scoreMultiplier = 1;
        }
        _currentCategory = PlayerPrefs.GetString("SelectedCategory", "Karisik");
        string selectedLevel = PlayerPrefs.GetString("SelectedLanguage", "A1");
        List<LevelData.WordPair> activePairs;
        if (_isTutorial)
        {
            activePairs = new List<LevelData.WordPair>
            {
                new LevelData.WordPair { turkishWord = "Kedi", englishWord = "Cat" },
                new LevelData.WordPair { turkishWord = "Elma", englishWord = "Apple" },
                new LevelData.WordPair { turkishWord = "Kitap", englishWord = "Book" },
            };
        }
        else
        {
            activePairs = WordDeckCatalog.Load(_currentCategory, selectedLevel);
            if (activePairs.Count == 0) activePairs = WordDeckCatalog.Load("Karisik", selectedLevel);
            if (activePairs.Count == 0 && selectedLevel == "A1" && levelData != null && levelData.wordPairs != null)
                activePairs = new List<LevelData.WordPair>(levelData.wordPairs);

            for (int i = 0; i < activePairs.Count; i++)
            {
                int randomIndex = Random.Range(i, activePairs.Count);
                (activePairs[i], activePairs[randomIndex]) = (activePairs[randomIndex], activePairs[i]);
            }
        }

        if (!isNewRound)
        {
            _runCardCount = _isTutorial ? 6 :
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

        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        // 1. Arka planÃ„Â± karartacak / bulanÃ„Â±k hissi verecek Overlay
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

        // Desteyi oluÃ…Å¸tur
        var deck = new List<CardData>();
        for (int i = 0; i < _totalPairs; i++)
        {
            var pair = activePairs[i];
            if (!_isTutorial && !_playedPairs.Exists(played =>
                played.turkishWord == pair.turkishWord && played.englishWord == pair.englishWord))
            {
                _playedPairs.Add(pair);
            }
            deck.Add(new CardData { id = deck.Count, word = pair.turkishWord, matchId = i });
            deck.Add(new CardData { id = deck.Count, word = pair.englishWord, matchId = i });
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

        if (_isTutorial)           { columns = 3; rows = 2; }
        else if (totalCards == 20)      { columns = 5; rows = 4; }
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
            newCardScript.Setup(deck[i].matchId, deck[i].word, this);
            allCards.Add(newCardScript);
            
            CanvasGroup cg = newCardScript.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 0f;
        }

        AdjustGridSize(deck.Count);
        UpdateBoosterBadge();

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

        // 4. Sanal deste oluÃ…Å¸tur (kartlarÃ„Â±n ÃƒÂ§Ã„Â±kÃ„Â±Ã…Å¸ noktasÃ„Â±)
        RectTransform gridRT = gridContainer.GetComponent<RectTransform>();
        Vector3 deckLocalPos = new Vector3(0, gridRT.rect.height / 2f + 80f, 0f);

        GameObject virtualDeck = new GameObject("VirtualDeck", typeof(RectTransform), typeof(Image));
        virtualDeck.transform.SetParent(gridContainer, false);
        virtualDeck.transform.SetAsFirstSibling();
        
        RectTransform deckRect = virtualDeck.GetComponent<RectTransform>();
        deckRect.localPosition = deckLocalPos;

        if (newCards.Count > 0 && newCards[0] != null)
        {
            RectTransform firstCardRT = newCards[0].GetComponent<RectTransform>();
            deckRect.sizeDelta = firstCardRT.rect.size;
            deckRect.pivot = firstCardRT.pivot;
        }

        Image deckImg = virtualDeck.GetComponent<Image>();
        deckImg.raycastTarget = false;
        if (cardPrefab != null)
        {
            Card cardComp = cardPrefab.GetComponent<Card>();
            if (cardComp != null && cardComp.cardBack != null)
            {
                Image bgImg = cardComp.cardBack.GetComponent<Image>();
                if (bgImg != null) 
                {
                    deckImg.sprite = bgImg.sprite;
                    deckImg.color = bgImg.color;
                    deckImg.type = bgImg.type;
                }
            }
        }

        // 5. KartlarÃ„Â± gridlerden ÃƒÂ§Ã„Â±karÃ„Â±p desteye koy (paneller boÃ…Å¸ gÃƒÂ¶rÃƒÂ¼nsÃƒÂ¼n)
        for (int i = 0; i < newCards.Count; i++)
        {
            if (newCards[i] == null) continue;
            newCards[i].transform.SetParent(gridContainer, true);
            newCards[i].transform.position = virtualDeck.transform.position;
            newCards[i].transform.SetAsLastSibling();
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

        float cardsStart = _skipPanelAnimation ? 0f : panelEntrySpeed + 0.08f;
        if (newCards.Count > 0)
            deal.InsertCallback(cardsStart, () => GameFeedback.Play(GameFeedback.Sound.CardDeal, volumeScale: .82f));

        const float cardTravel = 0.9f;
        // Launch the next card while the previous card is still in flight.
        float cardStagger = _skipPanelAnimation ? 0.025f : 0.045f;
        for (int i = 0; i < newCards.Count; i++)
        {
            Card card = newCards[i];
            float launchAt = cardsStart + i * cardStagger;
            deal.InsertCallback(launchAt, () =>
            {
                card.transform.SetAsLastSibling();
                if (card.TryGetComponent<CanvasGroup>(out var group)) group.alpha = 1f;
            });
            deal.Insert(launchAt, card.transform.DOMove(cardTargetWorldPositions[i], cardTravel)
                .SetEase(Ease.OutCubic));
        }

        yield return deal.WaitForCompletion();

        // 8. Temizlik: sanal desteyi kaldÃ„Â±r
        virtualDeck.SetActive(false);
        Destroy(virtualDeck);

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

        _isDealingCards = false;
        _boardStartedAt = Time.time;
        if (_isTutorial) introTutorial.UpdateStep(0, allCards);
    }

    private void UpdateBoosterBadge()
    {
        if (boosterStatusLabel == null) return;
        boosterStatusLabel.text = BoosterInventory.GetProduct(_runBooster)?.Name ?? "";
        boosterStatusLabel.transform.parent.gameObject.SetActive(_runBooster != BoosterKind.None);
    }

    public void CardClicked(Card clickedCard)
    {
        if (!CanAcceptInput || clickedCard == _firstCard) return;
        if (_isTutorial && !introTutorial.CanSelect(clickedCard)) return;

        clickedCard.isHalfOpen = false;
        clickedCard.OpenCard();
        GameFeedback.Play(GameFeedback.Sound.CardFlip);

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
        bool inkApplies = _runBooster == BoosterKind.OctopusInk && _runMistakes < 2 &&
            _firstCard.GetID() != _secondCard.GetID();
        yield return new WaitForSeconds(inkApplies ? 1.65f : 1f);
        if (!_isGameActive || _firstCard == null || _secondCard == null)
        {
            _firstCard = null;
            _secondCard = null;
            _isProcessing = false;
            yield break;
        }

        if (_firstCard.GetID() == _secondCard.GetID())
        {
            _firstCard.Match();
            _secondCard.Match();
            GameFeedback.Play(GameFeedback.Sound.Match, vibrate: true);
            _currentMatches++;
            if (_isTutorial)
            {
                if (_currentMatches == _totalPairs) CompleteBoard();
                else introTutorial.UpdateStep(_currentMatches, allCards);
                _firstCard = null;
                _secondCard = null;
                _isProcessing = false;
                yield break;
            }

            CountRewardMatch();
            AchievementManager.AddProgress("Ach_CardMatches", 1);

            if (_currentMode == "Competitive")
            {
                currentScore += (100 * scoreMultiplier); 
                UpdateScoreText();
            }

            int currentCombo = PlayerPrefs.GetInt("CurrentCombo", 0) + 1;
            PlayerPrefs.SetInt("CurrentCombo", currentCombo);
            if (currentCombo == 5)
            {
                TrEnMemoryGame.UI.AchievementManager.AddProgress("Ach_x5Combos");
            }

            if (_currentMatches == _totalPairs) CompleteBoard();
        }
        else
        {
            _firstCard.CloseCard();
            _secondCard.CloseCard();
            GameFeedback.Play(GameFeedback.Sound.Mismatch, volumeScale: 0.8f);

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
                bool keepCombo = _runBooster == BoosterKind.TidalShield && _runMistakes == 1;
                if (!keepCombo) PlayerPrefs.SetInt("CurrentCombo", 0);
                PlayerPrefs.SetInt("CurrentMistakes", _runMistakes);
            }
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

    private void CompleteBoard()
    {
        if (!_isGameActive || _isDealingCards) return;
        if (_isTutorial)
        {
            _isGameActive = false;
            GameFeedback.Play(GameFeedback.Sound.Win, vibrate: true);
            introTutorial.FinishDemo();
            return;
        }

        float seconds = _boardStartedAt >= 0f ? Time.time - _boardStartedAt : -1f;
        AchievementManager.RecordCompletedBoard(_currentMode, _totalPairs * 2, seconds);
        if (_currentMode == "Competitive")
        {
            currentScore += 250;
            UpdateScoreText();
            GameFeedback.Play(GameFeedback.Sound.GoldReward, volumeScale: 0.85f);
            StartGame(true);
        }
        else
        {
            GameOver(true);
        }
    }

    void GameOver(bool isWin)
    {
        if (!_isGameActive) return;
        _isGameActive = false;
        ResumeGame();
        _competitiveBackgroundSince = null;
        if (pauseView != null) pauseView.pauseButton.gameObject.SetActive(false);
        _doubleScoreTimeLeft = 0f;
        scoreMultiplier = 1;

        BoosterKind booster = _runBooster;
        bool doubledExperience = booster == BoosterKind.ExperienceBook;
        bool masteryBonus = booster == BoosterKind.MasteryMedal && isWin && _runMistakes == 0;
        _runBooster = BoosterKind.None;
        UpdateBoosterBadge();

        int expGained = (isWin ? 50 : 10) * (doubledExperience ? 2 : 1) + (masteryBonus ? 60 : 0);
        int currentExp = PlayerPrefs.GetInt("PlayerExp", 0);
        int currentLevel = PlayerPrefs.GetInt("PlayerLevel", 1);
        
        currentExp += expGained;
        int neededExp = currentLevel * 100;
        
        while (currentExp >= neededExp)
        {
            currentExp -= neededExp;
            currentLevel++;
            neededExp = currentLevel * 100;
        }
        
        PlayerPrefs.SetInt("PlayerExp", currentExp);
        PlayerPrefs.SetInt("PlayerLevel", currentLevel);
        PlayerPrefs.Save();
        
        AchievementManager.RecordCompletedGame(_currentMode, _currentCategory, isWin, _usedJoker, _runMistakes);

        if (_currentMode == "Competitive") CompetitiveScores.Record(_runCardCount, currentScore);

        bool doubledGold = _runMatches > 0 && booster == BoosterKind.GoldPearl;
        int bonusGold = 0;
        if (booster == BoosterKind.VictoryChest && isWin) bonusGold = 6;
        if (booster == BoosterKind.MatchPouch) bonusGold = Mathf.Min(_runMatches, 12);
        int reward = GameGoldReward.Award(_runMatches, isWin, doubledGold, bonusGold);
        GameFeedback.Play(isWin ? GameFeedback.Sound.Win : GameFeedback.Sound.Lose, vibrate: reward > 0);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            if (gameSummary != null)
            {
                gameSummary.gameObject.SetActive(true);
                int? score = _currentMode == "Competitive" ? currentScore : (int?)null;
                gameSummary.Show(_runMatches, expGained, reward, score, _playedPairs, doubledExperience, doubledGold, masteryBonus, bonusGold > 0);
            }

            if (resultText != null)
            {
                resultText.text = isWin ? "OYUN TAMAMLANDI" : "SÜRE BİTTİ";
            }
        }
    }

    public void RestartGame()
    {
        ResumeGame();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        ResumeGame();
        SceneManager.LoadScene("MenuScene");
    }

    public void ToggleJokerMenu()
    {
        if (_isDealingCards) return; // Kart daÃ„Å¸Ã„Â±tÃ„Â±lÃ„Â±rken joker menÃƒÂ¼sÃƒÂ¼ aÃƒÂ§Ã„Â±lamaz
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
        GameFeedback.Play(GameFeedback.Sound.Activate, volumeScale: 0.76f);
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
        if (hiddenCards.Count > 0 && TryConsumeJoker("Joker_Memory"))
            StartCoroutine(PreviewCards(hiddenCards, 2.5f));
    }

    private IEnumerator PreviewCards(List<Card> hiddenCards, float duration)
    {
        _isMemoryPreview = true;
        foreach (Card card in hiddenCards) card.OpenCard();

        yield return new WaitForSeconds(duration);
        foreach (Card card in hiddenCards) card.CloseCard();

        yield return new WaitForSeconds(0.3f);
        _isMemoryPreview = false;
    }

    public void UseJoker_Hint()
    {
        if (!CanAcceptInput || _firstCard == null || _hintedCard != null) return;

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
        if (!CanAcceptInput) return;
        if (TryFindAutomaticPair(out Card first, out Card second) && TryConsumeJoker("Joker_AI"))
            ApplyAutomaticMatch(first, second);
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
        first.Match();
        second.Match();
        GameFeedback.Play(GameFeedback.Sound.Match, vibrate: true);
        _currentMatches++;
        CountRewardMatch();

        if (_currentMode == "Competitive")
        {
            currentScore += 100 * scoreMultiplier;
            UpdateScoreText();
        }

        if (_currentMatches == _totalPairs) CompleteBoard();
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
