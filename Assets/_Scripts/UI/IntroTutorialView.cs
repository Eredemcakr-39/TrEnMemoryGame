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
        internal enum Entry { NormalGame, Demo, AccountChoice, DemoReplay }
        private enum Step { Dealing, FirstPair, Collecting, AiJoker, MemoryJoker, OpeningCards, ExaminingCards, ClosingCards, FreePlay, Finished }

        internal const int PairCount = 6;
        private const string CompletedKey = "IntroDemoCompleted";
        private const string LegacyStateKey = "IntroDemoState";
        private const int LegacyCompleted = 2;
        private const string GuestName = "Misafir";
        private static Entry _requestedEntry;

        public GameObject instructions;
        public TextMeshProUGUI instructionsText;
        [SerializeField] private Button resumeButton;
        public GameObject accountOffer;
        [SerializeField] private TextMeshProUGUI accountOfferTitle;
        [SerializeField] private TextMeshProUGUI accountOfferMessage;
        [SerializeField] private GameObject googleButton;
        [SerializeField] private GameObject googleAvailability;
        public Button continueButton;
        public GameObject exitButton;

        private Button _aiButton;
        private Button _memoryButton;
        private Button connectPlayGames;
        private TrEnMemoryGame.Auth.PlayGamesServices.Choice saveChoice;
        private bool connecting;
        private Step _step;
        private bool _replay;

        private static bool HasCompletedDemo => PlayerPrefs.GetInt(CompletedKey) == 1;
        internal bool IsExaminingCards => _step == Step.ExaminingCards;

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
            resumeButton.gameObject.SetActive(false);
            accountOffer.SetActive(false);
            resumeButton.onClick.AddListener(AcknowledgePreview);
            continueButton.onClick.AddListener(ContinueToMenu);
            if (googleButton != null)
            {
                googleButton.SetActive(false);
                connectPlayGames = googleButton.GetComponent<Button>();
                if (connectPlayGames != null) connectPlayGames.onClick.AddListener(ConnectPlayGames);
            }
            if (googleAvailability != null) googleAvailability.SetActive(false);
        }

        internal static void RequestAccountOffer() => LoadIntro(HasCompletedDemo ? Entry.AccountChoice : Entry.Demo);
        internal static void RequestReplay() => LoadIntro(Entry.DemoReplay);

        private static void LoadIntro(Entry entry)
        {
            _requestedEntry = entry;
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

        internal void Begin(bool replay, Button aiButton, Button memoryButton)
        {
            _replay = replay;
            _aiButton = aiButton;
            _memoryButton = memoryButton;
            exitButton.SetActive(false);
            instructions.SetActive(true);
            ShowStep(Step.Dealing, "<b>DENİZDE İLK OYUN</b>\nAhtapot 12 kartı dağıtıyor…");
        }

        internal void BoardReady(List<Card> cards)
        {
            foreach (Card card in cards)
            {
                if (card.GetID() == 0) card.transform.localScale *= 1.13f;
            }

            ShowStep(Step.FirstPair, "<b>İLK ÇİFTİ BUL</b>\nBüyüyen iki karta dokun. Türkçe kelimeyi İngilizce karşılığıyla eşleştir.");
        }

        internal bool CanSelect(Card card) => _step == Step.FreePlay || (_step == Step.FirstPair && card.GetID() == 0);

        internal void PairMatched(int matches)
        {
            if (matches == 1)
                ShowStep(Step.Collecting, "<b>1 / 6 ÇİFT</b>\nAhtapot eşleşen kartları alıyor.");
            else if (_step == Step.FreePlay)
                ShowFreePlay(matches);
        }

        internal void PairCollected(int matches)
        {
            if (matches == 1)
                ShowStep(Step.AiJoker, "<b>YAPAY ZEKÂ EŞLEŞMESİ</b>\nAlttaki jokere dokun. Senin için bir çift bulacak.");
            else if (matches == 2)
                ShowStep(Step.MemoryJoker, "<b>TÜMÜNÜ AÇ</b>\nAlttaki jokere dokun ve kalan kartların yerini gör.");
        }

        internal bool TryUseAiJoker()
        {
            if (_step != Step.AiJoker) return false;
            ShowStep(Step.Collecting, "<b>2 / 6 ÇİFT</b>\nYapay zekâ bir çift buldu!");
            return true;
        }

        internal bool TryUseMemoryJoker()
        {
            if (_step != Step.MemoryJoker) return false;
            ShowStep(Step.OpeningCards, "<b>TÜMÜNÜ AÇ</b>\nKalan kartlar açılıyor…");
            return true;
        }

        internal void ExplainPreview()
        {
            ShowStep(Step.ExaminingCards, "<b>TÜMÜNÜ AÇ</b>\nKalan kartların yerini ezberle. Hazır olduğunda Devam’a dokun.");
        }

        private void AcknowledgePreview()
        {
            if (!IsExaminingCards) return;
            ShowStep(Step.ClosingCards, "<b>TÜMÜNÜ AÇ</b>\nKartlar kapanıyor…");
        }

        internal void ShowFreePlay(int matches)
        {
            ShowStep(Step.FreePlay, $"<b>{matches} / {PairCount} ÇİFT</b>\nKalan çiftleri kendin eşleştir.");
        }

        private void ShowStep(Step step, string message)
        {
            _step = step;
            instructionsText.text = message;
            _aiButton.gameObject.SetActive(step == Step.AiJoker);
            _memoryButton.gameObject.SetActive(step == Step.MemoryJoker);
            resumeButton.gameObject.SetActive(step == Step.ExaminingCards);
        }

        internal void FinishDemo()
        {
            _step = Step.Finished;
            if (!_replay) SaveCompletion();
            ShowAccountOffer(demoJustFinished: true);
        }

        internal void ShowAccountOffer(bool demoJustFinished = false)
        {
            exitButton.SetActive(false);
            instructions.SetActive(false);
            resumeButton.gameObject.SetActive(false);
            accountOfferTitle.text = demoJustFinished ? "DEMO TAMAMLANDI" : "OYUNA DEVAM ET";
            accountOfferMessage.text = "Misafir ilerlemesi bu cihazda saklanır.";
            if (_replay)
            {
                accountOfferMessage.text = "Altı çifti tamamladın!";
                continueButton.GetComponentInChildren<TextMeshProUGUI>(true).text = "ANA MENÜYE DÖN";
                googleButton.SetActive(false);
                googleAvailability.SetActive(false);
            }
            if (!_replay && connectPlayGames != null && TrEnMemoryGame.Auth.PlayGamesServices.Available)
            {
                googleButton.SetActive(true);
                SetChoiceButton(connectPlayGames, "GOOGLE PLAY GAMES’E BAĞLA");
                SetChoiceButton(continueButton, "MİSAFİR OLARAK DEVAM ET");
                PlaceChoice((RectTransform)googleButton.transform, .43f, .59f);
                PlaceChoice((RectTransform)continueButton.transform, .15f, .32f);
                RectTransform explanation = accountOfferMessage.rectTransform;
                explanation.anchorMin = new Vector2(.09f, .60f);
                explanation.anchorMax = new Vector2(.91f, .775f);
            }
            accountOffer.SetActive(true);
            accountOffer.transform.SetAsLastSibling();
        }

        private static void PlaceChoice(RectTransform rect, float bottom, float top)
        {
            rect.anchorMin = new Vector2(.13f, bottom);
            rect.anchorMax = new Vector2(.87f, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void SetChoiceButton(Button button, string label)
        {
            var text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = label;
        }

        private void ConnectPlayGames()
        {
            if (connecting) return;
            if (saveChoice != null)
            {
                var decision = saveChoice;
                saveChoice = null;
                decision.UseCloud();
                return;
            }

            connecting = true;
            accountOfferMessage.text = "Play Games ve bulut kaydı kontrol ediliyor…";
            TrEnMemoryGame.Auth.PlayGamesServices.Sync(
                () => this != null && accountOffer.activeInHierarchy,
                message =>
                {
                    connecting = false;
                    accountOfferMessage.text = message;
                    SetChoiceButton(connectPlayGames, "GOOGLE PLAY GAMES’E BAĞLA");
                    SetChoiceButton(continueButton, "MİSAFİR OLARAK DEVAM ET");
                },
                choice =>
                {
                    connecting = false;
                    saveChoice = choice;
                    accountOfferMessage.text = choice.Description;
                    var card = (RectTransform)accountOfferMessage.transform.parent;
                    card.anchorMin = new Vector2(card.anchorMin.x, .235f);
                    card.anchorMax = new Vector2(card.anchorMax.x, .765f);
                    PlaceChoice((RectTransform)googleButton.transform, .215f, .345f);
                    PlaceChoice((RectTransform)continueButton.transform, .055f, .185f);
                    RectTransform explanation = accountOfferMessage.rectTransform;
                    explanation.anchorMin = new Vector2(.105f, .387f);
                    explanation.anchorMax = new Vector2(.895f, .765f);
                    explanation.offsetMin = explanation.offsetMax = Vector2.zero;
                    accountOfferMessage.enableAutoSizing = true;
                    accountOfferMessage.fontSizeMin = 19;
                    SetChoiceButton(connectPlayGames, "BULUT KAYDINI KULLAN");
                    SetChoiceButton(continueButton, "CİHAZ KAYDINI KULLAN");
                },
                () =>
                {
                    SaveCompletion();
                    SceneManager.LoadScene("MenuScene");
                });
        }

        private void ContinueToMenu()
        {
            if (saveChoice != null)
            {
                var decision = saveChoice;
                saveChoice = null;
                connecting = true;
                decision.KeepDevice();
                return;
            }
            if (!_replay && string.IsNullOrEmpty(AuthManager.Instance.LoggedInEmail))
                AuthManager.Instance.LoginAsGuest();
            continueButton.interactable = false;
            SceneManager.LoadScene("MenuScene");
        }
    }
}

