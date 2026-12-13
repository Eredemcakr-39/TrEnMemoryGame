using UnityEngine;

namespace TrEnMemoryGame.UI
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class PortraitPanelFit : MonoBehaviour
    {
        [SerializeField] private Vector2 usableSpace = Vector2.one;

        private Vector2 lastParentSize;

        private void Start() => Fit();

        private void OnEnable() => Fit();

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled) Fit();
        }

        private void LateUpdate()
        {
            if (!(transform.parent is RectTransform viewport)) return;
            if (viewport.rect.size != lastParentSize) Fit();
        }

        public void FitNow() => Fit();

        private void Fit()
        {
            var panel = (RectTransform)transform;
            if (!(panel.parent is RectTransform viewport)) return;

            lastParentSize = viewport.rect.size;
            Vector2 design = panel.rect.size;
            Vector2 available = Vector2.Scale(lastParentSize, usableSpace);
            if (design.x <= 0f || design.y <= 0f || available.x <= 0f || available.y <= 0f) return;

            float scale = Mathf.Min(1f, available.x / design.x, available.y / design.y);
            panel.localScale = Vector3.one * scale;
        }
    }
}

