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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLoadingScreen() => _showLoadingScreen = true;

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
        private string[] _languages = { "A1", "A2", "B1", "B2", "C1" };
        private int _selectedLanguageIndex = 0;

        [Header("Game Setup - Category")]
        public TMPro.TextMeshProUGUI setupCategoryText;
        public Button setupCategoryLeftButton;
        public Button setupCategoryRightButton;
        private string[] _categories = { "Hayvanlar", "Bitkiler", "Yiyecekler", "Karisik" };
        private int _selectedCategoryIndex = 0;

        [Header("Game Setup - Card Count")]
        public Button[] cardCountButtons; // 12, 16, 20
        private int[] _cardCounts = { 12, 16, 20 };
        private int _selectedCardCountIndex = 0;

        [Header("Game Setup - Start")]
        public Button startGameButton;
        [SerializeField] private TMPro.TextMeshProUGUI preparedBoosterLabel;
        private string _selectedModeToStart = "Classic";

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

        [Header("Leaderboard (1-10)")]
        public TMPro.TextMeshProUGUI[] leaderboardNames; // size 10
        public TMPro.TextMeshProUGUI[] leaderboardScores; // size 10

        [Header("Leaderboard - YOU")]
        public GameObject youPanelContainer;
        public TMPro.TextMeshProUGUI youRankText;
        public TMPro.TextMeshProUGUI youScoreText;
        [SerializeField] private Button[] leaderboardCardCountButtons;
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
                startGameButton.onClick.AddListener(StartGameFromSetup);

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
            
            // Load selected category on start
            if (categoryButtonText != null)
                categoryButtonText.text = PlayerPrefs.GetString("SelectedCategory", "Karisik");
            
            _selectedCategoryIndex = System.Array.IndexOf(_categories, PlayerPrefs.GetString("SelectedCategory", "Karisik"));
            if (_selectedCategoryIndex < 0) _selectedCategoryIndex = 3; // Default to Karisik
            UpdateSetupUI();

            BoosterInventory.RefundRetiredRadar();
            UpdateUserBar();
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
                    if (!RedirectToIntro()) ShowPanel(mainMenuPanel);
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

            Transform gPanel = market.Find("storeGoldPanel");
            if (gPanel != null) storeGoldPanel = gPanel.gameObject;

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

        private void OnDestroy()
        {
            goldCountdown?.Kill();
        }

        public void UpdateUserBar()
        {
            if (goldText != null)
            {
                int currentGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100); // Default 100 gold
                goldCountdown?.Kill();
                SetDisplayedGold(currentGold);
            }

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
            leaderboardCardCount = CompetitiveScores.NormalizeCardCount(cardCount);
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

            if (leaderboardCardCountButtons != null)
            {
                for (int i = 0; i < leaderboardCardCountButtons.Length; i++)
                {
                    Button filter = leaderboardCardCountButtons[i];
                    if (filter == null) continue;
                    filter.targetGraphic.color = leaderboardCardCount == 12 + 4 * i
                        ? new Color32(33, 122, 140, 255)
                        : new Color32(9, 49, 69, 255);
                }
            }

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
                string selected = categoryScroller.GetSelectedCategory();
                PlayerPrefs.SetString("SelectedCategory", selected);
                PlayerPrefs.Save();
                if (categoryButtonText != null) categoryButtonText.text = selected;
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

                gameSetupPopupOverlay.SetActive(true);
                gameSetupPopupContainer.DOKill();
                gameSetupPopupContainer.localScale = Vector3.zero;
                gameSetupPopupContainer.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack)
                    .SetLink(gameSetupPopupContainer.gameObject);
                UpdateSetupUI();
            }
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
            _selectedCategoryIndex += direction;
            if (_selectedCategoryIndex < 0) _selectedCategoryIndex = _categories.Length - 1;
            if (_selectedCategoryIndex >= _categories.Length) _selectedCategoryIndex = 0;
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
                setupCategoryText.text = _categories[_selectedCategoryIndex];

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
            PlayerPrefs.SetString("GameMode", _selectedModeToStart);
            PlayerPrefs.SetString("SelectedCategory", _categories[_selectedCategoryIndex]);
            PlayerPrefs.SetString("SelectedLanguage", _languages[_selectedLanguageIndex]);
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
        public void ShowStoreGoldTab()
        {
            ShowPanel(storePanel);
            SelectStoreTab(3); // 3 is Gold Tab
            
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
        public void ShowSettings()
        {
            ShowPanel(settingsPanel);
            // Bagli hesabi goster
            if (accountInfoText != null)
            {
                var authMgr = TrEnMemoryGame.Auth.AuthManager.Instance;
                string email = authMgr != null ? authMgr.LoggedInEmail : PlayerPrefs.GetString("LoggedInEmail", "");
                accountInfoText.text = string.IsNullOrEmpty(email) ? "Bagli hesap yok" : "Hesap: " + email;
            }
        }

        [Header("Store Sub Navigation")]
        public GameObject storeNavBar;
        public GameObject storeJokerButtons;
        public GameObject storeJokerImages;
        public GameObject storeBoosterPanel;
        public GameObject storeChestPanel;
        public GameObject storeGoldPanel;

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
            if (storeGoldPanel != null) storeGoldPanel.SetActive(tabIndex == 3);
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

        public void GrantGoldPack(int amount)
        {
            int currentGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100);
            currentGold += amount;
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), currentGold);
            PlayerPrefs.Save();
            UpdateUserBar();
            Debug.Log("AltÄ±n paketi eklendi! Yeni AltÄ±n: " + currentGold);
        }

        private void ShowPanel(GameObject panelToShow)
        {
            currentPanel = panelToShow;
            bool showProfile = profileView != null && panelToShow == profileView.Page;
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
                userBar.SetActive(panelToShow != leaderboardPanel && !showProfile);
            }
            Transform goldPanel = transform.Find("Panels/GoldPanel");
            if (goldPanel != null)
            {
                goldPanel.gameObject.SetActive(panelToShow != leaderboardPanel && !showProfile);
            }
            Transform avatarPanel = transform.Find("Panels/AvatarPanel");
            if (avatarPanel != null)
            {
                avatarPanel.gameObject.SetActive(panelToShow != leaderboardPanel && panelToShow != storePanel &&
                    panelToShow != achievementsPanel && !showProfile);
            }

            // If loading leaderboard, refresh the data
            if (panelToShow == leaderboardPanel)
            {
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
