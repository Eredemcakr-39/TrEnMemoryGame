using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [Header("Panel Ayarlar�")]
    public GameObject mainMenuPanel;
    public GameObject leaderboardPanel;
    public GameObject marketPanel;

    [Header("Liderlik Tablosu Verileri")]
    public TextMeshProUGUI[] scoreTexts;

    [Header("Ekonomi ve Market")]
    public TextMeshProUGUI[] goldTexts;
    private int _currentGold = 0;

    private void Start()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        if (marketPanel != null) marketPanel.SetActive(false);

        LoadGold();
    }

    private void Update()
    {
        // GEL��T�R�C� H�LES�: 'G' Tu�u ile 1000 Alt�n Ekleme
        if (Input.GetKeyDown(KeyCode.G))
        {
            _currentGold += 1000;
            PlayerPrefs.SetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), _currentGold);
            UpdateGoldUI();
            Debug.Log("Hile kullan�ld�: 1000 Alt�n Eklendi!");
        }
    }

    // ==========================================
    // EKONOM� S�STEM�
    // ==========================================
    private void LoadGold()
    {
        _currentGold = PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold"), 100);
        UpdateGoldUI();
    }

    private void UpdateGoldUI()
    {
        foreach (var textObj in goldTexts)
        {
            if (textObj != null) textObj.text = _currentGold.ToString();
        }
    }

    // ==========================================
    // OYUN MODU & PANEL GE���LER�
    // ==========================================
    public void PlayClassicMode() { PlayerPrefs.SetString("GameMode", "Classic"); SceneManager.LoadScene("GameScene"); }
    public void PlayTimerMode() { PlayerPrefs.SetString("GameMode", "TimeAttack"); SceneManager.LoadScene("GameScene"); }
    public void PlayCompetitiveMode() { PlayerPrefs.SetString("GameMode", "Competitive"); SceneManager.LoadScene("GameScene"); }

    public void OpenLeaderboard()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(true);

        for (int i = 0; i < scoreTexts.Length; i++)
        {
            int savedScore = PlayerPrefs.GetInt("HighScore" + (i + 1), 0);
            if (scoreTexts[i] != null) scoreTexts[i].text = (i + 1) + ". SIRA: " + savedScore + " PUAN";
        }
    }
    public void CloseLeaderboard() { if (leaderboardPanel != null) leaderboardPanel.SetActive(false); if (mainMenuPanel != null) mainMenuPanel.SetActive(true); }

    public void OpenMarket()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (marketPanel != null) marketPanel.SetActive(true);
        UpdateGoldUI();
    }
    public void CloseMarket() { if (marketPanel != null) marketPanel.SetActive(false); if (mainMenuPanel != null) mainMenuPanel.SetActive(true); }

    // ==========================================
    // MARKET VE JOKER S�STEM� (EVRENSEL ALTYAPI)
    // ==========================================

    private void BuyJoker(string jokerKey, int price, string jokerName)
    {
        string goldKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey("TotalGold");
        int currentGold = PlayerPrefs.GetInt(goldKey, 100);

        if (currentGold >= price)
        {
            _currentGold = currentGold - price;
            PlayerPrefs.SetInt(goldKey, _currentGold);

            string inventoryKey = TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(jokerKey);
            int currentJokerCount = PlayerPrefs.GetInt(inventoryKey, 0);
            PlayerPrefs.SetInt(inventoryKey, currentJokerCount + 1);

            TrEnMemoryGame.UI.AchievementManager.AddProgress("Ach_JokerBuys");

            UpdateGoldUI();
            var uiManager = FindObjectOfType<TrEnMemoryGame.UI.MainMenuUIManager>();
            if (uiManager != null) uiManager.ShowPurchaseFeedback();
            Debug.Log("Sat�n Al�nd�: " + jokerName + " | Kalan Alt�n: " + _currentGold + " | Envanterdeki " + jokerName + " Say�s�: " + (currentJokerCount + 1));
        }
        else
        {
            Debug.Log("Yeterli alt�n�n�z yok! Gereken: " + price + " Alt�n.");
        }
    }

    // ----------------------------------------------------------------------------------
    // JOKER SATIN ALMA BUTONLARI
    // �simlerin yan�ndaki say�lar belirledi�im �rnek fiyatlard�r, istersen de�i�tirebilirsin.
    // ----------------------------------------------------------------------------------

    // 1. Ekstra Zaman (Daha �nce ekledi�imiz)
    public void ButtonBuy_ExtraTime() { BuyJoker("Joker_ExtraTime", 50, "Ekstra Zaman"); }

    // 2. K�sa S�reli Haf�za (T�m kartlar 2-3 sn a��l�r)
    public void ButtonBuy_Memory() { BuyJoker("Joker_Memory", 100, "K�sa S�reli Haf�za"); }

    // 3. Do�ruyu G�ster (Se�ilen kart�n e�ini parlat�r)
    public void ButtonBuy_Hint() { BuyJoker("Joker_Hint", 75, "Do�ruyu G�ster"); }

    // 4. Yapay Zeka Yard�m� (Otomatik 1 e�le�me yapar)
    public void ButtonBuy_AI() { BuyJoker("Joker_AI", 150, "Yapay Zeka Yard�m�"); }

    // 5. Yar� A� (2 kart� kal�c� olarak a��k b�rak�r)
    public void ButtonBuy_HalfOpen() { BuyJoker("Joker_HalfOpen", 120, "Yar� A�"); }

    // 6. Combo �arpan� (10 saniye boyunca 2x puan)
    public void ButtonBuy_DoubleScore() { BuyJoker("Joker_DoubleScore", 80, "Combo �arpan�"); }

    // 7. Riskli Joker (%50 ihtimalle 2 e�le�me verir, %50 ihtimalle kartlar� kar��t�r�r)
    public void ButtonBuy_Risk() { BuyJoker("Joker_Risk", 60, "Riskli Joker"); }
}