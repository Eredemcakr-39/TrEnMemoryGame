using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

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
    public float panelEntrySpeed = 3.2f;       // RaflarÃ„Â±n saÃ„Å¸dan soldan geliÃ…Å¸ sÃƒÂ¼resi

    [Header("UI")]
    public GameObject gameOverPanel;
    public TextMeshProUGUI resultText;
    public TextMeshProUGUI timerText;

    private Card _firstCard;
    private Card _secondCard;
    private bool _isProcessing = false;
    private int _totalPairs;
    private int _currentMatches;

    private string _currentMode;
    private float _timeLeft = 60f;
    private bool _isGameActive = false;
    private bool _isDealingCards = false;
    private bool _skipPanelAnimation = false; // RekabetÃƒÂ§i modda tur geÃƒÂ§iÃ…Å¸lerinde paneller animasyon yapmaz

    [Header("Joker ArayÃƒÂ¼zÃƒÂ¼")]
    public GameObject jokerListPanel;
    private bool _isJokerMenuOpen = false;
    public TextMeshProUGUI[] jokerBadgeTexts;
    
    [Header("SeÃƒÂ§ili Jokerler (Alt Bar)")]
    public Transform selectedJokerBar; // Oyun sahnesinin altÃ„Â±nda 3 joker ikonu gÃƒÂ¶sterecek panel
    public Sprite[] jokerBarSprites;   // Inspector'dan atanacak joker gÃƒÂ¶rselleri (sÃ„Â±rayla: ExtraTime, Memory, Hint, AI, HalfOpen, DoubleScore, Risk)
    
    private static readonly string[] _jokerBarKeys = {
        "Joker_ExtraTime", "Joker_Memory", "Joker_Hint", "Joker_AI",
        "Joker_HalfOpen", "Joker_DoubleScore", "Joker_Risk"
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

        _currentMode = PlayerPrefs.GetString("GameMode", "Classic");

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

        SetupSelectedJokerBar();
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
            if (!jokerMethods.ContainsKey(jokerKey)) continue;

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
            string capturedKey = jokerKey;
            System.Action action = jokerMethods[jokerKey];
            btn.onClick.AddListener(() => {
                action();
                RefreshSelectedJokerBadges();
            });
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

        if ((_currentMode == "TimeAttack" || _currentMode == "Competitive") && _isGameActive && !_isDealingCards)
        {
            _timeLeft -= Time.deltaTime;
            timerText.text = _timeLeft.ToString("F0");

            if (_timeLeft <= 0)
            {
                GameOver(false);
            }
        }
    }

    void StartGame(bool isNewRound = false)
    {
        StopAllCoroutines();
        _skipPanelAnimation = isNewRound; // Tur geÃƒÂ§iÃ…Å¸inde paneller yerinde kalsÃ„Â±n

        _isGameActive = true;
        _isDealingCards = false;
        _currentMatches = 0;
        PlayerPrefs.SetInt("CurrentMistakes", 0);
        PlayerPrefs.SetInt("CurrentCombo", 0);

        string catName = PlayerPrefs.GetString("SelectedCategory", "Karisik");
        TextAsset jsonAsset = Resources.Load<TextAsset>("Categories/" + catName);
        
        List<LevelData.WordPair> activePairs = new List<LevelData.WordPair>();
        
        if (jsonAsset != null)
        {
            CategoryDataList catData = JsonUtility.FromJson<CategoryDataList>(jsonAsset.text);
            if (catData != null && catData.wordPairs != null)
            {
                activePairs = catData.wordPairs;
            }
        }
        else if (levelData != null) 
        {
            activePairs = levelData.wordPairs;
        }

        for (int i = 0; i < activePairs.Count; i++)
        {
            LevelData.WordPair temp = activePairs[i];
            int randomIndex = Random.Range(i, activePairs.Count);
            activePairs[i] = activePairs[randomIndex];
            activePairs[randomIndex] = temp;
        }

        int selectedCardCount = PlayerPrefs.GetInt("SelectedCardCount", 12);
        int targetPairCount = selectedCardCount / 2;
        int pairCount = Mathf.Min(targetPairCount, activePairs.Count);
        _totalPairs = pairCount;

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
        List<CardData> deck = new List<CardData>();
        for (int i = 0; i < pairCount; i++)
        {
            var pair = activePairs[i];
            deck.Add(new CardData { id = deck.Count, word = pair.turkishWord, matchId = pair.GetHashCode() });
            deck.Add(new CardData { id = deck.Count, word = pair.englishWord, matchId = pair.GetHashCode() });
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
            newCardScript.Setup(deck[i].matchId, deck[i].word, this);
            allCards.Add(newCardScript);
            
            CanvasGroup cg = newCardScript.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 0f;
        }

        AdjustGridSize(deck.Count);
        
        StartCoroutine(DealCardsRoutine(allCards));
    }

    private void AdjustGridSize(int cardCount)
    {
        if (rowPanels == null || rowPanels.Length == 0) return;
        
        Canvas.ForceUpdateCanvases();
        
        int columns;
        if (cardCount == 20)      columns = 5;
        else                      columns = 4;
        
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

        // 1 frame bekle ki layout hesaplamalarÃ„Â± tamamlansÃ„Â±n
        Canvas.ForceUpdateCanvases();
        yield return new WaitForEndOfFrame();

        // 1. Aktif panellerin orijinal konumlarÃ„Â±nÃ„Â± kaydet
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

        // 6. Panelleri ekranÃ„Â±n dÃ„Â±Ã…Å¸Ã„Â±na Ã„Â±Ã…Å¸Ã„Â±nla sonra orijinal konumlarÃ„Â±na kaydÃ„Â±r
        float panelAnimDuration = panelEntrySpeed;

        if (_skipPanelAnimation)
        {
            // RekabetÃƒÂ§i mod tur geÃƒÂ§iÃ…Å¸i: paneller yerinde kalsÃ„Â±n, animasyon yapma
            for (int i = 0; i < activePanels.Count; i++)
            {
                activePanels[i].localPosition = originalLocalPositions[i];
            }
            yield return null; // Bir frame bekle
        }
        else
        {
            for (int i = 0; i < activePanels.Count; i++)
            {
                Vector3 offscreenPos = originalLocalPositions[i];
                // Ãƒâ€¡ift index paneller soldan, tek index paneller saÃ„Å¸dan gelir
                offscreenPos.x += (i % 2 == 0) ? -2500f : 2500f;
                
                activePanels[i].localPosition = offscreenPos;
                
                activePanels[i].DOLocalMoveX(originalLocalPositions[i].x, panelAnimDuration).SetEase(Ease.OutCubic);
            }

            yield return new WaitForSeconds(panelAnimDuration + 0.2f);
        }

        // 7. Kart daÃ„Å¸Ã„Â±tÃ„Â±m animasyonu
        float dealDuration = 0.9f;
        float dealDelay = 0.3f;

        for (int i = 0; i < newCards.Count; i++)
        {
            if (newCards[i] == null) continue;
            
            Card c = newCards[i];
            c.transform.SetAsLastSibling();
            
            CanvasGroup cg = c.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
            
            c.transform.DOMove(cardTargetWorldPositions[i], dealDuration).SetEase(Ease.OutCubic);
            
            yield return new WaitForSeconds(dealDelay);
        }

        yield return new WaitForSeconds(dealDuration - dealDelay);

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
    }

    public void CardClicked(Card clickedCard)
    {
        if (_isDealingCards || _isProcessing || clickedCard == _firstCard || !_isGameActive) return;

        clickedCard.OpenCard();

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
        yield return new WaitForSeconds(1f);

        if (_firstCard.GetID() == _secondCard.GetID())
        {
            _firstCard.Match();
            _secondCard.Match();
            _currentMatches++;
            TrEnMemoryGame.UI.AchievementManager.AddProgress("Ach_CardMatches", 1);

            if (_currentMode == "Competitive")
            {
                currentScore += (100 * scoreMultiplier); 
                UpdateScoreText();
            }

            int currentCombo = PlayerPrefs.GetInt("CurrentCombo", 0) + 1;
            PlayerPrefs.SetInt("CurrentCombo", currentCombo);
            if (currentCombo >= 5)
            {
                TrEnMemoryGame.UI.AchievementManager.AddProgress("Ach_x5Combos");
            }

            if (_currentMatches == _totalPairs)
            {
                if (_currentMode == "Competitive")
                {
                    currentScore += 250;
                    UpdateScoreText();
                    StartGame(true); // isNewRound = true: paneller animasyon yapmaz
                }
                else
                {
                    GameOver(true);
                }
            }
        }
        else
        {
            _firstCard.CloseCard();
            _secondCard.CloseCard();

            if (_currentMode == "Competitive")
            {
                currentScore -= 20;
                if (currentScore < 0) currentScore = 0;
                UpdateScoreText();
            }
            
            PlayerPrefs.SetInt("CurrentCombo", 0);
            int mistakes = PlayerPrefs.GetInt("CurrentMistakes", 0) + 1;
            PlayerPrefs.SetInt("CurrentMistakes", mistakes);
        }

        _firstCard = null;
        _secondCard = null;
        _isProcessing = false;
    }

    void GameOver(bool isWin)
    {
        if (isWin && PlayerPrefs.GetInt("CurrentMistakes", 0) == 0)
        {
            TrEnMemoryGame.UI.AchievementManager.AddProgress("Ach_FlawlessWins");
        }
        
        _isGameActive = false;

        int expGained = isWin ? 50 : 10;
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
        
        TrEnMemoryGame.UI.AchievementManager.AddProgress("Ach_GamesPlayed");
        if (isWin && _currentMode == "TimeAttack")
        {
            TrEnMemoryGame.UI.AchievementManager.AddProgress("Ach_TimeAttackWins");
        }

                // Rekabetci modda skoru her halukarda kaydet
        if (_currentMode == "Competitive")
        {
            SaveHighScore(currentScore);
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);

            if (resultText != null)
            {
                if (isWin)
                {
                    resultText.text = _currentMode == "Competitive" 
                        ? "TEBRİKLER!\nSKORUN: " + currentScore 
                        : "TEBRİKLER\nKAZANDIN";
                }
                else
                {
                    resultText.text = _currentMode == "Competitive" 
                        ? "SÜRE BİTTİ!\nSKORUN: " + currentScore 
                        : "SÜRE BİTTİ\nKAYBETTİN";
                }
            }
        }
    }

    public void RestartGame() 
    { 
        if (_currentMode == "Competitive") SaveHighScore(currentScore);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name); 
    }

    public void ReturnToMainMenu() 
    { 
        if (_currentMode == "Competitive") SaveHighScore(currentScore);
        SceneManager.LoadScene("MenuScene"); 
    }

    private void SaveHighScore(int newScore)
    {
        if (newScore <= 0) return;

        // Hesaba ozgu CompetitiveScore'u guncelle (en yuksek puani sakla)
        string compKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("CompetitiveScore");
        int existing = PlayerPrefs.GetInt(compKey, 0);
        if (newScore > existing)
        {
            PlayerPrefs.SetInt(compKey, newScore);
            PlayerPrefs.Save();
            Debug.Log($"[GameManager] Rekabetci Skor Kaydedildi: {newScore} (Anahtar: {compKey})");
        }

        // Eski global HighScore sistemini de koru (geri uyumluluk)
        for (int i = 1; i <= 5; i++)
        {
            int currentHighScore = PlayerPrefs.GetInt("HighScore" + i, 0);
            if (newScore > currentHighScore)
            {
                for (int j = 5; j > i; j--)
                    PlayerPrefs.SetInt("HighScore" + j, PlayerPrefs.GetInt("HighScore" + (j - 1), 0));
                PlayerPrefs.SetInt("HighScore" + i, newScore);
                PlayerPrefs.Save();
                break;
            }
        }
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

    private bool TryConsumeJoker(string jokerKey)
    {
        if (_isDealingCards) return false; // Kart daÃ„Å¸Ã„Â±tÃ„Â±lÃ„Â±rken joker kullanÃ„Â±lamaz
        int count = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(jokerKey), 0);
        if (count > 0)
        {
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(jokerKey), count - 1);
            PlayerPrefs.Save();
            RefreshSelectedJokerBadges();
            return true;
        }
        return false;
    }

    public void UseJoker_ExtraTime()
    {
        if (TryConsumeJoker("Joker_ExtraTime"))
        {
            _timeLeft += 15f; 
        }
    }

    public void UseJoker_Memory()
    {
        if (TryConsumeJoker("Joker_Memory")) StartCoroutine(MemoryJokerRoutine());
    }

    private IEnumerator MemoryJokerRoutine()
    {
        foreach (Card card in allCards)
        {
            if (card.cardButton.interactable && card.cardBack.activeSelf) card.OpenCard();
        }
        yield return new WaitForSeconds(2.5f);
        foreach (Card card in allCards)
        {
            if (card.cardButton.interactable && !card.isHalfOpen) card.CloseCard();
        }
    }

    public void UseJoker_Hint()
    {
        if (_firstCard != null) 
        {
            if (TryConsumeJoker("Joker_Hint")) StartCoroutine(HintJokerRoutine());
        }
    }

    private IEnumerator HintJokerRoutine()
    {
        Card matchCard = allCards.Find(c => c != _firstCard && c.GetID() == _firstCard.GetID() && c.cardButton.interactable);
        if (matchCard != null)
        {
            matchCard.transform.localScale = new Vector3(1.15f, 1.15f, 1.15f);
            yield return new WaitForSeconds(1.5f);
            matchCard.transform.localScale = Vector3.one;
        }
    }

    public void UseJoker_AI()
    {
        if (TryConsumeJoker("Joker_AI")) ApplyAIMatch();
    }

    private void ApplyAIMatch()
    {
        Card c1 = allCards.Find(c => c.cardButton.interactable && c.cardBack.activeSelf);
        if (c1 != null)
        {
            Card c2 = allCards.Find(c => c != c1 && c.GetID() == c1.GetID() && c.cardButton.interactable);
            if (c2 != null)
            {
                c1.OpenCard(); c2.OpenCard();
                c1.Match(); c2.Match();

                _currentMatches++; 

                if (_currentMode == "Competitive")
                {
                    currentScore += (100 * scoreMultiplier);
                    UpdateScoreText();
                }

                if (_currentMatches == _totalPairs)
                {
                    if (_currentMode == "Competitive")
                    {
                        currentScore += 250;
                        UpdateScoreText();
                        StartGame(true); // Tur geÃƒÂ§iÃ…Å¸i: paneller yerinde kalsÃ„Â±n
                    }
                    else
                    {
                        GameOver(true);
                    }
                }
            }
        }
    }

    public void UseJoker_HalfOpen()
    {
        if (TryConsumeJoker("Joker_HalfOpen"))
        {
            List<Card> closedCards = allCards.FindAll(c => c.cardButton.interactable && c.cardBack.activeSelf);

            if (closedCards.Count >= 2)
            {
                int rnd1 = Random.Range(0, closedCards.Count);
                int rnd2 = Random.Range(0, closedCards.Count);
                while (rnd1 == rnd2) rnd2 = Random.Range(0, closedCards.Count);

                Card c1 = closedCards[rnd1];
                Card c2 = closedCards[rnd2];

                if (c1.GetID() == c2.GetID())
                {
                    c1.OpenCard();
                    c2.OpenCard();
                    c1.Match();
                    c2.Match();

                    _currentMatches++; 

                    if (_currentMode == "Competitive")
                    {
                        currentScore += (100 * scoreMultiplier);
                        UpdateScoreText();
                    }

                    if (_currentMatches == _totalPairs)
                    {
                        if (_currentMode == "Competitive")
                        {
                            currentScore += 250;
                            UpdateScoreText();
                            StartGame(true); // Tur geÃƒÂ§iÃ…Å¸i: paneller yerinde kalsÃ„Â±n
                        }
                        else
                        {
                            GameOver(true);
                        }
                    }
                }
                else
                {
                    c1.SetHalfOpen();
                    c2.SetHalfOpen();
                }
            }
        }
    }

    public void UseJoker_DoubleScore()
    {
        if (TryConsumeJoker("Joker_DoubleScore")) StartCoroutine(DoubleScoreRoutine());
    }

    private IEnumerator DoubleScoreRoutine()
    {
        scoreMultiplier = 2; 
        yield return new WaitForSeconds(10f);
        scoreMultiplier = 1;
    }

    public void UseJoker_Risk()
    {
        if (TryConsumeJoker("Joker_Risk"))
        {
            int chance = Random.Range(0, 100);
            if (chance < 50)
            {
                ApplyAIMatch();
                ApplyAIMatch();
            }
            else
            {
                // KartlarÃ„Â± karÃ„Â±Ã…Å¸tÃ„Â±r: sibling index swap ile z-ekseni bozulmasÃ„Â±nÃ„Â± ÃƒÂ¶nle
                List<Card> activeCards = allCards.FindAll(c => c.cardButton.interactable);
                for (int i = 0; i < activeCards.Count; i++)
                {
                    int randomIndex = Random.Range(0, activeCards.Count);
                    if (i == randomIndex) continue;

                    Card cardA = activeCards[i];
                    Card cardB = activeCards[randomIndex];

                    // AynÃ„Â± parent iÃƒÂ§indeyse sibling index swap yap
                    if (cardA.transform.parent == cardB.transform.parent)
                    {
                        int sibA = cardA.transform.GetSiblingIndex();
                        int sibB = cardB.transform.GetSiblingIndex();
                        cardA.transform.SetSiblingIndex(sibB);
                        cardB.transform.SetSiblingIndex(sibA);
                    }
                    else
                    {
                        // FarklÃ„Â± panellerdeyse parent swap yap (pozisyon grid tarafÃ„Â±ndan ayarlanacak)
                        Transform parentA = cardA.transform.parent;
                        Transform parentB = cardB.transform.parent;
                        int sibA = cardA.transform.GetSiblingIndex();
                        int sibB = cardB.transform.GetSiblingIndex();

                        cardA.transform.SetParent(parentB, false);
                        cardB.transform.SetParent(parentA, false);
                        cardA.transform.SetSiblingIndex(sibB);
                        cardB.transform.SetSiblingIndex(sibA);
                    }
                }

                // Grid layoutlarÃ„Â± yeniden hesapla
                foreach (Transform panel in rowPanels)
                {
                    if (panel == null || !panel.gameObject.activeSelf) continue;
                    Transform gridArea = panel.Find("CardGridArea");
                    if (gridArea == null) gridArea = panel;
                    GridLayoutGroup g = gridArea.GetComponent<GridLayoutGroup>();
                    if (g != null) { g.enabled = false; g.enabled = true; }
                }
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
