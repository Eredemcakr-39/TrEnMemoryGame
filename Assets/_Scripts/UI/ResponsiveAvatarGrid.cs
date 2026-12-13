using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GridLayoutGroup))]
    public sealed class ResponsiveAvatarGrid : MonoBehaviour
    {
        [SerializeField] private float cellHeightRatio = .89f;
        private GridLayoutGroup grid;

        private void Awake() => grid = GetComponent<GridLayoutGroup>();

        private void OnEnable() => FitColumns();

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled) FitColumns();
        }

        private void FitColumns()
        {
            if (grid == null) return;

            int columns = grid.constraintCount;
            float innerWidth = ((RectTransform)transform).rect.width - grid.padding.horizontal;
            float cellWidth = (innerWidth - grid.spacing.x * (columns - 1)) / columns;
            if (cellWidth <= 0f) return;

            Vector2 size = new Vector2(cellWidth, cellWidth * cellHeightRatio);
            if ((grid.cellSize - size).sqrMagnitude > .01f) grid.cellSize = size;
        }
    }
}

