using UnityEngine;

namespace TrEnMemoryGame.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class PortraitSafeArea : MonoBehaviour
    {
        [SerializeField] private RectTransform[] foreground;
        [SerializeField] private RectTransform[] fullBleed = new RectTransform[0];

        private Vector2[] originalMin;
        private Vector2[] originalMax;
        private Rect applied;
        private Vector2Int resolution;

        private void Awake()
        {
            originalMin = new Vector2[foreground.Length];
            originalMax = new Vector2[foreground.Length];
            for (int i = 0; i < foreground.Length; i++)
            {
                if (foreground[i] == null) continue;
                originalMin[i] = foreground[i].anchorMin;
                originalMax[i] = foreground[i].anchorMax;
            }
            ApplyIfChanged();
        }

        private void LateUpdate() => ApplyIfChanged();

        private void ApplyIfChanged()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            Rect safe = Screen.safeArea;
            Apply(safe, size);
        }

        private void Apply(Rect safe, Vector2Int size)
        {
            if (size.x <= 0 || size.y <= 0 || safe.width <= 0 || safe.height <= 0 ||
                (safe == applied && size == resolution)) return;
            resolution = size;
            applied = safe;

            var lower = new Vector2(safe.xMin / size.x, safe.yMin / size.y);
            var extent = new Vector2(safe.width / size.x, safe.height / size.y);
            for (int i = 0; i < foreground.Length; i++)
            {
                var target = foreground[i];
                if (target == null) continue;
                target.anchorMin = lower + Vector2.Scale(originalMin[i], extent);
                target.anchorMax = lower + Vector2.Scale(originalMax[i], extent);
            }

            var edgeMin = new Vector2(-lower.x / extent.x, -lower.y / extent.y);
            var edgeMax = new Vector2((1f - lower.x) / extent.x, (1f - lower.y) / extent.y);
            foreach (var backdrop in fullBleed)
            {
                if (backdrop == null) continue;
                backdrop.anchorMin = edgeMin;
                backdrop.anchorMax = edgeMax;
            }
        }
    }
}
