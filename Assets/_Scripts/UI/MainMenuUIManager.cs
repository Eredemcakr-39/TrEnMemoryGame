using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;
using System.Collections.Generic;
using System.Linq;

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
        [SerializeField] private CanvasGroup studioIntro;
        [SerializeField] private TMPro.TMP_Text loadingPercent;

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
        [SerializeField] private Image[] leaderboardAvatars = new Image[0];

        [Header("Leaderboard - YOU")]
        public GameObject youPanelContainer;
        public TMPro.TextMeshProUGUI youRankText;
        public TMPro.TextMeshProUGUI youScoreText;
        [SerializeField] private Image youAvatar;
        [SerializeField] private LeaderboardFilterBar leaderboardFilter;
        private int leaderboardCardCount = 12;

        private void Start()
        {
            if (profileView == null) profileView = GetComponent<PlayerProfileView>();
            TrEnMemoryGame.Auth.PlayGamesServices.AuthenticateExisting();
            Transform online = leaderboardPanel != null ? leaderboardPanel.transform.Find("Online Leaderboard") : null;
            if (online != null) online.gameObject.SetActive(TrEnMemoryGame.Auth.PlayGamesServices.Available);
            bool showLoading = _showLoadingScreen && loadingScreenPanel != null && loadingProgressBar != null;
            if (!showLoading && RedirectToIntro()) return;

            leaderboardCardCount = CompetitiveScores.NormalizeCardCount(PlayerPrefs.GetInt("SelectedCardCount", 12));
            _selectedCardCountIndex = System.Array.IndexOf(_cardCounts, leaderboardCardCount);

            // Initial states
            if (modesPopupOverlay != null) modesPopupOverlay.SetActive(false);
            ShowPanel(mainMenuPanel);

            if (loadingScreenPanel != null) loadingScreenPanel.SetActive(showLoading);
            if (showLoading) StartCoroutine(BeginLoadingScreen());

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

        private System.Collections.IEnumerator BeginLoadingScreen()
        {
            const float LoadingDuration = 5f;
            const float LogoHold = 1.2f;
            const float LogoFade = .3f;
            _showLoadingScreen = false;
            loadingScreenPanel.transform.SetAsLastSibling();
            if (userBar != null) userBar.SetActive(false);
            transform.Find("Panels/GoldPanel")?.gameObject.SetActive(false);
            transform.Find("Panels/AvatarPanel")?.gameObject.SetActive(false);

            loadingProgressBar.type = Image.Type.Filled;
            loadingProgressBar.fillMethod = Image.FillMethod.Horizontal;
            loadingProgressBar.fillOrigin = (int)Image.OriginHorizontal.Left;
            loadingProgressBar.fillAmount = 0f;
            if (loadingPercent != null) loadingPercent.SetText("0%");
            if (studioIntro != null)
            {
                studioIntro.alpha = 1f;
                studioIntro.gameObject.SetActive(true);
                // Start the timer only once the first frame of our own splash can be seen.
                yield return null;
                yield return new WaitForSecondsRealtime(LogoHold);
                float fadeStart = Time.unscaledTime;
                while (Time.unscaledTime - fadeStart < LogoFade)
                {
                    studioIntro.alpha = 1f - Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - fadeStart) / LogoFade);
                    yield return null;
                }
                studioIntro.gameObject.SetActive(false);
            }

            GameFeedback.DuckMusicForLoading(LoadingDuration);
            GameFeedback.Play(GameFeedback.Sound.LoadingWater);
            float started = Time.unscaledTime;
            int percent = 0;
            while (loadingProgressBar.fillAmount < 1f)
            {
                yield return null;
                float progress = Mathf.Clamp01((Time.unscaledTime - started) / LoadingDuration);
                loadingProgressBar.fillAmount = progress;
                int next = Mathf.FloorToInt(progress * 100f);
                if (loadingPercent != null && next != percent)
                    loadingPercent.SetText("{0}%", next);
                percent = next;
            }
            yield return null;
            loadingScreenPanel.SetActive(false);
            if (RedirectToIntro()) yield break;
            ShowPanel(mainMenuPanel);
            OpenRequestedPearlStore();
        }

        private void SetupStoreButtons()
        {
            Transform market = transform.Find("Panels/MarketPanel");
            if (market == null) return;
            Transform marketRoot = market.Find("Store Viewport Fit") ?? market;

            Transform jBtns = marketRoot.Find("jokerbuttons") ?? market.Find("jokerbuttons");
            Transform jImgs = marketRoot.Find("jokerImage") ?? market.Find("jokerImage");
            if (jBtns != null) storeJokerButtons = jBtns.gameObject;
            if (jImgs != null) storeJokerImages = jImgs.gameObject;

            Transform storeNav = marketRoot.Find("StoreNavBar") ?? market.Find("StoreNavBar");
            if (storeNav != null)
            {
                storeNavBar = storeNav.gameObject;
                for (int i = 0; i < 4; i++)
                {
                    Transform tab = storeNav.Find("Tab_" + i);
                    if (tab == null) continue;
                    Button tabBtn = tab.GetComponent<Button>();
                    if (tabBtn != null)
                    {
                        tabBtn.onClick.RemoveAllListeners();
                        int tabIdx = i;
                        tabBtn.onClick.AddListener(() => SelectStoreTab(tabIdx));
                    }
                }
            }

            Transform bPanel = marketRoot.Find("storeBoosterPanel") ?? market.Find("storeBoosterPanel");
            if (bPanel != null) storeBoosterPanel = bPanel.gameObject;

            Transform cPanel = marketRoot.Find("storeChestPanel") ?? market.Find("storeChestPanel");
            if (cPanel != null) storeChestPanel = cPanel.gameObject;

            Transform pearlPanel = marketRoot.Find("storePearlPanel") ?? market.Find("storePearlPanel");
            if (pearlPanel != null)
            {
                storePearlPanel = pearlPanel.gameObject;
                pearlShop = pearlPanel.GetComponent<PearlShopView>();
                pearlShop?.Initialize(this);
            }

            var productInfo = marketRoot.Find("Store Product Details") ?? market.Find("Store Product Details");
            if (productInfo != null)
            {
                try { storeProductInfo = new StoreProductInfo(productInfo); }
                catch (System.Exception ex) { Debug.LogException(ex, this); }
            }
            storePurchaseMessage = (marketRoot.Find("Store Purchase Feedback") ?? market.Find("Store Purchase Feedback"))?.GetComponent<TMPro.TextMeshProUGUI>();
            try { storeBoosterPanel?.GetComponentInChildren<BoosterShopView>(true)?.Initialize(this, storeProductInfo); }
            catch (System.Exception ex) { Debug.LogException(ex, this); }
            try { storeChestPanel?.GetComponent<ChestShopView>()?.Initialize(this); }
            catch (System.Exception ex) { Debug.LogException(ex, this); }
            try { SetupJokerStore(); }
            catch (System.Exception ex) { Debug.LogException(ex, this); }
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
                if (priceLabel != null) priceLabel.text = product.price.ToString();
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

        internal void ShowLevelRewardFeedback(bool includesPearls)
        {
            ShowAchievementRewardFeedback();
            RefreshStoreJokerCounts();
            if (!includesPearls) return;
            pearlCountdown?.Kill();
            pearlCountdown = DOTween.To(() => displayedPearls, SetDisplayedPearls, PearlWallet.Balance, .52f)
                .SetEase(Ease.OutQuad).SetUpdate(true).OnKill(() => pearlCountdown = null);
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
                AchievementManager.RecordGoldBalance(currentGold);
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
            Sprite playerAvatar = profileView != null ? profileView.GetAvatarForAccount(currentEmail) : null;

            var entries = new List<(string name, int score, bool isMe, Sprite avatar)>();
            if (playerScore > 0) entries.Add((playerName, playerScore, true, playerAvatar));

            var localAccounts = new HashSet<string>(auth.ReadLocalAccounts(), System.StringComparer.OrdinalIgnoreCase);
            localAccounts.Add("Misafir");
            localAccounts.Remove(currentEmail);
            foreach (string account in localAccounts)
            {
                int score = CompetitiveScores.ReadBest(account, leaderboardCardCount);
                if (score <= 0) continue;
                string otherNameKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKeyFromEmail(account, "PlayerName");
                string name = PlayerPrefs.GetString(otherNameKey, account.Split('@')[0]);
                Sprite avatar = profileView != null ? profileView.GetAvatarForAccount(account) : null;
                entries.Add((name, score, false, avatar));
            }

            if (entries.Count < 10)
            {
                var names = new List<string>
                {
                    "Derya", "Denizci Efe", "Mavi Ada", "Ela", "Kaptan Arda", "Selin",
                    "Can", "Ekin", "İdil", "Mercan", "Bora", "Yasemin", "Ozan", "Nehir",
                    "Sahil Mert", "Asya", "Sarp", "Defne", "Mina", "Rüzgâr"
                };
                var random = new System.Random(2407 + leaderboardCardCount);
                Sprite defaultAvatar = profileView != null ? profileView.DefaultAvatar : null;
                while (entries.Count < 10)
                {
                    int index = random.Next(names.Count);
                    entries.Add((names[index] + " · Bot", random.Next(18, 116) * 25, false, defaultAvatar));
                    names.RemoveAt(index);
                }
            }

            // Keep equally scored entries in their original order so the pinned rank matches the visible row.
            var ranked = entries.OrderByDescending(entry => entry.score).ToList();
            int playerRank = playerScore > 0 ? ranked.FindIndex(entry => entry.isMe) + 1 : ranked.Count + 1;

            for (int i = 0; i < 10; i++)
            {
                var entry = ranked[i];
                Color32 shade = entry.isMe || i == 0 ? new Color32(255, 227, 137, 255)
                    : i == 2 ? new Color32(255, 215, 185, 255)
                    : new Color32(244, 253, 255, 255);
                if (leaderboardNames != null && i < leaderboardNames.Length && leaderboardNames[i] != null)
                {
                    leaderboardNames[i].richText = false;
                    leaderboardNames[i].text = entry.name;
                    leaderboardNames[i].color = shade;
                }
                if (leaderboardScores != null && i < leaderboardScores.Length && leaderboardScores[i] != null)
                {
                    leaderboardScores[i].text = entry.score.ToString();
                    leaderboardScores[i].color = shade;
                }
                if (i < leaderboardAvatars.Length && leaderboardAvatars[i] != null && entry.avatar != null)
                    leaderboardAvatars[i].sprite = entry.avatar;
            }

            if (youPanelContainer != null)
            {
                youPanelContainer.SetActive(true);
                if (youRankText != null) youRankText.text = playerRank + ".";
                if (youScoreText != null) youScoreText.text = playerScore.ToString();
                if (youAvatar != null && playerAvatar != null) youAvatar.sprite = playerAvatar;
                var nameText = youPanelContainer.transform.Find("Name")?.GetComponent<TMPro.TextMeshProUGUI>();
                if (nameText != null)
                {
                    nameText.richText = false;
                    nameText.text = playerName;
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
                var modeTitle = gameSetupPopupContainer.Find("Active Mode")?.GetComponent<TMPro.TMP_Text>();
                if (modeTitle != null) modeTitle.text = _selectedModeToStart == "Competitive" ? "REKABETÇİ"
                    : _selectedModeToStart == "TimeAttack" ? "ZAMANA KARŞI" : "KLASİK";
                var modeRule = gameSetupPopupContainer.Find("Mode Rule")?.GetComponent<TMPro.TMP_Text>();
                if (modeRule != null) modeRule.text = _selectedModeToStart == "Competitive" ? "60 SANİYE · YEREL SKOR YARIŞI"
                    : _selectedModeToStart == "TimeAttack" ? "60 SANİYEDE TÜM ÇİFTLERİ BUL" : "SÜRE SINIRI YOK";
                if (_selectedModeToStart == "Competitive" && modeRule != null &&
                    TrEnMemoryGame.Auth.PlayGamesServices.Connected)
                    modeRule.text = "60 SANİYE · JOKERSİZ TURLAR SIRALAMAYA GİRER";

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
            if (competitiveEntryHint != null && competitiveEntryHint.transform.parent != null)
            {
                competitiveEntryHint.transform.parent.gameObject.SetActive(false);
            }

            if (startGameLabel != null)
            {
                startGameLabel.text = !competitive ? "BAŞLA"
                    : canEnter ? $"{PearlWallet.CompetitiveEntryCost} İNCİ İLE BAŞLA" : "İNCİ AL";
            }
        }

        private void UpdatePreparedBooster()
        {
            if (preparedBoosterLabel != null && preparedBoosterLabel.transform.parent != null)
            {
                preparedBoosterLabel.transform.parent.gameObject.SetActive(false);
            }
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
            pearlShop?.RevealPearlOffers();
            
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

        public void OpenPlayGamesLeaderboard()
        {
            TrEnMemoryGame.Auth.PlayGamesServices.ShowLeaderboard(leaderboardCardCount, message =>
            {
                if (this == null || leaderboardPanel == null || !leaderboardPanel.activeInHierarchy) return;
                Transform lbRoot = leaderboardPanel.transform.Find("Leaderboard Viewport Fit") ?? leaderboardPanel.transform;
                var caption = lbRoot.Find("Online Leaderboard/Label")?.GetComponent<TMPro.TMP_Text>();
                if (caption == null) return;
                caption.text = message;
                DOVirtual.DelayedCall(3f, () =>
                {
                    if (caption != null) caption.text = "ÇEVRİMİÇİ SIRALAMA";
                }).SetLink(caption.gameObject);
            });
        }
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
                for (int i = 0; i < 4; i++)
                {
                    Transform tab = storeNavBar.transform.Find("Tab_" + i);
                    if (tab == null) continue;

                    bool selected = i == tabIndex;
                    var outline = tab.GetComponent<Outline>();
                    if (outline != null) outline.enabled = selected;
                    var surface = tab.GetComponent<Image>();
                    if (surface != null) surface.color = selected ? Color.white : new Color32(178, 217, 230, 255);
                }
            }
        }

        private void ShowPanel(GameObject panelToShow)
        {
            gamePreferences?.Close();
            profileView?.CloseLevelProgress();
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

            // The compact currency panel stays available on the leaderboard.
            if (userBar != null)
            {
                userBar.SetActive(panelToShow != leaderboardPanel && !showProfile && !showSettings);
            }
            Transform goldPanel = transform.Find("Panels/GoldPanel");
            if (goldPanel != null)
            {
                goldPanel.gameObject.SetActive(!showProfile);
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
