using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class BoosterShopView : MonoBehaviour
    {
        private sealed class Offer
        {
            public BoosterKind kind;
            public Button iconButton;
            public TextMeshProUGUI priceLabel;
            public TextMeshProUGUI stockLabel;
        }

        private readonly List<Offer> offers = new List<Offer>();
        private MainMenuUIManager menu;
        private StoreProductInfo details;
        private Offer selected;
        private int displayedSeconds;
        private BoosterKind displayedActive;

        internal void Initialize(MainMenuUIManager owner, StoreProductInfo productInfo)
        {
            if (menu != null) return;
            menu = owner;
            details = productInfo;
            foreach (BoosterKind kind in Enum.GetValues(typeof(BoosterKind)))
            {
                var product = BoosterInventory.GetProduct(kind);
                if (product == null) continue;

                var tile = transform.Find(kind.ToString()) ?? transform.Find(product.Name);
                var icon = tile?.Find("Icon")?.GetComponent<Button>();
                var price = tile?.Find("Price or Remaining Time")?.GetComponent<Button>();
                var stockLabel = icon?.transform.Find("Stock Count")?.GetComponent<TextMeshProUGUI>();
                var priceLabel = price == null ? null : price.GetComponentInChildren<TextMeshProUGUI>(true);
                if (icon == null || price == null || stockLabel == null || priceLabel == null)
                {
                    Debug.LogWarning($"Güçlendirici kutusu eksik: {kind}", this);
                    continue;
                }

                var offer = new Offer { kind = kind, iconButton = icon, priceLabel = priceLabel, stockLabel = stockLabel };
                offers.Add(offer);
                icon.onClick.AddListener(() => Open(offer));
                price.onClick.AddListener(() => OnPricePressed(offer));
            }
            Refresh();
        }

        private void OnEnable()
        {
            selected = null;
            if (menu != null) Refresh();
        }

        private void OnDisable() => selected = null;

        private void Update()
        {
            if (menu == null) return;
            BoosterKind active = BoosterInventory.GetActive(out int seconds);
            if (seconds != displayedSeconds || active != displayedActive) Refresh();
        }

        private void Open(Offer offer)
        {
            if (details == null) return;
            selected = offer;
            var product = BoosterInventory.GetProduct(offer.kind);
            details.Open(offer.iconButton.image.sprite, product.Name, product.Effect, BoosterInventory.GetStock(offer.kind), () => Activate(offer));
            Refresh();
        }

        private void OnPricePressed(Offer offer)
        {
            if (BoosterInventory.GetActive(out _) == offer.kind)
            {
                Open(offer);
                return;
            }

            bool bought = BoosterInventory.TryBuy(offer.kind);
            menu.ReportStorePurchase(BoosterInventory.GetProduct(offer.kind).Name, bought);
            Refresh();
        }

        private void Activate(Offer offer)
        {
            if (!BoosterInventory.TryActivate(offer.kind)) return;
            GameFeedback.Play(GameFeedback.Sound.Activate);
            details.SetStatus("Güçlendirici etkinleştirildi.");
            Refresh();
        }

        private void Refresh()
        {
            displayedActive = BoosterInventory.GetActive(out displayedSeconds);
            string remaining = displayedActive == BoosterKind.None ? "" : BoosterInventory.FormatRemaining(displayedSeconds);
            foreach (Offer offer in offers)
            {
                offer.stockLabel.text = StoreProductInfo.FormatQuantity(BoosterInventory.GetStock(offer.kind));
                bool active = offer.kind == displayedActive;
                offer.priceLabel.text = active ? remaining : BoosterInventory.GetProduct(offer.kind).Price.ToString();
                offer.priceLabel.color = active ? new Color32(220, 255, 130, 255) : Color.white;
            }

            if (selected == null || details == null || !details.IsOpen) return;
            int stock = BoosterInventory.GetStock(selected.kind);
            string actionLabel = selected.kind == displayedActive ? remaining :
                displayedActive == BoosterKind.None ? "ETKİNLEŞTİR" : "BİRİ ETKİN";
            details.SetAction(stock, actionLabel, stock > 0 && displayedActive == BoosterKind.None);
        }
    }
}