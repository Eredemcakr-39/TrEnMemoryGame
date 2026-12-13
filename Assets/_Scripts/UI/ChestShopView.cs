using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class ChestShopView : MonoBehaviour
    {
        private sealed class Offer
        {
            public ChestCatalog.Definition chest;
            public Sprite closed;
            public Sprite opened;
        }

        private static readonly Color DeepWater = new Color32(8, 36, 51, 255);
        private static readonly Color SeaGlass = new Color32(221, 248, 249, 255);

        private readonly Dictionary<string, Offer> offers = new Dictionary<string, Offer>();
        private MainMenuUIManager menu;
        private Offer selected;
        private GameObject popup;
        private GameObject odds;
        private GameObject result;
        private RectTransform hero;
        private Image closedChest;
        private Image openedChest;
        private Image glow;
        private Image[] sparks;
        private TextMeshProUGUI title;
        private TextMeshProUGUI subtitle;
        private TextMeshProUGUI status;
        private TextMeshProUGUI actionLabel;
        private GameObject costIcon;
        private TextMeshProUGUI rarityLabel;
        private Image rarityGlass;
        private Image[] oddsRows;
        private Image[] rarityChips;
        private TextMeshProUGUI[] probabilityLabels;
        private TextMeshProUGUI[] bundleLabels;
        private Image[] rewardRows;
        private Image[] rewardSparks;
        private TextMeshProUGUI[] wonLabels;
        private Button action;
        private Button close;
        private Button last;
        private Sequence opening;
        private Sequence reveal;

        internal void Initialize(MainMenuUIManager owner)
        {
            if (menu != null) return;
            menu = owner;
            var grid = transform.Find("ChestsGrid");
            if (grid == null || transform.Find("Chest Details") == null) return;

            BindPopup();
            foreach (var chest in ChestCatalog.All)
            {
                var tile = grid.Find(chest.Id)?.GetComponent<ChestStoreItem>();
                if (tile == null || tile.ChestId != chest.Id) continue;

                var art = tile.transform.Find("Icon").GetComponent<Button>();
                var price = tile.transform.Find("Price").GetComponent<Button>();
                Sprite popupClosed = tile.ClosedArtwork != null ? tile.ClosedArtwork : art.image.sprite;
                var offer = new Offer { chest = chest, closed = popupClosed, opened = tile.OpenedArtwork };
                offers.Add(chest.Id, offer);
                var nameLabel = tile.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
                if (nameLabel != null) nameLabel.text = chest.Name;
                price.GetComponentInChildren<TextMeshProUGUI>(true).text = chest.Price.ToString();
                art.onClick.AddListener(() => ShowDetails(offer));
                price.onClick.AddListener(() => ShowDetails(offer));
            }
            SetLastAvailable();
        }

        private void BindPopup()
        {
            popup = transform.Find("Chest Details").gameObject;
            Transform paper = popup.transform.Find("Frame/Paper");
            title = Label(paper, "Title");
            subtitle = Label(paper, "Subtitle");
            status = Label(paper, "Status");
            hero = (RectTransform)paper.Find("Artwork");
            closedChest = hero.Find("Closed").GetComponent<Image>();
            openedChest = hero.Find("Open").GetComponent<Image>();
            glow = paper.Find("Glow").GetComponent<Image>();
            Transform sparkRoot = paper.Find("Sparks");
            sparks = new Image[sparkRoot.childCount];
            for (int i = 0; i < sparks.Length; i++) sparks[i] = sparkRoot.GetChild(i).GetComponent<Image>();

            odds = paper.Find("Odds").gameObject;
            result = paper.Find("Receipt").gameObject;
            rarityLabel = Label(result.transform, "Rarity");
            rarityGlass = result.transform.Find("Rarity Glass").GetComponent<Image>();
            int tierCount = ChestCatalog.RarityNames.Length;
            oddsRows = new Image[tierCount];
            rarityChips = new Image[tierCount];
            probabilityLabels = new TextMeshProUGUI[tierCount];
            bundleLabels = new TextMeshProUGUI[tierCount];
            for (int i = 0; i < tierCount; i++)
            {
                Transform row = odds.transform.Find("Row " + i);
                oddsRows[i] = row.GetComponent<Image>();
                rarityChips[i] = row.Find("Rarity Chip").GetComponent<Image>();
                rarityChips[i].enabled = true;
                rarityChips[i].rectTransform.anchorMax = new Vector2(.31f, .90f);
                probabilityLabels[i] = Label(row, "Chance");
                probabilityLabels[i].rectTransform.anchorMax = new Vector2(.29f, .89f);
                probabilityLabels[i].alignment = TextAlignmentOptions.Center;
                bundleLabels[i] = Label(row, "Bundle");
            }

            rewardRows = new Image[4];
            rewardSparks = new Image[rewardRows.Length];
            wonLabels = new TextMeshProUGUI[rewardRows.Length];
            for (int i = 0; i < rewardRows.Length; i++)
            {
                Transform row = result.transform.Find("Reward " + i);
                rewardRows[i] = row.GetComponent<Image>();
                rewardSparks[i] = row.Find("Reward Spark").GetComponent<Image>();
                wonLabels[i] = Label(row, "Text");
            }

            close = paper.Find("Close").GetComponent<Button>();
            action = paper.Find("Action").GetComponent<Button>();
            actionLabel = action.GetComponentInChildren<TextMeshProUGUI>(true);
            costIcon = action.transform.Find("Gold Cost Icon")?.gameObject;
            Transform lastTr = transform.Find("Last Reward");
            last = lastTr != null ? lastTr.GetComponent<Button>() : null;
            action.onClick.AddListener(Confirm);
            close.onClick.AddListener(Close);
            if (last != null) last.onClick.AddListener(ShowLast);
            popup.SetActive(false);
        }

        private static TextMeshProUGUI Label(Transform root, string path) =>
            root.Find(path).GetComponent<TextMeshProUGUI>();

        private void OnEnable()
        {
            if (last != null) SetLastAvailable();
        }

        private void OnDisable()
        {
            if (popup != null) Close();
        }

        private void SetLastAvailable()
        {
            if (last != null) last.gameObject.SetActive(ChestInventory.ReadLastReceipt() != null);
        }

        private void ShowDetails(Offer offer)
        {
            if (opening != null) return;
            selected = offer;
            SetArtwork(offer);
            title.text = offer.chest.Name;
            subtitle.text = offer.chest.Theme;
            actionLabel.text = offer.chest.Price.ToString();
            costIcon?.SetActive(true);
            status.text = "";
            close.interactable = true;
            action.interactable = true;
            popup.SetActive(true);
            odds.SetActive(true);
            result.SetActive(false);
            for (int i = 0; i < offer.chest.Outcomes.Count; i++)
            {
                var bundle = offer.chest.Outcomes[i];
                Color accent = ChestCatalog.RarityColors[i];
                oddsRows[i].color = RaritySurface(accent);
                rarityChips[i].color = Color.Lerp(DeepWater, accent, .24f);
                probabilityLabels[i].color = accent;
                probabilityLabels[i].text = $"{ChestCatalog.RarityNames[i]}\n%{bundle.Probability}";
                bundleLabels[i].color = DeepWater;
                string[] rewards = bundle.Describe();
                rewards[0] = $"<b>{rewards[0]}</b>";
                int firstLineCount = rewards.Length == 3 ? 1 : 2;
                bundleLabels[i].text = rewards.Length <= 2
                    ? string.Join("  ·  ", rewards)
                    : string.Join("  ·  ", rewards, 0, firstLineCount) + "\n" +
                        string.Join("  ·  ", rewards, firstLineCount, rewards.Length - firstLineCount);
            }
        }

        private void Confirm()
        {
            if (opening != null) return;
            if (result.activeSelf)
            {
                Close();
                return;
            }
            if (selected == null) return;

            if (!ChestInventory.TryOpen(selected.chest, out var receipt, out int afterCharge))
            {
                status.text = $"Eksik tutar: {selected.chest.Price - ChestInventory.Balance}";
                GameFeedback.Play(GameFeedback.Sound.Denied);
                return;
            }

            close.interactable = false;
            action.interactable = false;
            odds.SetActive(false);
            status.text = "";
            subtitle.text = "Sandık açılıyor…";
            actionLabel.text = "AÇILIYOR";
            menu.ShowChestCharge(afterCharge);
            GameFeedback.Play(GameFeedback.Sound.Purchase);
            AnimateOpening(selected, receipt);
        }

        private void SetArtwork(Offer offer)
        {
            hero.localScale = Vector3.one;
            hero.localRotation = Quaternion.identity;
            hero.anchoredPosition = Vector2.zero;
            openedChest.sprite = offer.opened;
            openedChest.color = new Color(1, 1, 1, 0);
            closedChest.sprite = offer.closed;
            closedChest.color = Color.white;
            glow.color = WithAlpha(offer.chest.Color, .47f);
            glow.rectTransform.localScale = Vector3.one;
            foreach (var spark in sparks) spark.gameObject.SetActive(false);
        }

        private void AnimateOpening(Offer offer, ChestInventory.Receipt receipt)
        {
            var chest = offer.chest;
            Color accent = ChestCatalog.RarityColors[receipt.rarity];
            if (GameFeedback.ReducedMotion)
            {
                openedChest.color = Color.white;
                closedChest.color = WithAlpha(Color.white, 0f);
                CompleteOpening(receipt, false);
                return;
            }
            Vector3 tilt = new Vector3(0, 0, chest.Rock);
            opening = DOTween.Sequence().SetUpdate(true).SetLink(popup);
            opening.Append(hero.DOScale(.90f, .18f).SetEase(Ease.InSine));
            opening.Join(hero.DOLocalRotate(tilt, .18f));
            opening.Join(glow.DOFade(.67f, .18f));
            opening.Append(hero.DOLocalRotate(-tilt, .14f));
            opening.Join(hero.DOScale(1.05f, .14f));
            opening.Append(hero.DOLocalRotate(Vector3.zero, .12f));

            opening.AppendCallback(() =>
            {
                GameFeedback.Play(GameFeedback.Sound.ChestLatch, volumeScale: .88f);
                glow.color = WithAlpha(accent, .93f);
            });
            opening.Append(hero.DOAnchorPosY(chest.Lift, .24f).SetEase(Ease.OutBack));
            opening.Join(hero.DOScale(1.16f, .24f).SetEase(Ease.OutBack));
            opening.Join(glow.rectTransform.DOScale(1.36f + receipt.rarity * .13f, .27f));
            opening.Join(glow.DOFade(.72f, .26f));
            opening.Join(openedChest.DOFade(1f, .15f));
            opening.Join(closedChest.DOFade(0f, .15f));
            AddSparks(opening, chest, receipt.rarity);
            opening.Append(hero.DOAnchorPosY(0f, .29f).SetEase(Ease.OutCubic));
            opening.Join(hero.DOScale(1.09f, .29f));
            opening.Join(glow.DOFade(.52f, .29f));
            if (receipt.rarity == 3)
            {
                opening.InsertCallback(.58f, () => GameFeedback.Play(GameFeedback.Sound.GameWin, volumeScale: .78f));
                opening.Insert(.53f, glow.DOFade(1f, .105f));
            }
            opening.OnComplete(() => CompleteOpening(receipt, true));
        }

        private void CompleteOpening(ChestInventory.Receipt receipt, bool animate)
        {
            opening = null;
            menu.ShowChestReward();
            GameFeedback.Play(receipt.rarity == 3 && !animate ? GameFeedback.Sound.GameWin :
                GameFeedback.Sound.GoldReward, vibrate: true);
            PresentReceipt(receipt, animate);
        }

        private void AddSparks(Sequence sequence, ChestCatalog.Definition chest, int rarity)
        {
            float start = .44f;
            int amount = Mathf.Min(sparks.Length, 7 + rarity * 2);
            for (int i = 0; i < amount; i++)
            {
                Image spark = sparks[i];
                float angle = (24f + 136f * i / Mathf.Max(1, amount - 1) + chest.Rock) * Mathf.Deg2Rad;
                float reach = (i % 2 == 0 ? 178f : 112f) + chest.Lift * 1.4f + rarity * 13f;
                Vector2 target = new Vector2(Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach * .70f);
                var rect = spark.rectTransform;
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one * (i % 3 == 0 ? .89f : .58f);
                rect.localRotation = Quaternion.Euler(0, 0, i * 23f);
                spark.color = WithAlpha(i % 3 == 0 ? Color.white : ChestCatalog.RarityColors[rarity], 0f);
                float delay = start + .024f * (i % 4);
                sequence.InsertCallback(delay, () => spark.gameObject.SetActive(true));
                sequence.Insert(delay, rect.DOAnchorPos(target, .48f).SetEase(Ease.OutQuart));
                sequence.Insert(delay, spark.DOFade(.94f, .10f));
                sequence.Insert(delay + .18f, spark.DOFade(0f, .31f));
            }
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static Color RaritySurface(Color accent) => Color.Lerp(SeaGlass, accent, .64f);

        private void PresentReceipt(ChestInventory.Receipt receipt, bool animate = false)
        {
            Color accent = ChestCatalog.RarityColors[receipt.rarity];
            Color surface = RaritySurface(accent);
            Color sparkColor = Color.Lerp(DeepWater, accent, .40f);
            glow.color = WithAlpha(accent, .52f);
            glow.rectTransform.localScale = Vector3.one * (1.36f + receipt.rarity * .13f);
            subtitle.text = "Açılış ödülleri";
            status.text = "";
            actionLabel.text = "TAMAM";
            costIcon?.SetActive(false);
            close.interactable = true;
            action.interactable = true;
            rarityLabel.text = $"{ChestCatalog.RarityNames[receipt.rarity]} PAKET  ·  %{receipt.chance}";
            rarityGlass.color = accent;
            rarityLabel.color = DeepWater;
            odds.SetActive(false);
            result.SetActive(true);
            foreach (var spark in sparks) spark.gameObject.SetActive(false);
            if (animate)
            {
                reveal = DOTween.Sequence().SetUpdate(true).SetLink(popup).OnKill(() => reveal = null);
                result.transform.localScale = Vector3.one * .95f;
                reveal.Insert(0f, result.transform.DOScale(1f, .28f).SetEase(Ease.OutBack));
            }

            for (int i = 0; i < wonLabels.Length; i++)
            {
                var row = rewardRows[i];
                bool hasReward = i < receipt.rewards.Length;
                row.gameObject.SetActive(hasReward);
                row.rectTransform.localScale = Vector3.one;
                if (!hasReward) continue;

                row.color = surface;
                rewardSparks[i].color = i == 0 ? Color.white : sparkColor;
                wonLabels[i].color = DeepWater;
                string amount = receipt.rewards[i] ?? "";
                const string legacyGoldSuffix = " Altın";
                wonLabels[i].text = i == 0 && amount.EndsWith(legacyGoldSuffix, System.StringComparison.OrdinalIgnoreCase)
                    ? amount.Substring(0, amount.Length - legacyGoldSuffix.Length)
                    : amount;

                if (animate)
                {
                    row.rectTransform.localScale = Vector3.one * .92f;
                    reveal.Insert(.05f * (i + 1), row.rectTransform.DOScale(1f, .23f).SetEase(Ease.OutBack));
                }
            }
            SetLastAvailable();
        }

        private void ShowLast()
        {
            var receipt = ChestInventory.ReadLastReceipt();
            if (opening != null || receipt == null || !offers.TryGetValue(receipt.chest, out var offer)) return;
            ShowDetails(offer);
            openedChest.color = Color.white;
            closedChest.color = Color.clear;
            PresentReceipt(receipt);
        }

        private void Close()
        {
            if (opening != null)
            {
                opening.Kill();
                opening = null;
                if (menu != null) menu.ShowChestReward();
            }
            reveal?.Kill();
            result.transform.localScale = Vector3.one;
            selected = null;
            popup.SetActive(false);
        }
    }
}