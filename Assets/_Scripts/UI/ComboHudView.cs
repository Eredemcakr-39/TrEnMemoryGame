using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class ComboHudView : MonoBehaviour
    {
        [SerializeField] private Image remainingFill;
        [SerializeField] private TMP_Text streakLabel;

        private static readonly Color32 Water = new Color32(58, 214, 222, 255);
        private static readonly Color32 Pearl = new Color32(255, 218, 128, 255);
        private int visibleStreak = -1;

        internal void AlignWithScore(RectTransform score)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = score.anchorMin;
            rect.anchorMax = score.anchorMax;
            rect.anchoredPosition = score.anchoredPosition - Vector2.up * 64f;
        }

        internal void Display(int streak, float seconds, float duration)
        {
            int count = Mathf.Max(1, streak);
            if (count != visibleStreak)
            {
                streakLabel.text = "x" + count;
                streakLabel.color = count > 1 ? (Color)Pearl : Color.white;
                visibleStreak = count;
            }

            remainingFill.color = seconds > 0f && seconds <= 1f ? Pearl : Water;
            remainingFill.fillAmount = seconds / duration;
        }
    }
}

