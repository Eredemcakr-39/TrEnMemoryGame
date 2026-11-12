using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;

namespace TrEnMemoryGame.UI
{
    public class MainMenuUIManager : MonoBehaviour
    {
                private static bool _showLoadingScreen = true;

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

        [Header("Leaderboard (1-10)")]
        public TMPro.TextMeshProUGUI[] leaderboardNames; // size 10
        public TMPro.TextMeshProUGUI[] leaderboardScores; // size 10

        [Header("Leaderboard - YOU")]
        public GameObject youPanelContainer;
        public TMPro.TextMeshProUGUI youRankText;
        public TMPro.TextMeshProUGUI youScoreText;

        private void Start()
        {
            // Initial states
            if (modesPopupOverlay != null) modesPopupOverlay.SetActive(false);
            ShowPanel(mainMenuPanel);

            // Loading Screen Logic - Only on first launch, not when returning from game
            if (loadingScreenPanel != null)
            {
                loadingScreenPanel.transform.SetAsLastSibling(); // Ensure it's on top of everything
                
                if (_showLoadingScreen)
                {
                    _showLoadingScreen = false;
                    loadingScreenPanel.SetActive(true);
                    
                    // Hide user bars explicitly during loading
                    if (userBar != null) userBar.SetActive(false);
                                        Transform goldPanel = transform.Find("Panels/GoldPanel");
                    if (goldPanel != null) goldPanel.gameObject.SetActive(false);
                    Transform avatarPanel = transform.Find("Panels/AvatarPanel");
                    if (avatarPanel != null) avatarPanel.gameObject.SetActive(false);
                    
                    if (loadingProgressBar != null)
                    {
                        RectTransform fillRT = loadingProgressBar.GetComponent<RectTransform>();
                        fillRT.anchorMax = new Vector2(0f, 1f); // Start empty
                        DOTween.To(() => fillRT.anchorMax, x => fillRT.anchorMax = x,
                            new Vector2(1f, 1f), 2f).SetEase(Ease.InOutSine).OnComplete(() => // SÃœRE 2 SANÄ°YE
                        {
                            loadingScreenPanel.SetActive(false);
                            // Refresh panel state to show user bars again if needed
                            ShowPanel(mainMenuPanel);
                        });
                    }
                }
                else
                {
                    loadingScreenPanel.SetActive(false);
                }
            }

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

            UpdateUserBar();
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

            if (jBtns == null) return;

            var jokerConfig = new (string btnName, string key, int price)[] {
                ("jokerEkstraZaman", "EkstraZaman", 50),
                ("jokerRisk", "Risk", 60),
                ("joker2xSkor", "2xSkor", 80),
                ("jokerRastgeleAÃ§", "RastgeleAc", 120),
                ("jokerMemory", "Memory", 100),
                ("jokerRadar", "Radar", 75),
                ("jokerAi", "AI", 150),
                ("jokerkoruma", "Koruma", 90)
            };

            foreach (var item in jokerConfig)
            {
                Transform btnTr = jBtns.Find(item.btnName);
                if (btnTr != null)
                {
                    Button btn = btnTr.GetComponent<Button>();
                    if (btn != null)
                    {
                        btn.onClick.RemoveAllListeners();
                        string k = item.key;
                        int p = item.price;
                        btn.onClick.AddListener(() => BuyJoker(k, p));
                    }
                }
            }
        }

        public void BuyJoker(string jokerKey, int price)
        {
            int currentGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100);
            if (currentGold >= price)
            {
                currentGold -= price;
                PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), currentGold);
                
                int currentJokers = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_" + jokerKey), 0);
                PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("Joker_" + jokerKey), currentJokers + 1);
                PlayerPrefs.Save();

                AchievementManager.AddProgress("Ach_JokerBuys", 1);
                UpdateUserBar(); // Dynamically updates top-right gold display!
                Debug.Log("SatÄ±n alma baÅŸarÄ±lÄ±! Kalan altÄ±n: " + currentGold);
            }
            else
            {
                Debug.Log("Yetersiz altÄ±n! Gerekli: " + price + ", Mevcut: " + currentGold);
            }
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

        public void UpdateUserBar()
        {
            if (goldText != null)
            {
                int currentGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100); // Default 100 gold
                goldText.text = currentGold.ToString();
            }

            if (levelText != null)
            {
                int currentLevel = PlayerPrefs.GetInt("PlayerLevel", 1);
                levelText.text = currentLevel.ToString();
            }

            if (expText != null)
            {
                int currentExp = PlayerPrefs.GetInt("PlayerExp", 0);
                int currentLevel = PlayerPrefs.GetInt("PlayerLevel", 1);
                int neededExp = currentLevel * 100;
                expText.text = currentExp + "/" + neededExp;
            }
        }

                        public void UpdateLeaderboard()
        {
            string compKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("CompetitiveScore");
            string nameKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("PlayerName");

            string currentEmail = string.Empty;
            var authInst = TrEnMemoryGame.Auth.AuthManager.Instance;
            if (authInst != null && !string.IsNullOrEmpty(authInst.LoggedInEmail))
                currentEmail = authInst.LoggedInEmail;
            else
                currentEmail = PlayerPrefs.GetString("LoggedInEmail", string.Empty);

            string playerName = PlayerPrefs.GetString(nameKey, string.IsNullOrEmpty(currentEmail) ? "YOU" : currentEmail.Split('@')[0]);
            int playerScore = PlayerPrefs.GetInt(compKey, 0);

            var entries = new System.Collections.Generic.List<(string name, int score, bool isMe)>();
            entries.Add((playerName, playerScore, true));

            string jsonPath = System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "users.json");
            if (System.IO.File.Exists(jsonPath))
            {
                try
                {
                    string usersJson = System.IO.File.ReadAllText(jsonPath);
                    int searchIdx = 0;
                    for (int iter = 0; iter < 100 && searchIdx < usersJson.Length; iter++)
                    {
                        int eIdx = usersJson.IndexOf("\"email\"", searchIdx);
                        if (eIdx < 0) break;
                        int vs = usersJson.IndexOf('"', eIdx + 8) + 1;
                        int ve = vs > 0 ? usersJson.IndexOf('"', vs) : -1;
                        if (vs <= 0 || ve <= vs) break;
                        string email = usersJson.Substring(vs, ve - vs);
                        searchIdx = ve + 1;
                        if (string.Equals(email, currentEmail, System.StringComparison.OrdinalIgnoreCase)) continue;
                        
                        string otherCompKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKeyFromEmail(email, "CompetitiveScore");
                        string otherNameKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKeyFromEmail(email, "PlayerName");
                        string nm = PlayerPrefs.GetString(otherNameKey, email.Split('@')[0]);
                        int sc = PlayerPrefs.GetInt(otherCompKey, 0);
                        entries.Add((nm, sc, false));
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError("[MainMenuUIManager] Leaderboard users.json okunamadi: " + ex.Message);
                }
            }

            string[] botNames  = {"AlphaBot","ByteMaster","NeuralX","QuantumAce","ZenithPro","CyberElite","PixelKing","DataWizard","CoreBlast","ApexLord"};
            int[]    botScores = {4800,4200,3700,3200,2800,2400,2000,1600,1200,800};
            for (int b = 0; b < botNames.Length && entries.Count < 10; b++)
                entries.Add((botNames[b], botScores[b], false));

            entries.Sort((a, b) => b.score.CompareTo(a.score));

            int playerRank = entries.FindIndex(e => e.isMe) + 1;
            if (playerRank == 0) playerRank = entries.Count;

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
                        leaderboardNames[i].text  = entry.name;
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
                if (youRankText  != null) youRankText.text  = playerRank + ".";
                if (youScoreText != null) youScoreText.text = playerScore.ToString();
                UnityEngine.Transform nameTr = youPanelContainer.transform.Find("Name");
                if (nameTr != null) 
                { 
                    var nt = nameTr.GetComponent<TMPro.TextMeshProUGUI>(); 
                    if (nt != null) nt.text = playerName; 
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
                gameSetupPopupOverlay.SetActive(true);
                gameSetupPopupContainer.localScale = Vector3.zero;
                gameSetupPopupContainer.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);
                UpdateSetupUI();
            }
        }

        public void CloseGameSetupPopup()
        {
            if (gameSetupPopupOverlay != null)
            {
                gameSetupPopupContainer.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack)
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
            var authMgr = TrEnMemoryGame.Auth.AuthManager.Instance;
            if (authMgr != null) authMgr.Logout();
            else { PlayerPrefs.DeleteKey("LoggedInEmail"); PlayerPrefs.Save(); }
            RequestLoadingScreen();
            UnityEngine.SceneManagement.SceneManager.LoadScene("LoginScene");
        }

        public void ShowLeaderboard() { ShowPanel(leaderboardPanel); }
        public void ShowAchievements() { ShowPanel(achievementsPanel); }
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
            bool isJokerTab = (tabIndex == 0);
            if (storeJokerButtons != null) storeJokerButtons.SetActive(isJokerTab);
            if (storeJokerImages != null) storeJokerImages.SetActive(isJokerTab);
            if (storeBoosterPanel != null) storeBoosterPanel.SetActive(tabIndex == 1);
            if (storeChestPanel != null) storeChestPanel.SetActive(tabIndex == 2);
            if (storeGoldPanel != null) storeGoldPanel.SetActive(tabIndex == 3);

            if (storeNavBar != null)
            {
                for (int i = 0; i < storeNavBar.transform.childCount && i < 4; i++)
                {
                    Transform tab = storeNavBar.transform.GetChild(i);
                    Image img = tab.GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = (i == tabIndex) ? new Color(1f, 0.9f, 0.2f, 1f) : Color.white;
                    }
                }
            }
        }

        public void BuyBoosterItem(int price)
        {
            int currentGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100);
            if (currentGold >= price)
            {
                currentGold -= price;
                PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), currentGold);
                PlayerPrefs.Save();
                UpdateUserBar();
                Debug.Log("GÃ¼Ã§lendirici alÄ±ndÄ±! Kalan AltÄ±n: " + currentGold);
            }
            else
            {
                Debug.Log("Yetersiz altÄ±n! Gerekli: " + price);
            }
        }

        public void BuyChestItem(int price)
        {
            int currentGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100);
            if (currentGold >= price)
            {
                currentGold -= price;
                PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), currentGold);
                PlayerPrefs.Save();
                UpdateUserBar();
                Debug.Log("SandÄ±k aÃ§Ä±ldÄ±! Kalan AltÄ±n: " + currentGold);
            }
            else
            {
                Debug.Log("Yetersiz altÄ±n! Gerekli: " + price);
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
            if (mainMenuPanel != null) mainMenuPanel.SetActive(mainMenuPanel == panelToShow);
            if (storePanel != null) storePanel.SetActive(storePanel == panelToShow);
            if (leaderboardPanel != null) leaderboardPanel.SetActive(leaderboardPanel == panelToShow);
            if (achievementsPanel != null) achievementsPanel.SetActive(achievementsPanel == panelToShow);
            if (settingsPanel != null) settingsPanel.SetActive(settingsPanel == panelToShow);

            // Close any open popups when switching panels
            CloseModesPopup();
            CloseCategoryPopup();
            CloseGameSetupPopup();

            // Toggle User Bar and Gold Panel (Liderlikte gÃ¶zÃ¼kmeyecek)
            if (userBar != null)
            {
                userBar.SetActive(panelToShow != leaderboardPanel);
            }
            Transform goldPanel = transform.Find("Panels/GoldPanel");
            if (goldPanel != null)
            {
                goldPanel.gameObject.SetActive(panelToShow != leaderboardPanel);
            }
            Transform avatarPanel = transform.Find("Panels/AvatarPanel");
            if (avatarPanel != null)
            {
                avatarPanel.gameObject.SetActive(panelToShow != leaderboardPanel);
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
