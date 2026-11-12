using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public class StoreTabManager : MonoBehaviour
    {
        public GameObject[] pages; // 0: Joker, 1: Güçlendirme, 2: Sandık, 3: Altın
        public Button[] tabButtons;

        private void Start()
        {
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i; // capture index for closure
                tabButtons[i].onClick.AddListener(() => SwitchTab(index));
            }
            // Show default tab
            SwitchTab(0);
        }

        public void SwitchTab(int index)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] != null)
                {
                    pages[i].SetActive(i == index);
                }
            }
            
            // Rebuild layouts after switching
            Canvas.ForceUpdateCanvases();
            if (pages[index] != null)
            {
                foreach (var layout in pages[index].GetComponentsInChildren<LayoutGroup>(true))
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(layout.GetComponent<RectTransform>());
                }
            }
        }
    }
}
