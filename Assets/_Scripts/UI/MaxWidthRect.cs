using UnityEngine;

namespace TrEnMemoryGame.UI
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MaxWidthRect : MonoBehaviour
    {
        [SerializeField] private float maxWidth = 1020f;
        [SerializeField] private float widthFraction = 0.94f;

        private float lastParentWidth = -1f;

        private void Start() => Fit();

        private void OnEnable() => Fit();

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled) Fit();
        }

        private void LateUpdate()
        {
            if (!(transform.parent is RectTransform parent)) return;
            if (!Mathf.Approximately(parent.rect.width, lastParentWidth)) Fit();
        }

        public void FitNow() => Fit();

        private void Fit()
        {
            var rectTransform = (RectTransform)transform;
            if (!(rectTransform.parent is RectTransform parent)) return;

            float parentWidth = parent.rect.width;
            if (parentWidth <= 0f) return;

            lastParentWidth = parentWidth;
            rectTransform.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Horizontal,
                Mathf.Min(parentWidth * widthFraction, maxWidth));
        }
    }
}
