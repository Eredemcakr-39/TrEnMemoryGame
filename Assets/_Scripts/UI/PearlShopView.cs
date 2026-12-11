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
        }

        [SerializeField] private Pack[] packs;
        [SerializeField] private TextMeshProUGUI entryRule;
        [SerializeField] private TextMeshProUGUI feedback;
        private MainMenuUIManager menu;
        private Tween feedbackTimeout;

        internal void Initialize(MainMenuUIManager owner)
        {
            if (menu != null) return;
            menu = owner;
            entryRule.text = $"Rekabetçi maç başına {PearlWallet.CompetitiveEntryCost} inci";
            foreach (var pack in packs)
            {
                pack.quantityLabel.text = $"{pack.pearls} İNCİ";
                pack.priceLabel.text = $"{pack.price} ALTIN";
                pack.buyButton.onClick.AddListener(() => Buy(pack));
            }
        }

        private void Buy(Pack pack)
        {
            bool success = PearlWallet.TryBuy(pack.pearls, pack.price);
            if (success) menu.ShowPearlPurchase();
            GameFeedback.Play(success ? GameFeedback.Sound.Purchase : GameFeedback.Sound.Denied);

            feedbackTimeout?.Kill();
            feedback.text = success ? $"+{pack.pearls} inci hesabına eklendi." : "İnci almak için altının yetersiz.";
            feedbackTimeout = DOVirtual.DelayedCall(2.6f, () => feedback.text = "")
                .SetUpdate(true).SetLink(gameObject);
        }

        private void OnDisable()
        {
            feedbackTimeout?.Kill();
            if (feedback != null) feedback.text = "";
        }
    }
}
