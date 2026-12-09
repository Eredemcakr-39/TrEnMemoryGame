using System;
using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    internal sealed class StoreProductInfo
    {
        private readonly GameObject panel;
        private readonly RectTransform content;
        private readonly Image icon;
        private readonly TextMeshProUGUI title;
        private readonly TextMeshProUGUI effect;
        private readonly TextMeshProUGUI stock;
        private readonly GameObject duration;
        private readonly TextMeshProUGUI status;
        private readonly Button actionButton;
        private readonly TextMeshProUGUI actionLabel;
        private Action onAction;
        private Tween opening;

        public StoreProductInfo(Transform root)
        {
            panel = root.gameObject;
            Transform card = root.Find("Popup Frame/Popup");
            content = (RectTransform)card.parent;
            icon = card.Find("Product Icon").GetComponent<Image>();
            title = card.Find("Name").GetComponent<TextMeshProUGUI>();
            effect = card.Find("Effect").GetComponent<TextMeshProUGUI>();
            stock = card.Find("Stock and Duration").GetComponent<TextMeshProUGUI>();
            duration = card.Find("Duration").gameObject;
            status = card.Find("Feedback").GetComponent<TextMeshProUGUI>();
            actionButton = card.Find("Activate").GetComponent<Button>();
            actionLabel = actionButton.GetComponentInChildren<TextMeshProUGUI>(true);
            actionButton.onClick.AddListener(() => onAction?.Invoke());
            card.Find("Close").GetComponent<Button>().onClick.AddListener(Close);
            Close();
        }

        public bool IsOpen => panel.activeSelf;

        public void Open(Sprite artwork, string name, string description, int inventory, Action action = null)
        {
            icon.sprite = artwork;
            title.text = name;
            effect.text = description;
            SetStock(inventory);
            duration.SetActive(action != null);
            status.text = "";
            onAction = action;
            actionButton.gameObject.SetActive(action != null);
            if (!panel.activeSelf)
            {
                content.localScale = Vector3.one * .95f;
                panel.SetActive(true);
                opening = content.DOScale(1f, .20f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(panel).OnKill(() => opening = null);
            }
        }

        public void SetAction(int inventory, string label, bool interactable)
        {
            SetStock(inventory);
            actionLabel.text = label;
            actionButton.interactable = interactable;
        }

        internal static string FormatQuantity(int amount) => $"×{amount.ToString("N0", CultureInfo.GetCultureInfo("tr-TR"))}";

        private void SetStock(int amount) => stock.text = $"Stok  {FormatQuantity(amount)}";

        public void SetStatus(string message) => status.text = message;

        public void Close()
        {
            onAction = null;
            opening?.Kill();
            opening = null;
            panel.SetActive(false);
            content.localScale = Vector3.one;
        }
    }
}