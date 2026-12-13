using DG.Tweening;
using TMPro;
using UnityEngine;

namespace TrEnMemoryGame.UI
{
    public sealed class LeaderboardFilterBar : MonoBehaviour
    {
        private static readonly Color32 ActiveText = new Color32(255, 227, 137, 255);
        private static readonly Color32 InactiveText = new Color32(244, 253, 255, 255);

        [SerializeField] private RectTransform selection;
        [SerializeField] private TMP_Text[] labels;

        private Tween slide;
        private float position;

        internal void Select(int cardCount, bool animate)
        {
            if (selection == null || labels == null) return;

            int target = (CompetitiveScores.NormalizeCardCount(cardCount) - 12) / 4;
            for (int i = 0; i < labels.Length; i++)
                labels[i].color = i == target ? ActiveText : InactiveText;

            slide?.Kill();
            if (!animate || !isActiveAndEnabled || Mathf.Approximately(position, target))
            {
                MoveSelection(target);
                return;
            }

            slide = DOTween.To(() => position, MoveSelection, target, .26f)
                .SetEase(Ease.OutCubic).SetUpdate(true).OnKill(() => slide = null);
        }

        private void OnDisable() => slide?.Kill();

        private void MoveSelection(float value)
        {
            position = value;
            const float inset = .018f;
            float width = 1f / 3f;
            selection.anchorMin = new Vector2(value * width + inset, selection.anchorMin.y);
            selection.anchorMax = new Vector2((value + 1f) * width - inset, selection.anchorMax.y);
        }
    }
}
