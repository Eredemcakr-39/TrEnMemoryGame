using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class PearlShopView : MonoBehaviour
    {
        [Serializable]
        private sealed class Pack
        {
            [Min(1)] public int pearls;
            [Min(1)] public int price;
            public TextMeshProUGUI quantityLabel;
            public TextMeshProUGUI priceLabel;
            public Button buyButton;
            public Button cardButton;
        }

        [Serializable]
        private sealed class RealMoneyOffer
        {
            public string productId;
            public string priceText;
            public TextMeshProUGUI priceLabel;
            public Button buyButton;
            public Button cardButton;
        }

        [SerializeField] private Pack[] packs;
        [SerializeField] private RealMoneyOffer[] realMoneyOffers;
        [SerializeField] private TextMeshProUGUI feedback;
        [SerializeField] private ScrollRect scrollRect;
        private MainMenuUIManager menu;
        private Tween feedbackTimeout;

        internal void Initialize(MainMenuUIManager owner)
        {
            if (menu != null) return;
            menu = owner;

            if (packs != null)
            {
                foreach (var pack in packs)
                {
                    if (pack == null) continue;
                    var captured = pack;
                    if (captured.quantityLabel != null) captured.quantityLabel.text = captured.pearls.ToString();
                    if (captured.priceLabel != null) captured.priceLabel.text = captured.price.ToString();
                    if (captured.buyButton != null) captured.buyButton.onClick.AddListener(() => Buy(captured));
                    if (captured.cardButton != null) captured.cardButton.onClick.AddListener(() => Buy(captured));
                }
            }

            if (realMoneyOffers != null)
            {
                foreach (var offer in realMoneyOffers)
                {
                    if (offer == null) continue;
                    if (offer.priceLabel != null && !string.IsNullOrEmpty(offer.priceText))
                        offer.priceLabel.text = offer.priceText;
                    if (offer.buyButton != null)
                        offer.buyButton.onClick.AddListener(OnRealMoneyOfferPressed);
                    if (offer.cardButton != null)
                        offer.cardButton.onClick.AddListener(OnRealMoneyOfferPressed);
                }
            }
        }

        private void OnEnable()
        {
            if (scrollRect != null)
            {
                scrollRect.StopMovement();
                scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        internal void RevealPearlOffers()
        {
            if (scrollRect == null) return;
            var header = scrollRect.content.Find("Header_İNCİ PAKETLERİ") as RectTransform;
            if (header == null) return;

            Canvas.ForceUpdateCanvases();
            var content = scrollRect.content;
            RectTransform viewport = scrollRect.viewport != null ? scrollRect.viewport : (RectTransform)scrollRect.transform;
            float overflow = content.rect.height - viewport.rect.height;
            if (overflow <= 0f) return;
            float distance = content.rect.yMax - content.InverseTransformPoint(
                header.TransformPoint(new Vector3(0f, header.rect.yMax))).y;
            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1f - Mathf.Clamp01(distance / overflow);
        }

        private void Buy(Pack pack)
        {
            bool success = PearlWallet.TryBuy(pack.pearls, pack.price);
            if (success) menu.ShowPearlPurchase();
            GameFeedback.Play(success ? GameFeedback.Sound.Purchase : GameFeedback.Sound.Denied);

            ShowFeedback(success ? $"+{pack.pearls} inci hesabına eklendi." : "İnci almak için altının yetersiz.");
        }

        private void OnRealMoneyOfferPressed()
        {
            // TODO: Gerçek para ödeme / Unity IAP yönlendirmesini buraya ekleyin 
            GameFeedback.Play(GameFeedback.Sound.Activate);
            ShowFeedback("Ödeme sayfası yakında eklenecek.");
        }

        private void ShowFeedback(string message)
        {
            if (feedback == null) return;
            feedbackTimeout?.Kill();
            feedback.text = message;
            feedbackTimeout = DOVirtual.DelayedCall(2.6f, () =>
                {
                    if (feedback != null) feedback.text = "";
                })
                .SetUpdate(true).SetLink(gameObject);
        }

        private void OnDisable()
        {
            feedbackTimeout?.Kill();
            if (feedback != null) feedback.text = "";
        }
    }
}
