using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class BubbleToggleSwitch : MonoBehaviour
    {
        [SerializeField] private Image trackImage;
        [SerializeField] private RectTransform knobRect;
        [SerializeField] private Image knobImage;
        [SerializeField] private Sprite trackOnSprite;
        [SerializeField] private Sprite trackOffSprite;
        [SerializeField] private float knobTravelX = 24f;
        [SerializeField] private Color knobOnColor = Color.white;
        [SerializeField] private Color knobOffColor = new Color32(195, 224, 238, 230);

        private Button button;
        private bool isOn = true;

        public event Action<bool> OnValueChanged;

        public bool IsOn => isOn;

        private void Awake()
        {
            button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }
        }

        private void OnDestroy()
        {
            if (knobRect != null) knobRect.DOKill();
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        public void SetValue(bool value, bool animate)
        {
            isOn = value;
            ApplyVisual(animate);
        }

        private void HandleClick()
        {
            isOn = !isOn;
            ApplyVisual(animate: true);
            OnValueChanged?.Invoke(isOn);
        }

        private void ApplyVisual(bool animate)
        {
            if (trackImage != null)
            {
                Sprite targetSprite = isOn ? trackOnSprite : trackOffSprite;
                if (targetSprite != null) trackImage.sprite = targetSprite;
                trackImage.color = Color.white;
            }

            if (knobImage != null)
            {
                knobImage.color = isOn ? knobOnColor : knobOffColor;
            }

            if (knobRect == null) return;

            float targetX = isOn ? knobTravelX : -knobTravelX;
            knobRect.DOKill();
            if (animate && isActiveAndEnabled)
            {
                knobRect.DOAnchorPosX(targetX, 0.18f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
                knobRect.localScale = Vector3.one * 0.9f;
                knobRect.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            }
            else
            {
                knobRect.anchoredPosition = new Vector2(targetX, knobRect.anchoredPosition.y);
                knobRect.localScale = Vector3.one;
            }
        }
    }
}
