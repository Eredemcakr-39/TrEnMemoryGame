using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace TrEnMemoryGame.UI
{
    public class CategoryScroller : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        public ScrollRect scrollRect;
        public RectTransform contentPanel;
        public float snapSpeed = 10f;
        
        private RectTransform[] items;
        private CanvasGroup[] canvasGroups;
        private bool isDragging;
        private int closestItemIndex = 0;

        void Start()
        {
            if (scrollRect == null) scrollRect = GetComponent<ScrollRect>();
            if (contentPanel == null && scrollRect != null) contentPanel = scrollRect.content;

            SetupItems();
        }

        public void SetupItems()
        {
            if (contentPanel == null) return;

            items = new RectTransform[contentPanel.childCount];
            canvasGroups = new CanvasGroup[contentPanel.childCount];

            for (int i = 0; i < contentPanel.childCount; i++)
            {
                items[i] = contentPanel.GetChild(i) as RectTransform;
                canvasGroups[i] = items[i].GetComponent<CanvasGroup>();
                if (canvasGroups[i] == null)
                {
                    canvasGroups[i] = items[i].gameObject.AddComponent<CanvasGroup>();
                }
            }
        }

        void Update()
        {
            if (items == null || items.Length == 0) return;

            float minDistance = float.MaxValue;

            // Find closest item using world position relative to scrollrect center
            for (int i = 0; i < items.Length; i++)
            {
                float distance = Mathf.Abs(scrollRect.transform.position.y - items[i].position.y);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    closestItemIndex = i;
                }
            }

            // Animate scale and alpha
            for (int i = 0; i < items.Length; i++)
            {
                Vector3 targetScale = (i == closestItemIndex) ? new Vector3(1.8f, 1.1f, 1f) : new Vector3(0.8f, 0.8f, 1f);
                float targetAlpha = (i == closestItemIndex) ? 1.0f : 0.4f;

                items[i].localScale = Vector3.Lerp(items[i].localScale, targetScale, Time.deltaTime * 10f);
                if (canvasGroups[i] != null)
                {
                    canvasGroups[i].alpha = Mathf.Lerp(canvasGroups[i].alpha, targetAlpha, Time.deltaTime * 10f);
                }
            }

            // Snap mechanics
            if (!isDragging)
            {
                // Calculate precise offset required to center the closest item
                Vector2 viewportCenter = scrollRect.viewport != null ? scrollRect.viewport.position : scrollRect.transform.position;
                Vector2 itemCenter = items[closestItemIndex].position;
                
                // We only want to move in the Y axis
                float distanceY = viewportCenter.y - itemCenter.y;
                
                if (Mathf.Abs(distanceY) > 0.01f) // Convert to local anchored shift
                {
                    Vector2 newPos = contentPanel.anchoredPosition;
                    // Because distance is in world space, we must adjust it relative to content scale.
                    // But in a simple UI, adding distanceY to anchoredPosition.y works smoothly over Lerp
                    // A more accurate way:
                    newPos.y += distanceY * Time.deltaTime * snapSpeed;
                    contentPanel.anchoredPosition = newPos;
                }
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            isDragging = true;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            isDragging = false;
        }

        public string GetSelectedCategory()
        {
            if (items != null && items.Length > 0)
            {
                return items[closestItemIndex].gameObject.name;
            }
            return "Karisik";
        }
    }
}
