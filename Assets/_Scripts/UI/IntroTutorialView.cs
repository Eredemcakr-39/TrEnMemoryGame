using System.Collections.Generic;
using TMPro;
using TrEnMemoryGame.Auth;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class IntroTutorialView : MonoBehaviour
    {
        internal enum Entry { NormalGame, Demo, AccountChoice }

        private const string CompletedKey = "IntroDemoCompleted";
        private const string LegacyStateKey = "IntroDemoState";
        private const int LegacyCompleted = 2;
        private const string GuestName = "Misafir";
        private static Entry _requestedEntry;

        public GameObject instructions;
        public TextMeshProUGUI instructionsText;
        public Button hintButton;
        public GameObject accountOffer;
        [SerializeField] private TextMeshProUGUI accountOfferTitle;
        public Button continueButton;
        public GameObject exitButton;

        private List<Card> _cards;
        private int _matches;
        private bool _hintUsed;

        private static bool HasCompletedDemo => PlayerPrefs.GetInt(CompletedKey) == 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEntry() => _requestedEntry = Entry.NormalGame;

        internal static bool RedirectFromMenu()
        {
            string email = AuthManager.Instance.LoggedInEmail;
            if (email == GuestName && !HasCompletedDemo && PlayerPrefs.GetInt(LegacyStateKey) == LegacyCompleted)
                SaveCompletion();

            if (string.IsNullOrEmpty(email) || (email == GuestName && !HasCompletedDemo))
            {
                RequestAccountOffer();
                return true;
            }

            return false;
        }

        private void Awake()
        {
            instructions.SetActive(false);
            accountOffer.SetActive(false);
            hintButton.onClick.AddListener(RevealLastPair);
            continueButton.onClick.AddListener(ContinueToMenu);
        }

        internal static void RequestAccountOffer()
        {
            _requestedEntry = HasCompletedDemo ? Entry.AccountChoice : Entry.Demo;
            SceneManager.LoadScene("GameScene");
        }

        internal static Entry TakeEntry()
        {
            Entry requested = _requestedEntry;
            ResetEntry();
            return requested;
        }

        private static void SaveCompletion()
        {
            PlayerPrefs.SetInt(CompletedKey, 1);
            PlayerPrefs.Save();
        }

        public void Begin()
        {
            exitButton.SetActive(false);
            instructions.SetActive(true);
            hintButton.gameObject.SetActive(false);
            instructionsText.text = "Kartlar dağıtılıyor…";
        }

        public void UpdateStep(int matches, List<Card> cards)
        {
            _cards = cards;
            _matches = matches;
            foreach (Card card in _cards)
            {
                bool highlighted = matches == 0 && card.GetID() == 0;
                card.transform.localScale = highlighted ? Vector3.one * 1.13f : Vector3.one;
            }

            hintButton.gameObject.SetActive(matches == 2);
            switch (matches)
            {
                case 0:
                    instructionsText.text = "1 / 3\nİlk çifti bulmak için büyüyen iki karta dokun.";
                    break;
                case 1:
                    instructionsText.text = "2 / 3\nŞimdi bir Türkçe kelimeyi İngilizce karşılığıyla eşleştir.";
                    break;
                case 2:
                    instructionsText.text = "3 / 3\nSon çift için ücretsiz ipucunu kullan.";
                    break;
            }
        }

        public bool CanSelect(Card card)
        {
            if (_matches == 0) return card.GetID() == 0;
            return _matches < 2 || _hintUsed;
        }

        private void RevealLastPair()
        {
            if (_cards == null || _matches != 2 || _hintUsed) return;
            _hintUsed = true;
            foreach (Card card in _cards)
            {
                if (card.cardButton.interactable) card.transform.localScale = Vector3.one * 1.13f;
            }
            hintButton.gameObject.SetActive(false);
            instructionsText.text = "3 / 3\nİpucuyla işaretlenen iki karta dokun.";
        }

        public void FinishDemo()
        {
            SaveCompletion();
            ShowAccountOffer(demoJustFinished: true);
        }

        public void ShowAccountOffer(bool demoJustFinished = false)
        {
            exitButton.SetActive(false);
            instructions.SetActive(false);
            accountOfferTitle.text = demoJustFinished ? "DEMO TAMAMLANDI" : "HESAP SEÇİMİ";
            accountOffer.SetActive(true);
            accountOffer.transform.SetAsLastSibling();
        }

        private void ContinueToMenu()
        {
            if (string.IsNullOrEmpty(AuthManager.Instance.LoggedInEmail))
                AuthManager.Instance.LoginAsGuest();
            SceneManager.LoadScene("MenuScene");
        }
    }
}
