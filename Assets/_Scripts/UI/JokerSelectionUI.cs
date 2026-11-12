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
        public Button[] upButtons;           // 3 Yukari buton
        public Button[] downButtons;         // 3 Asagi buton

        private int[] _slotSelections = new int[3];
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
            _slotSelections = new int[] { 0, 0, 0 };
            _selectedJokerIndices = new int[] { -1, -1, -1 };
            RefreshAllSlots();
        }

        public void Scroll(int slotIndex, int direction)
        {
            List<int> available = GetAvailableJokersForSlot(slotIndex);
            if (available.Count == 0) return;

            _slotSelections[slotIndex] += direction;

            if (_slotSelections[slotIndex] < 0)
                _slotSelections[slotIndex] = available.Count - 1;
            if (_slotSelections[slotIndex] >= available.Count)
                _slotSelections[slotIndex] = 0;

            _selectedJokerIndices[slotIndex] = available[_slotSelections[slotIndex]];
            RefreshAllSlots();
        }

        private List<int> GetAvailableJokersForSlot(int slotIndex)
        {
            List<int> available = new List<int>();
            for (int i = 0; i < allJokers.Count; i++)
            {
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

        private void RefreshAllSlots()
        {
            for (int s = 0; s < 3; s++)
            {
                List<int> available = GetAvailableJokersForSlot(s);
                if (available.Count == 0)
                {
                    if (slotImages != null && s < slotImages.Length && slotImages[s] != null)
                        slotImages[s].enabled = false;
                    if (slotLabels != null && s < slotLabels.Length && slotLabels[s] != null)
                        slotLabels[s].text = "-";
                    if (slotImages != null && s < slotImages.Length && slotImages[s] != null) {
                        Transform hideBadgeTrans = slotImages[s].transform.Find("Badge");
                        if (hideBadgeTrans != null) hideBadgeTrans.gameObject.SetActive(false);
                    }
                    _selectedJokerIndices[s] = -1;
                    continue;
                }

                if (_selectedJokerIndices[s] >= 0 && available.Contains(_selectedJokerIndices[s]))
                {
                    _slotSelections[s] = available.IndexOf(_selectedJokerIndices[s]);
                }
                else
                {
                    _slotSelections[s] = Mathf.Clamp(_slotSelections[s], 0, available.Count - 1);
                    _selectedJokerIndices[s] = available[_slotSelections[s]];
                }

                int realIdx = _selectedJokerIndices[s];
                JokerData jd = allJokers[realIdx];

                if (slotImages != null && s < slotImages.Length && slotImages[s] != null)
                {
                    slotImages[s].enabled = true;
                    slotImages[s].sprite = jd.icon;
                    slotImages[s].preserveAspect = true;
                }
                if (slotLabels != null && s < slotLabels.Length && slotLabels[s] != null)
                {
                    slotLabels[s].text = jd.label;
                }
                
                int count = PlayerPrefs.GetInt(jd.key, 0);
                Transform badgeTrans = slotImages[s].transform.Find("Badge");
                if (badgeTrans == null) {
                    GameObject badgeObj = new GameObject("Badge", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    badgeObj.transform.SetParent(slotImages[s].transform, false);
                    var badgeRt = badgeObj.GetComponent<RectTransform>();
                    badgeRt.anchorMin = new Vector2(0.65f, 0f);
                    badgeRt.anchorMax = new Vector2(1f, 0.35f);
                    badgeRt.offsetMin = Vector2.zero;
                    badgeRt.offsetMax = Vector2.zero;
                    var badgeImg = badgeObj.GetComponent<UnityEngine.UI.Image>();
                    badgeImg.color = new Color(0.9f, 0.15f, 0.15f, 1f);

                    GameObject badgeTxtObj = new GameObject("BadgeText", typeof(RectTransform));
                    badgeTxtObj.transform.SetParent(badgeObj.transform, false);
                    var badgeTxtRt = badgeTxtObj.GetComponent<RectTransform>();
                    badgeTxtRt.anchorMin = Vector2.zero;
                    badgeTxtRt.anchorMax = Vector2.one;
                    badgeTxtRt.offsetMin = Vector2.zero;
                    badgeTxtRt.offsetMax = Vector2.zero;
                    var badgeTxt = badgeTxtObj.AddComponent<TextMeshProUGUI>();
                    badgeTxt.fontSize = 20;
                    badgeTxt.fontStyle = FontStyles.Bold;
                    badgeTxt.alignment = TextAlignmentOptions.Center;
                    badgeTxt.color = Color.white;
                    badgeTrans = badgeObj.transform;
                }
                badgeTrans.gameObject.SetActive(true);
                var textComp = badgeTrans.GetChild(0).GetComponent<TextMeshProUGUI>();
                textComp.text = count.ToString();
            }
        }

        public string[] GetSelectedJokerKeys()
        {
            string[] keys = new string[3];
            for (int i = 0; i < 3; i++)
            {
                if (_selectedJokerIndices[i] >= 0 && _selectedJokerIndices[i] < allJokers.Count)
                    keys[i] = allJokers[_selectedJokerIndices[i]].key;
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
            }
            PlayerPrefs.Save();
        }
    }
}
