using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace TrEnMemoryGame.UI
{
    public class JokerSelectionUI : MonoBehaviour
    {
        [System.Serializable]
        public class JokerData
        {
            public string key;      // "Joker_ExtraTime"
            public string label;    // "Ekstra Zaman"
            public Sprite icon;     // joker gorseli
        }

        [Header("Joker Listesi")]
        public List<JokerData> allJokers = new List<JokerData>();

        [Header("Slot Referanslari")]
        public Image[] slotImages;           // 3 Image
        public TextMeshProUGUI[] slotLabels; // 3 Text
        [SerializeField] private TextMeshProUGUI[] slotStockLabels;
        public Button[] upButtons;           // 3 Yukari buton
        public Button[] downButtons;         // 3 Asagi buton

        private string _gameMode = "Classic";
        private int[] _selectedJokerIndices = new int[] { -1, -1, -1 };

        private void Start()
        {
            for (int i = 0; i < 3; i++)
            {
                int slotIndex = i;
                if (upButtons != null && i < upButtons.Length && upButtons[i] != null)
                    upButtons[i].onClick.AddListener(() => Scroll(slotIndex, -1));
                if (downButtons != null && i < downButtons.Length && downButtons[i] != null)
                    downButtons[i].onClick.AddListener(() => Scroll(slotIndex, 1));
            }
        }

        private void OnEnable()
        {
            RestoreSelections();
        }

        public void SetGameMode(string mode)
        {
            _gameMode = mode;
            if (isActiveAndEnabled) RestoreSelections();
        }

        private string SlotKey(int slot) =>
            TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey($"Jokers_{_gameMode}_{slot}");

        private void RestoreSelections()
        {
            for (int i = 0; i < _selectedJokerIndices.Length; i++) _selectedJokerIndices[i] = -1;
            for (int slot = 0; slot < _selectedJokerIndices.Length; slot++)
            {
                string key = PlayerPrefs.GetString(SlotKey(slot), "");
                if (string.IsNullOrEmpty(key)) continue;
                int candidate = allJokers.FindIndex(joker => joker.key == key);
                if (GetAvailableJokersForSlot(slot).Contains(candidate))
                    _selectedJokerIndices[slot] = candidate;
            }
            RefreshAllSlots();
        }

        public void Scroll(int slotIndex, int direction)
        {
            List<int> available = GetAvailableJokersForSlot(slotIndex);
            if (available.Count == 0) return;

            int index = available.IndexOf(_selectedJokerIndices[slotIndex]);
            int nextIndex = (index + direction + available.Count) % available.Count;
            _selectedJokerIndices[slotIndex] = available[nextIndex];
            RefreshAllSlots();
        }

        private List<int> GetAvailableJokersForSlot(int slotIndex)
        {
            List<int> available = new List<int> { -1 };
            for (int i = 0; i < allJokers.Count; i++)
            {
                if (!CanSelect(allJokers[i])) continue;

                bool usedByOther = false;
                for (int s = 0; s < 3; s++)
                {
                    if (s != slotIndex && _selectedJokerIndices[s] == i)
                    {
                        usedByOther = true;
                        break;
                    }
                }
                if (!usedByOther) available.Add(i);
            }
            return available;
        }

        private bool CanSelect(JokerData joker)
        {
            return GameManager.IsJokerAllowedInMode(joker.key, _gameMode) && GetStock(joker) > 0;
        }

        private static int GetStock(JokerData joker)
        {
            return PlayerPrefs.GetInt(TrEnMemoryGame.Auth.AuthManager.GetAccountPrefKey(joker.key), 0);
        }

        private void RefreshAllSlots()
        {
            for (int s = 0; s < _selectedJokerIndices.Length; s++)
            {
                List<int> available = GetAvailableJokersForSlot(s);
                if (!available.Contains(_selectedJokerIndices[s]))
                    _selectedJokerIndices[s] = available.Count > 0 ? available[0] : -1;
            }

            for (int s = 0; s < 3; s++)
            {
                List<int> available = GetAvailableJokersForSlot(s);
                if (upButtons != null && s < upButtons.Length && upButtons[s] != null)
                    upButtons[s].interactable = available.Count > 1;
                if (downButtons != null && s < downButtons.Length && downButtons[s] != null)
                    downButtons[s].interactable = available.Count > 1;

                var image = slotImages != null && s < slotImages.Length ? slotImages[s] : null;
                var nameLabel = slotLabels != null && s < slotLabels.Length ? slotLabels[s] : null;
                var stockLabel = slotStockLabels != null && s < slotStockLabels.Length ? slotStockLabels[s] : null;
                bool hasJoker = _selectedJokerIndices[s] >= 0;
                if (image != null) image.enabled = hasJoker;
                if (stockLabel != null) stockLabel.gameObject.SetActive(hasJoker);
                if (!hasJoker)
                {
                    if (nameLabel != null) nameLabel.text = available.Count > 1 ? "BOŞ SLOT" : "STOK YOK";
                    continue;
                }

                JokerData joker = allJokers[_selectedJokerIndices[s]];
                if (image != null)
                {
                    image.sprite = joker.icon;
                    image.preserveAspect = true;
                }
                if (nameLabel != null) nameLabel.text = joker.label;
                if (stockLabel != null) stockLabel.text = StoreProductInfo.FormatQuantity(GetStock(joker));
            }
        }

        public string[] GetSelectedJokerKeys()
        {
            string[] keys = new string[3];
            for (int i = 0; i < 3; i++)
            {
                int index = _selectedJokerIndices[i];
                if (index >= 0 && index < allJokers.Count && CanSelect(allJokers[index]))
                    keys[i] = allJokers[index].key;
                else
                    keys[i] = "";
            }
            return keys;
        }

        public void SaveSelections()
        {
            string[] keys = GetSelectedJokerKeys();
            for (int i = 0; i < 3; i++)
            {
                PlayerPrefs.SetString("SelectedJoker_" + i, keys[i]);
                PlayerPrefs.SetString(SlotKey(i), keys[i]);
            }
            PlayerPrefs.Save();
        }
    }
}
