using DG.Tweening;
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
        [SerializeField] private TMP_Text notice;
        private Tween noticeTimeout;
        private int visibleStreak = -1;

        private RectTransform plate;
        private RectTransform viewport;
        private RectTransform scoreTarget;
        private float referenceHeight;

        private void Awake()
        {
            plate = (RectTransform)transform;
            viewport = plate.parent as RectTransform;
            var scaler = viewport != null ? viewport.GetComponent<CanvasScaler>() : null;
            referenceHeight = scaler != null ? scaler.referenceResolution.y : 1920f;
        }

        internal void AlignWithScore(RectTransform score)
        {
            scoreTarget = score;
            Position();
        }

        private void LateUpdate() => Position();

        private void Position()
        {
            if (viewport == null) return;

            Vector3 position = plate.localPosition;
            if (scoreTarget != null)
            {
                Vector3 scoreCenter = scoreTarget.TransformPoint(scoreTarget.rect.center);
                position = viewport.InverseTransformPoint(scoreCenter) - Vector3.up * 64f;
            }
            else
            {
                Rect bounds = viewport.rect;
                position.y = bounds.yMax - 280f;
            }

            if ((position - plate.localPosition).sqrMagnitude > .001f) plate.localPosition = position;
        }

        internal void ShowGain(int bonus)
        {
            if (bonus > 0) ShowNotice("+" + bonus);
        }

        internal void ShowNotice(string text)
        {
            if (notice == null) return;
            noticeTimeout?.Kill();
            notice.text = text;
            noticeTimeout = DOVirtual.DelayedCall(1.18f, () => notice.text = "", ignoreTimeScale: false)
                .SetLink(gameObject);
        }

        private void OnDisable()
        {
            noticeTimeout?.Kill();
            if (notice != null) notice.text = "";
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

