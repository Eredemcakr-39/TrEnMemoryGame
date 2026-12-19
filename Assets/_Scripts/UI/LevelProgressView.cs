using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class LevelProgressView : MonoBehaviour
    {
        [Serializable]
        private sealed class Bar
        {
            public Button button;
            public TMP_Text level;
            public TMP_Text experience;
            public Image fill;
            public GameObject gift;

            public void Refresh(int currentLevel, int xp, int required, float ratio, bool hasGift)
            {
                level.text = $"SEVİYE {currentLevel:N0}";
                experience.text = $"{xp:N0} / {required:N0} XP";
                fill.fillAmount = ratio;
                gift.SetActive(hasGift);
            }
        }

        [SerializeField] private Bar home;
        [SerializeField] private Bar statistics;
        [SerializeField] private Bar detail;
        [SerializeField] private GameObject overlay;
        [SerializeField] private Button backdrop;
        [SerializeField] private Button close;
        [SerializeField] private TMP_Text remainingLabel;
        [SerializeField] private TMP_Text nextLevelLabel;
        [SerializeField] private TMP_Text nextRewardLabel;
        [SerializeField] private TMP_Text nextRewardGold;
        [SerializeField] private Image nextRewardPearl;
        [SerializeField] private TMP_Text rewardTitle;
        [SerializeField] private TMP_Text rewardLabel;
        [SerializeField] private TMP_Text rewardGold;
        [SerializeField] private Image rewardPearl;
        [SerializeField] private TMP_Text claimLabel;
        [SerializeField] private Button claim;
        [SerializeField] private TMP_Text notice;

        private MainMenuUIManager menu;
        private int displayedRewardLevel;

        private void Awake()
        {
            menu = GetComponent<MainMenuUIManager>();
            home.button.onClick.AddListener(Open);
            statistics.button.onClick.AddListener(Open);
            backdrop.onClick.AddListener(Close);
            close.onClick.AddListener(Close);
            claim.onClick.AddListener(Claim);
        }

        private System.Collections.IEnumerator Start()
        {
            // Wait for menu navigation and account selection to settle.
            yield return null;
            Refresh();
            if (!PlayerProgress.TakeAnimationStart(out int level, out int xp) || GameFeedback.ReducedMotion)
                yield break;

            var saved = PlayerProfileView.ReadProgress();
            int gain = saved.Experience - xp;
            for (int i = level; i < saved.Level; i++) gain += PlayerProgress.RequiredFor(i);
            if (gain <= 0) yield break;
            float started = Time.unscaledTime;
            int shown = -1;
            while (home.button.isActiveAndEnabled && !overlay.activeSelf)
            {
                float t = (Time.unscaledTime - started) / 1.1f;
                if (t >= 1f) break;
                int amount = Mathf.FloorToInt(gain * Mathf.SmoothStep(0f, 1f, t));
                if (shown != amount)
                {
                    int current = level;
                    int value = xp + amount;
                    while (current < saved.Level && value >= PlayerProgress.RequiredFor(current))
                        value -= PlayerProgress.RequiredFor(current++);
                    int required = PlayerProgress.RequiredFor(current);
                    home.Refresh(current, value, required, (float)value / required, PlayerLevelRewards.NextUnclaimed <= current);
                    shown = amount;
                }
                yield return null;
            }
            Refresh();
        }

        internal void Refresh()
        {
            var progress = PlayerProfileView.ReadProgress();
            int unclaimed = PlayerLevelRewards.NextUnclaimed;
            bool gift = unclaimed <= progress.Level;
            home.Refresh(progress.Level, progress.Experience, progress.Required, progress.Ratio, gift);
            statistics.Refresh(progress.Level, progress.Experience, progress.Required, progress.Ratio, gift);
            if (!overlay.activeSelf) return;

            detail.Refresh(progress.Level, progress.Experience, progress.Required, progress.Ratio, false);
            remainingLabel.text = $"{progress.Remaining:N0} XP sonra seviye {progress.Level + 1:N0}";
            displayedRewardLevel = gift ? unclaimed : progress.Level + 1;
            rewardTitle.text = gift ? $"SEVİYE {unclaimed:N0} HEDİYESİ" : $"SEVİYE {displayedRewardLevel:N0} HEDİYESİ";
            SetReward(PlayerLevelRewards.ForLevel(displayedRewardLevel), rewardLabel, rewardGold, rewardPearl);
            nextLevelLabel.gameObject.SetActive(gift);
            nextRewardLabel.transform.parent.gameObject.SetActive(gift);
            nextLevelLabel.text = $"SIRADAKİ · SEVİYE {progress.Level + 1:N0}";
            SetReward(PlayerLevelRewards.ForLevel(progress.Level + 1), nextRewardLabel, nextRewardGold, nextRewardPearl);
            claim.gameObject.SetActive(gift);
            claimLabel.text = gift && progress.Level > unclaimed ? $"ÖDÜLÜ AL  ·  {progress.Level - unclaimed + 1} HEDİYE" : "ÖDÜLÜ AL";
        }

        private static void SetReward(PlayerLevelRewards.Reward reward, TMP_Text item, TMP_Text gold, Image pearl)
        {
            gold.text = $"+{reward.Gold:N0}";
            item.text = reward.ItemLabel;
            item.alignment = reward.IsPearl ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            var anchor = item.rectTransform.anchorMin;
            item.rectTransform.anchorMin = new Vector2(reward.IsPearl ? .57f : .34f, anchor.y);
            pearl.gameObject.SetActive(reward.IsPearl);
        }

        private void Open()
        {
            notice.text = string.Empty;
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            Refresh();
        }

        internal void Close() => overlay.SetActive(false);

        private void Claim()
        {
            if (!PlayerLevelRewards.TryClaim(displayedRewardLevel, out var reward)) return;
            notice.text = $"Seviye {displayedRewardLevel:N0} hediyesi alındı";
            Refresh();
            menu.ShowLevelRewardFeedback(reward.IsPearl);
        }
    }
}

