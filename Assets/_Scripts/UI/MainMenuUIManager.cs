using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;
using System.Collections.Generic;

namespace TrEnMemoryGame.UI
{
    public class MainMenuUIManager : MonoBehaviour
    {
        private static bool _showLoadingScreen = true;
        private static bool _openPearlStore;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLoadingScreen()
        {
            _showLoadingScreen = true;
            _openPearlStore = false;
        }

        internal static void RequestPearlStore() => _openPearlStore = true;

        public static void RequestLoadingScreen()
        {
            _showLoadingScreen = true;
        }
        [Header("Main Panels")]
        public GameObject mainMenuPanel;
        public GameObject storePanel;
        public GameObject leaderboardPanel;
        public GameObject achievementsPanel;
        public GameObject settingsPanel;
        
        [Header("Settings Panel")]
        public UnityEngine.UI.Button logoutButton;
        public TMPro.TextMeshProUGUI accountInfoText;

        [Header("Loading Screen")]
        public GameObject loadingScreenPanel;
        public UnityEngine.UI.Image loadingProgressBar;

        [Header("Popup Elements")]
        public GameObject modesPopupOverlay;
        public RectTransform modesPopupContainer;
        public Button mainPlayButton; // normalButon
        public Button closePopupButton; // XButon

        [Header("Mode Buttons")]
        public Button classicModeButton;
        public Button timeAttackModeButton;
        public Button competitiveModeButton;

        [Header("Game Setup Popup")]
        public GameObject gameSetupPopupOverlay;
        public RectTransform gameSetupPopupContainer;
        public Button closeGameSetupPopupButton;
        
        [Header("Game Setup - Language")]
        public Button[] languageButtons; // A1, A2, B1, B2, C1

        private int _selectedLanguageIndex = 0;

        [Header("Game Setup - Category")]
        public TMPro.TextMeshProUGUI setupCategoryText;
        public Button setupCategoryLeftButton;
        public Button setupCategoryRightButton;

        private int _selectedCategoryIndex = 0;

        [Header("Game Setup - Card Count")]
        public Button[] cardCountButtons; // 12, 16, 20
        private int[] _cardCounts = { 12, 16, 20 };
        private int _selectedCardCountIndex = 0;

        [Header("Game Setup - Start")]
        public Button startGameButton;
        [SerializeField] private TMPro.TextMeshProUGUI preparedBoosterLabel;
        [SerializeField] private TMPro.TextMeshProUGUI competitiveEntryHint;
        [SerializeField] private TMPro.TextMeshProUGUI setupLanguagePair;
        [SerializeField] private GamePreferencesView gamePreferences;
        private TMPro.TextMeshProUGUI startGameLabel;
        private string _selectedModeToStart = "Classic";
        private bool loadingGame;

        [Header("Category Selection (Old)")]
        public Button categoryButton;
        public TMPro.TextMeshProUGUI categoryButtonText;
        public GameObject categoryPopupOverlay;
        public RectTransform categoryPopupContainer;
        public Button closeCategoryPopupButton;
        public Button confirmCategoryButton;
        public CategoryScroller categoryScroller;

        [Header("User Bar & Gold")]
        public GameObject userBar;
        public TMPro.TextMeshProUGUI goldText;
        [SerializeField] private TMPro.TextMeshProUGUI pearlText;
        public TMPro.TextMeshProUGUI levelText;
        public TMPro.TextMeshProUGUI expText;
        [SerializeField] private PlayerProfileView profileView;
        private GameObject currentPanel;
        private GameObject profileReturnPanel;

        private readonly List<(string inventoryKey, TMPro.TextMeshProUGUI label)> storeJokerBadges =
            new List<(string inventoryKey, TMPro.TextMeshProUGUI label)>();
        private StoreProductInfo storeProductInfo;
        private TMPro.TextMeshProUGUI storePurchaseMessage;
        private Tween storePurchaseMessageTimeout;
        private Tween goldCountdown;
        private int displayedGold;
        private int displayedPearls;
        private Tween pearlCountdown;
        private PearlShopView pearlShop;

        [Header("Leaderboard (1-10)")]
        public TMPro.TextMeshProUGUI[] leaderboardNames; // size 10
        public TMPro.TextMeshProUGUI[] leaderboardScores; // size 10

        [Header("Leaderboard - YOU")]
        public GameObject youPanelContainer;
        public TMPro.TextMeshProUGUI youRankText;
        public TMPro.TextMeshProUGUI youScoreText;
        [SerializeField] private LeaderboardFilterBar leaderboardFilter;
        [SerializeField] private TMPro.TextMeshProUGUI legacyScoreText;
        private int leaderboardCardCount = 12;

        private void Start()
        {
            bool showLoading = _showLoadingScreen && loadingScreenPanel != null && loadingProgressBar != null;
            if (!showLoading && RedirectToIntro()) return;

            leaderboardCardCount = CompetitiveScores.NormalizeCardCount(PlayerPrefs.GetInt("SelectedCardCount", 12));

            // Initial states
            if (modesPopupOverlay != null) modesPopupOverlay.SetActive(false);
            ShowPanel(mainMenuPanel);

            if (loadingScreenPanel != null) loadingScreenPanel.SetActive(showLoading);
            if (showLoading) BeginLoadingScreen();

            // Button Listeners
            if (mainPlayButton != null)
                mainPlayButton.onClick.AddListener(OpenModesPopup);

            if (closePopupButton != null)
                closePopupButton.onClick.AddListener(CloseModesPopup);

            if (categoryButton != null)
                categoryButton.onClick.AddListener(OpenCategoryPopup);

            if (closeCategoryPopupButton != null)
                closeCategoryPopupButton.onClick.AddListener(CloseCategoryPopup);

            if (confirmCategoryButton != null)
                confirmCategoryButton.onClick.AddListener(ConfirmCategorySelection);

            if (classicModeButton != null)
                classicModeButton.onClick.AddListener(() => OnModeSelected("Classic"));
            if (timeAttackModeButton != null)
                timeAttackModeButton.onClick.AddListener(() => OnModeSelected("TimeAttack"));
            if (competitiveModeButton != null)
                competitiveModeButton.onClick.AddListener(() => OnModeSelected("Competitive"));

            // Game Setup Listeners
            if (closeGameSetupPopupButton != null)
                closeGameSetupPopupButton.onClick.AddListener(CloseGameSetupPopup);
                
            if (startGameButton != null)
            {
                startGameLabel = startGameButton.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (startGameLabel != null) startGameLabel.enableWordWrapping = false;
                startGameButton.onClick.AddListener(StartGameFromSetup);
            }

            if (setupCategoryLeftButton != null)
                setupCategoryLeftButton.onClick.AddListener(() => ChangeCategory(-1));
            if (setupCategoryRightButton != null)
                setupCategoryRightButton.onClick.AddListener(() => ChangeCategory(1));

            if (languageButtons != null)
            {
                for (int i = 0; i < languageButtons.Length; i++)
                {
                    int index = i;
                    if (languageButtons[i] != null)
                        languageButtons[i].onClick.AddListener(() => SelectLanguage(index));
                }
            }

            if (cardCountButtons != null)
            {
                for (int i = 0; i < cardCountButtons.Length; i++)
                {
                    int index = i;
                    if (cardCountButtons[i] != null)
                        cardCountButtons[i].onClick.AddListener(() => SelectCardCount(index));
                }
            }

            // Store Button Listeners
            SetupStoreButtons();

            if (categoryPopupOverlay != null) categoryPopupOverlay.SetActive(false);
            if (gameSetupPopupOverlay != null) gameSetupPopupOverlay.SetActive(false);
            
            _selectedCategoryIndex = Mathf.Max(0, WordDeckCatalog.CategoryIndex(PlayerPrefs.GetString("SelectedCategory")));
            _selectedLanguageIndex = Mathf.Max(0, System.Array.IndexOf(WordDeckCatalog.Levels, PlayerPrefs.GetString("SelectedLanguage")));
            if (categoryButtonText != null) categoryButtonText.text = WordDeckCatalog.Categories[_selectedCategoryIndex].Name;
            UpdateSetupUI();

            BoosterInventory.RefundRetiredRadar();
            UpdateUserBar();
            if (!showLoading) OpenRequestedPearlStore();
            if (goldText != null && GameGoldReward.TakeAnimationStart(out int previousGold))
            {
                SetDisplayedGold(previousGold);
                AnimateGoldBalance(increasing: true);
            }
        }

        private bool RedirectToIntro()
        {
            if (!IntroTutorialView.RedirectFromMenu()) return false;
            gameObject.SetActive(false);
            return true;
        }

        private void BeginLoadingScreen()
        {
            _showLoadingScreen = false;
            loadingScreenPanel.transform.SetAsLastSibling();
            if (userBar != null) userBar.SetActive(false);
            transform.Find("Panels/GoldPanel")?.gameObject.SetActive(false);
            transform.Find("Panels/AvatarPanel")?.gameObject.SetActive(false);

            var fill = loadingProgressBar.rectTransform;
            fill.anchorMax = new Vector2(0f, 1f);
            GameFeedback.Play(GameFeedback.Sound.LoadingWater, volumeScale: .64f);
            DOTween.To(() => fill.anchorMax, value => fill.anchorMax = value, new Vector2(1f, 1f), 2f)
                .SetEase(Ease.InOutSine).SetUpdate(true).SetLink(loadingProgressBar.gameObject).OnComplete(() =>
                {
                    loadingScreenPanel.SetActive(false);
                    if (RedirectToIntro()) return;
                    ShowPanel(mainMenuPanel);
                    OpenRequestedPearlStore();
                });
        }

        private void SetupStoreButtons()
        {
            Transform market = transform.Find("Panels/MarketPanel");
            if (market == null) return;

            Transform jBtns = market.Find("jokerbuttons");
            Transform jImgs = market.Find("jokerImage");
            if (jBtns != null) storeJokerButtons = jBtns.gameObject;
            if (jImgs != null) storeJokerImages = jImgs.gameObject;

            Transform storeNav = market.Find("StoreNavBar");
            if (storeNav != null)
            {
                storeNavBar = storeNav.gameObject;
                for (int i = 0; i < storeNav.childCount && i < 4; i++)
                {
                    Transform tab = storeNav.GetChild(i);
                    Button tabBtn = tab.GetComponent<Button>();
                    if (tabBtn != null)
                    {
                        tabBtn.onClick.RemoveAllListeners();
                        int tabIdx = i;
                        tabBtn.onClick.AddListener(() => SelectStoreTab(tabIdx));
                    }
                }
            }

            Transform bPanel = market.Find("storeBoosterPanel");
            if (bPanel != null) storeBoosterPanel = bPanel.gameObject;

            Transform cPanel = market.Find("storeChestPanel");
            if (cPanel != null) storeChestPanel = cPanel.gameObject;

            Transform pearlPanel = market.Find("storePearlPanel");
            if (pearlPanel != null)
            {
                storePearlPanel = pearlPanel.gameObject;
                pearlShop = pearlPanel.GetComponent<PearlShopView>();
                pearlShop?.Initialize(this);
            }

            var productInfo = market.Find("Store Product Details");
            if (productInfo != null) storeProductInfo = new StoreProductInfo(productInfo);
            storePurchaseMessage = market.Find("Store Purchase Feedback")?.GetComponent<TMPro.TextMeshProUGUI>();
            storeBoosterPanel?.GetComponentInChildren<BoosterShopView>(true)?.Initialize(this, storeProductInfo);
            storeChestPanel?.GetComponent<ChestShopView>()?.Initialize(this);
            SetupJokerStore();
        }

        public void BuyJoker(string jokerKey, int price)
        {
            ReportStorePurchase("Joker", TryBuyJoker("Joker_" + jokerKey, price));
        }

        private static bool TryBuyJoker(string jokerKey, int price)
        {
            string goldKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold");
            int balance = PlayerPrefs.GetInt(goldKey, 100);
            string stockKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(jokerKey);
            int stock = PlayerPrefs.GetInt(stockKey, 0);
            if (price <= 0 || balance < price || stock == int.MaxValue) return false;

            PlayerPrefs.SetInt(goldKey, balance - price);
            PlayerPrefs.SetInt(stockKey, stock + 1);
            AchievementManager.AddProgress("Ach_JokerBuys", 1);
            PlayerPrefs.Save();
            return true;
        }

        internal void ReportStorePurchase(string name, bool success)
        {
            if (success) ShowPurchaseFeedback();
            GameFeedback.Play(success ? GameFeedback.Sound.Purchase : GameFeedback.Sound.Denied);
            if (storePurchaseMessage == null) return;

            storePurchaseMessageTimeout?.Kill();
            storePurchaseMessage.text = success ? $"{name} stoğa eklendi." : "Yeterli altın yok.";
            storePurchaseMessageTimeout = DOVirtual.DelayedCall(2.2f, () => storePurchaseMessage.text = "")
                .SetLink(storePurchaseMessage.gameObject);
        }

        private void Update()
        {
            // Dev Cheat: Add 1000 Gold
            if (Input.GetKeyDown(KeyCode.G))
            {
                int currentGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100);
                PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), currentGold + 1000);
                PlayerPrefs.Save();
                UpdateUserBar();
                Debug.Log("Cheat: 1000 Gold Added!");
            }
        }

        private void SetupJokerStore()
        {
            var grid = storeJokerImages == null ? null : storeJokerImages.transform.Find("JokersGrid");
            if (grid == null) return;

            var products = new (string tile, string key, int price, string name, string description)[]
            {
                ("jokerEkstraZaman", "ExtraTime", 50, "Ekstra Zaman", "Sayaca 15 saniye ekler. Zamana Karşı ve Rekabetçi modlarında kullanılır."),
                ("jokerRisk", "Risk", 60, "Riskli Joker", "Yarı yarıya ihtimalle iki çift eşleştirir veya kalan kartların yerini karıştırır."),
                ("joker2xSkor", "DoubleScore", 80, "2× Skor", "Rekabetçi modda 10 saniye boyunca eşleşme puanını ikiye katlar."),
                ("jokerRastgeleAç", "HalfOpen", 120, "Yarı Aç", "İki rastgele kapalı kartı açık bırakır. Kartlar eşse çifti tamamlar."),
                ("jokerMemory", "Memory", 100, "Kısa Süreli Hafıza", "Kapalı kartların yüzünü yaklaşık 2,5 saniye gösterir."),
                ("jokerRadar", "Hint", 75, "Radar", "Önce bir kart aç. Joker, o kartın eşini 1,5 saniye boyunca vurgular."),
                ("jokerAi", "AI", 150, "Yapay Zekâ Yardımı", "Kalan çiftlerden birini otomatik olarak eşleştirir."),
                ("jokerkoruma", "Koruma", 90, "Koruma Kalkanı", "Rekabetçi modda bir sonraki yanlış eşleşmenin 20 puanlık cezasını engeller.")
            };

            foreach (var product in products)
            {
                var item = grid.Find("JokerItem_" + product.tile) as RectTransform;
                var icon = item?.Find("Icon")?.GetComponent<Button>();
                var price = item?.Find("Price")?.GetComponent<Button>();
                if (icon == null || price == null) continue;

                string inventoryKey = "Joker_" + product.key;
                icon.onClick.AddListener(() =>
                {
                    int stock = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(inventoryKey));
                    storeProductInfo?.Open(icon.image.sprite, product.name, product.description, stock);
                });
                price.onClick.AddListener(() => ReportStorePurchase(product.name, TryBuyJoker(inventoryKey, product.price)));
                var priceLabel = price.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (priceLabel != null) priceLabel.text = product.price + " ALTIN";
                var stockLabel = icon.transform.Find("Stock Count")?.GetComponent<TMPro.TextMeshProUGUI>();
                if (stockLabel != null) storeJokerBadges.Add((inventoryKey, stockLabel));
            }
            RefreshStoreJokerCounts();
        }

        private void RefreshStoreJokerCounts()
        {
            foreach (var badge in storeJokerBadges)
            {
                string key = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(badge.inventoryKey);
                badge.label.text = StoreProductInfo.FormatQuantity(PlayerPrefs.GetInt(key, 0));
            }
        }

        public void ShowPurchaseFeedback()
        {
            RefreshStoreJokerCounts();
            AnimateGoldBalance(increasing: false);
        }

        public void ShowAchievementRewardFeedback()
        {
            GameFeedback.Play(GameFeedback.Sound.GoldReward, vibrate: true);
            AnimateGoldBalance(increasing: true);
        }

        internal void ShowChestCharge(int afterCharge) => AnimateGoldTo(afterCharge, increasing: false);

        internal void ShowChestReward()
        {
            RefreshStoreJokerCounts();
            AnimateGoldBalance(increasing: true);
        }

        private void AnimateGoldBalance(bool increasing)
        {
            int balance = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100);
            AnimateGoldTo(balance, increasing);
        }

        private void AnimateGoldTo(int balance, bool increasing)
        {
            if (goldText == null) return;
            goldCountdown?.Kill();
            bool movingInExpectedDirection = increasing ? balance > displayedGold : balance < displayedGold;
            if (!movingInExpectedDirection || !goldText.isActiveAndEnabled)
            {
                SetDisplayedGold(balance);
                return;
            }

            goldCountdown = DOTween.To(() => displayedGold, SetDisplayedGold, balance, increasing ? 0.55f : 0.4f)
                .SetEase(Ease.OutQuad).SetUpdate(true).OnKill(() => goldCountdown = null);
        }

        private void SetDisplayedGold(int value)
        {
            displayedGold = value;
            if (goldText != null) goldText.text = value.ToString();
        }

        internal void ShowPearlPurchase()
        {
            AnimateGoldBalance(increasing: false);
            pearlCountdown?.Kill();
            pearlCountdown = DOTween.To(() => displayedPearls, SetDisplayedPearls, PearlWallet.Balance, .52f)
                .SetEase(Ease.OutQuad).SetUpdate(true).OnKill(() => pearlCountdown = null);
        }

        private void SetDisplayedPearls(int value)
        {
            displayedPearls = value;
            if (pearlText != null) pearlText.text = value.ToString();
        }

        private void OnDestroy()
        {
            goldCountdown?.Kill();
            pearlCountdown?.Kill();
        }

        public void UpdateUserBar()
        {
            if (goldText != null)
            {
                int currentGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100); // Default 100 gold
                goldCountdown?.Kill();
                SetDisplayedGold(currentGold);
            }

            pearlCountdown?.Kill();
            SetDisplayedPearls(PearlWallet.Balance);

            if (levelText != null || expText != null)
            {
                var progress = PlayerProfileView.ReadProgress();
                if (levelText != null) levelText.text = progress.Level.ToString();
                if (expText != null) expText.text = $"{progress.Experience}/{progress.Required}";
            }

            profileView?.RefreshMenu();
        }

        public void SetLeaderboardCardCount(int cardCount)
        {
            int next = CompetitiveScores.NormalizeCardCount(cardCount);
            if (leaderboardCardCount != next)
            {
                leaderboardCardCount = next;
                leaderboardFilter?.Select(next, animate: true);
            }
            UpdateLeaderboard();
        }

        public void UpdateLeaderboard()
        {
            var auth = TrEnMemoryGame.Auth.AuthManager.Instance;
            string currentEmail = auth.LoggedInEmail ?? "";
            string nameKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("PlayerName");
            string playerName = PlayerPrefs.GetString(nameKey, string.IsNullOrEmpty(currentEmail) ? "Sen" : currentEmail.Split('@')[0]);
            int playerScore = CompetitiveScores.ReadBest(currentEmail, leaderboardCardCount);

            var entries = new List<(string name, int score, bool isMe)>();
            if (playerScore > 0) entries.Add((playerName, playerScore, true));

            var localAccounts = new HashSet<string>(auth.ReadLocalAccounts(), System.StringComparer.OrdinalIgnoreCase);
            localAccounts.Add("Misafir");
            localAccounts.Remove(currentEmail);
            foreach (string account in localAccounts)
            {
                int score = CompetitiveScores.ReadBest(account, leaderboardCardCount);
                if (score <= 0) continue;
                string otherNameKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKeyFromEmail(account, "PlayerName");
                string name = PlayerPrefs.GetString(otherNameKey, account.Split('@')[0]);
                entries.Add((name, score, false));
            }

            if (entries.Count < 10)
            {
                var names = new List<string>
                {
                    "Derya", "Denizci Efe", "Mavi Ada", "Ela", "Kaptan Arda", "Selin",
                    "Can", "Ekin", "İdil", "Mercan", "Bora", "Yasemin", "Ozan", "Nehir",
                    "Sahil Mert", "Asya", "Sarp", "Defne", "Mina", "Rüzgâr"
                };
                // Keep the fictional opponents stable when reopening the same card-count filter.
                var random = new System.Random(2407 + leaderboardCardCount);
                while (entries.Count < 10)
                {
                    int index = random.Next(names.Count);
                    entries.Add((names[index] + " · Bot", random.Next(18, 116) * 25, false));
                    names.RemoveAt(index);
                }
            }

            entries.Sort((a, b) => b.score.CompareTo(a.score));
            int playerRank = playerScore > 0 ? entries.FindIndex(entry => entry.score == playerScore) + 1 : 0;

            if (legacyScoreText != null)
            {
                int legacy = CompetitiveScores.ReadLegacyBest();
                legacyScoreText.gameObject.SetActive(legacy > 0);
                legacyScoreText.text = $"ESKİ REKOR  {legacy}";
            }

            if (leaderboardNames != null && leaderboardScores != null)
            {
                for (int i = 0; i < 10; i++)
                {
                    if (i >= entries.Count)
                    {
                        if (i < leaderboardNames.Length  && leaderboardNames[i]  != null) leaderboardNames[i].text  = "-";
                        if (i < leaderboardScores.Length && leaderboardScores[i] != null) leaderboardScores[i].text = "0";
                        continue;
                    }
                    var entry = entries[i];
                    if (i < leaderboardNames.Length && leaderboardNames[i] != null)
                    {
                        leaderboardNames[i].richText = false;
                        leaderboardNames[i].text = entry.name;
                        leaderboardNames[i].color = entry.isMe ? new UnityEngine.Color(0f, 0.8f, 1f, 1f) : UnityEngine.Color.white;
                    }
                    if (i < leaderboardScores.Length && leaderboardScores[i] != null)
                    {
                        leaderboardScores[i].text = entry.score.ToString();
                        leaderboardScores[i].color = entry.isMe ? new UnityEngine.Color(0f, 0.8f, 1f, 1f) : UnityEngine.Color.white;
                    }
                }
            }

            if (youPanelContainer != null)
            {
                youPanelContainer.SetActive(true);
                if (youRankText != null) youRankText.text = playerRank > 0 ? playerRank + "." : "-";
                if (youScoreText != null) youScoreText.text = playerScore.ToString();
                UnityEngine.Transform nameTr = youPanelContainer.transform.Find("Name");
                if (nameTr != null) 
                { 
                    var nt = nameTr.GetComponent<TMPro.TextMeshProUGUI>(); 
                    if (nt != null)
                    {
                        nt.richText = false;
                        nt.text = playerName;
                    } 
                }
            }
        }

        public void OpenModesPopup()
        {
            if (modesPopupOverlay != null) modesPopupOverlay.SetActive(true);
            // Simple pop animation
            if (modesPopupContainer != null)
            {
                modesPopupContainer.localScale = Vector3.zero;
                modesPopupContainer.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);
            }
        }

        public void CloseModesPopup()
        {
            if (modesPopupContainer != null && modesPopupOverlay != null)
            {
                modesPopupContainer.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack)
                    .OnComplete(() => modesPopupOverlay.SetActive(false));
            }
        }

        public void OpenCategoryPopup()
        {
            if (categoryPopupOverlay != null)
            {
                categoryPopupOverlay.SetActive(true);
                categoryPopupContainer.localScale = Vector3.zero;
                categoryPopupContainer.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);
            }
        }

        public void CloseCategoryPopup()
        {
            if (categoryPopupOverlay != null)
            {
                categoryPopupContainer.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack)
                    .OnComplete(() => categoryPopupOverlay.SetActive(false));
            }
        }

        public void ConfirmCategorySelection()
        {
            if (categoryScroller != null)
            {
                string selected = WordDeckCatalog.NormalizeCategory(categoryScroller.GetSelectedCategory());
                _selectedCategoryIndex = WordDeckCatalog.CategoryIndex(selected);
                PlayerPrefs.SetString("SelectedCategory", selected);
                PlayerPrefs.Save();
                if (categoryButtonText != null) categoryButtonText.text = WordDeckCatalog.Categories[_selectedCategoryIndex].Name;
            }
            CloseCategoryPopup();
        }

        private void OnModeSelected(string modeName)
        {
            Debug.Log("Mode selected: " + modeName);
            _selectedModeToStart = modeName;
            OpenGameSetupPopup();
        }

        public void OpenGameSetupPopup()
        {
            if (gameSetupPopupOverlay != null)
            {
                var jokerSelection = gameSetupPopupContainer.GetComponentInChildren<JokerSelectionUI>(true);
                if (jokerSelection != null) jokerSelection.SetGameMode(_selectedModeToStart);
                UpdatePreparedBooster();
                UpdateCompetitiveEntry();
                if (setupLanguagePair != null) setupLanguagePair.text = GamePreferences.LanguagePair.Caption;

                gameSetupPopupOverlay.SetActive(true);
                gameSetupPopupContainer.DOKill();
                gameSetupPopupContainer.localScale = Vector3.zero;
                gameSetupPopupContainer.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack)
                    .SetLink(gameSetupPopupContainer.gameObject);
                UpdateSetupUI();
            }
        }

        private void UpdateCompetitiveEntry()
        {
            bool competitive = _selectedModeToStart == "Competitive";
            bool canEnter = PearlWallet.CanEnterCompetitive;
            if (competitiveEntryHint != null)
            {
                competitiveEntryHint.transform.parent.gameObject.SetActive(competitive);
                competitiveEntryHint.text = canEnter
                    ? $"Giriş {PearlWallet.CompetitiveEntryCost} inci  ·  Bakiye {PearlWallet.Balance}"
                    : $"Rekabetçi maç için {PearlWallet.CompetitiveEntryCost} inci gerekli.";
            }

            if (startGameLabel != null)
                startGameLabel.text = !competitive ? "BAŞLA"
                    : canEnter ? $"{PearlWallet.CompetitiveEntryCost} İNCİ İLE BAŞLA" : "İNCİ AL";
        }

        private void UpdatePreparedBooster()
        {
            if (preparedBoosterLabel == null) return;

            BoosterKind active = BoosterInventory.GetActive(out _);
            preparedBoosterLabel.transform.parent.gameObject.SetActive(active != BoosterKind.None);
            if (active == BoosterKind.None) return;

            string name = BoosterInventory.GetProduct(active).Name;
            preparedBoosterLabel.text = BoosterInventory.SupportsMode(active, _selectedModeToStart)
                ? $"Etkin: {name}"
                : $"{name} bu modda uygulanmaz.";
        }

        public void CloseGameSetupPopup()
        {
            if (gameSetupPopupOverlay != null)
            {
                gameSetupPopupContainer.DOKill();
                gameSetupPopupContainer.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack)
                    .SetLink(gameSetupPopupContainer.gameObject)
                    .OnComplete(() => gameSetupPopupOverlay.SetActive(false));
            }
        }

        private void SelectLanguage(int index)
        {
            _selectedLanguageIndex = index;
            UpdateSetupUI();
        }

        private void ChangeCategory(int direction)
        {
            int count = WordDeckCatalog.Categories.Length;
            _selectedCategoryIndex = (_selectedCategoryIndex + direction + count) % count;
            UpdateSetupUI();
        }

        private void SelectCardCount(int index)
        {
            _selectedCardCountIndex = index;
            UpdateSetupUI();
        }

        private void UpdateSetupUI()
        {
            if (setupCategoryText != null)
                setupCategoryText.text = WordDeckCatalog.Categories[_selectedCategoryIndex].Name;

            if (languageButtons != null)
            {
                for (int i = 0; i < languageButtons.Length; i++)
                {
                    if (languageButtons[i] != null)
                    {
                        var img = languageButtons[i].GetComponent<Image>();
                        if (img != null)
                            img.color = (i == _selectedLanguageIndex) ? new Color(0f, 0.8f, 1f, 1f) : Color.white;
                    }
                }
            }

            if (cardCountButtons != null)
            {
                for (int i = 0; i < cardCountButtons.Length; i++)
                {
                    if (cardCountButtons[i] != null)
                    {
                        var img = cardCountButtons[i].GetComponent<Image>();
                        if (img != null)
                            img.color = (i == _selectedCardCountIndex) ? new Color(0f, 0.8f, 1f, 1f) : Color.white;
                    }
                }
            }
        }

        private void StartGameFromSetup()
        {
            if (loadingGame) return;
            if (_selectedModeToStart == "Competitive" && !PearlWallet.CanEnterCompetitive)
            {
                ShowStorePearlTab();
                return;
            }

            loadingGame = true;
            PlayerPrefs.SetString("GameMode", _selectedModeToStart);
            PlayerPrefs.SetString("SelectedCategory", WordDeckCatalog.Categories[_selectedCategoryIndex].Id);
            PlayerPrefs.SetString("SelectedLanguage", WordDeckCatalog.Levels[_selectedLanguageIndex]);
            PlayerPrefs.SetInt("SelectedCardCount", _cardCounts[_selectedCardCountIndex]);
            PlayerPrefs.Save();
            
            // Joker secimlerini kaydet
            var jokerSelUI = gameSetupPopupContainer.GetComponentInChildren<TrEnMemoryGame.UI.JokerSelectionUI>(true);
            if (jokerSelUI != null) jokerSelUI.SaveSelections();

            SceneManager.LoadScene("GameScene");
        }

        public void GoToMainMenu()
        {
            ShowPanel(mainMenuPanel);
        }

        // Methods for Bottom Navigation Bar to call
        public void ShowMainMenu() { ShowPanel(mainMenuPanel); }

        internal void ShowProfile()
        {
            if (profileView == null || currentPanel == profileView.Page) return;
            profileReturnPanel = currentPanel;
            ShowPanel(profileView.Page);
        }

        internal void ReturnFromProfile()
        {
            if (profileView == null || currentPanel != profileView.Page) return;
            ShowPanel(profileReturnPanel != null ? profileReturnPanel : mainMenuPanel);
        }
        public void ShowStore()
        {
            ShowPanel(storePanel);
            SelectStoreTab(0);
            // Force layout rebuild for ScrollView content
            if (storePanel != null)
            {
                Canvas.ForceUpdateCanvases();
                foreach (var layout in storePanel.GetComponentsInChildren<UnityEngine.UI.LayoutGroup>(true))
                {
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(layout.GetComponent<RectTransform>());
                }
            }
        }
        private void OpenRequestedPearlStore()
        {
            if (!_openPearlStore) return;
            _openPearlStore = false;
            ShowStorePearlTab();
        }

        public void ShowStorePearlTab()
        {
            ShowPanel(storePanel);
            SelectStoreTab(3);
            
            // ArayÃ¼zdeki ikonun da seÃ§ili duruma geÃ§mesi iÃ§in BottomNavigationBar'Ä± tetikle
            Transform navBar = transform.Find("BottomNavBar");
            if (navBar != null)
            {
                var bnb = navBar.GetComponent<BottomNavigationBar>();
                if (bnb != null) bnb.OnTabClicked(1); // 1 = MaÄŸaza tab index
            }

            if (storePanel != null)
            {
                Canvas.ForceUpdateCanvases();
                foreach (var layout in storePanel.GetComponentsInChildren<UnityEngine.UI.LayoutGroup>(true))
                {
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(layout.GetComponent<RectTransform>());
                }
            }
        }
        public void Logout()
        {
            TrEnMemoryGame.Auth.AuthManager.Instance.Logout();
            gameObject.SetActive(false);
            IntroTutorialView.RequestAccountOffer();
        }

        public void ShowLeaderboard() { ShowPanel(leaderboardPanel); }
        public void ShowAchievements() { ShowPanel(achievementsPanel); }

        public void CloseAchievements()
        {
            ShowMainMenu();
            var navigation = transform.Find("BottomNavBar");
            if (navigation != null) navigation.GetComponent<BottomNavigationBar>()?.OnTabClicked(0);
        }
        public void ReplayIntroDemo() => IntroTutorialView.RequestReplay();

        public void ShowSettings()
        {
            ShowPanel(settingsPanel);
            // Bagli hesabi goster
            if (accountInfoText != null)
            {
                var authMgr = TrEnMemoryGame.Auth.AuthManager.Instance;
                string email = authMgr != null ? authMgr.LoggedInEmail : PlayerPrefs.GetString("LoggedInEmail", "");
                if (string.IsNullOrEmpty(email)) accountInfoText.text = "Bağlı hesap yok";
                else accountInfoText.text = email == "Misafir" ? "Misafir hesabı" : email;
            }
        }

        [Header("Store Sub Navigation")]
        public GameObject storeNavBar;
        public GameObject storeJokerButtons;
        public GameObject storeJokerImages;
        public GameObject storeBoosterPanel;
        public GameObject storeChestPanel;
        public GameObject storePearlPanel;

        public void SelectStoreTab(int tabIndex)
        {
            storeProductInfo?.Close();
            storePurchaseMessageTimeout?.Kill();
            if (storePurchaseMessage != null) storePurchaseMessage.text = "";
            bool isJokerTab = (tabIndex == 0);
            if (storeJokerButtons != null) storeJokerButtons.SetActive(isJokerTab);
            if (storeJokerImages != null) storeJokerImages.SetActive(isJokerTab);
            if (storeBoosterPanel != null) storeBoosterPanel.SetActive(tabIndex == 1);
            if (storeChestPanel != null) storeChestPanel.SetActive(tabIndex == 2);
            if (storePearlPanel != null) storePearlPanel.SetActive(tabIndex == 3);
            if (isJokerTab) RefreshStoreJokerCounts();

            if (storeNavBar != null)
            {
                for (int i = 0; i < storeNavBar.transform.childCount && i < 4; i++)
                {
                    Transform tab = storeNavBar.transform.GetChild(i);
                    var indicator = tab.Find("Selection Indicator");
                    if (indicator != null)
                        indicator.gameObject.SetActive(i == tabIndex);
                }
            }
        }

        private void ShowPanel(GameObject panelToShow)
        {
            gamePreferences?.Close();
            currentPanel = panelToShow;
            bool showProfile = profileView != null && panelToShow == profileView.Page;
            bool showSettings = panelToShow == settingsPanel;
            if (mainMenuPanel != null) mainMenuPanel.SetActive(mainMenuPanel == panelToShow);
            if (storePanel != null) storePanel.SetActive(storePanel == panelToShow);
            if (leaderboardPanel != null) leaderboardPanel.SetActive(leaderboardPanel == panelToShow);
            if (achievementsPanel != null) achievementsPanel.SetActive(achievementsPanel == panelToShow);
            if (settingsPanel != null) settingsPanel.SetActive(settingsPanel == panelToShow);

            // Close any open popups when switching panels
            CloseModesPopup();
            CloseCategoryPopup();
            CloseGameSetupPopup();
            profileView?.SetPageVisible(showProfile);
            profileView?.SetMenuProgressVisible(panelToShow == mainMenuPanel);

            // Toggle User Bar and Gold Panel (Liderlikte gÃ¶zÃ¼kmeyecek)
            if (userBar != null)
            {
                userBar.SetActive(panelToShow != leaderboardPanel && !showProfile && !showSettings);
            }
            Transform goldPanel = transform.Find("Panels/GoldPanel");
            if (goldPanel != null)
            {
                goldPanel.gameObject.SetActive(panelToShow != leaderboardPanel && !showProfile && !showSettings);
            }
            Transform avatarPanel = transform.Find("Panels/AvatarPanel");
            if (avatarPanel != null)
            {
                avatarPanel.gameObject.SetActive(panelToShow != leaderboardPanel && panelToShow != storePanel &&
                    panelToShow != achievementsPanel && !showProfile && !showSettings);
            }

            // If loading leaderboard, refresh the data
            if (panelToShow == leaderboardPanel)
            {
                leaderboardFilter?.Select(leaderboardCardCount, animate: false);
                UpdateLeaderboard();
            }

            // Always ensure user bar data is updated when switching panels
            UpdateUserBar();

            // Toggle Navigation Bar Texts
            Transform navBar = transform.Find("BottomNavBar");
            if (navBar != null)
            {
                navBar.gameObject.SetActive(!showProfile);
                ToggleNavText(navBar.Find("Tab_0"), panelToShow == mainMenuPanel);
                ToggleNavText(navBar.Find("Tab_1"), panelToShow == storePanel);
                ToggleNavText(navBar.Find("Tab_2"), panelToShow == leaderboardPanel);
                ToggleNavText(navBar.Find("Tab_3"), panelToShow == achievementsPanel);
                ToggleNavText(navBar.Find("Tab_4"), panelToShow == settingsPanel);
            }
        }

        private void ToggleNavText(Transform tab, bool isActive)
        {
            if (tab == null) return;
            Transform txtTransform = tab.Find("Container/NavText");
            if (txtTransform != null)
            {
                txtTransform.gameObject.SetActive(isActive);
            }
        }
    }
}
