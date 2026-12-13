using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class DailyStreakView : MonoBehaviour
    {
        private static readonly string[] TurkishMonths =
        {
            "OCAK", "ŞUBAT", "MART", "NİSAN", "MAYIS", "HAZİRAN",
            "TEMMUZ", "AĞUSTOS", "EYLÜL", "EKİM", "KASIM", "ARALIK"
        };

        private static readonly Color32 CellCompletedBg = new Color32(28, 134, 168, 225);
        private static readonly Color32 CellTodayDoneBg = new Color32(24, 162, 168, 240);
        private static readonly Color32 CellTodayPendingBg = new Color32(34, 118, 162, 235);
        private static readonly Color32 CellFutureBg = new Color32(14, 62, 98, 165);
        private static readonly Color32 CellPastMissedBg = new Color32(10, 44, 72, 145);
        private static readonly Color32 CellMilestoneBg = new Color32(32, 92, 134, 200);

        [Header("Main Menu Badge")]
        [SerializeField] private Button openButton;
        [SerializeField] private TMP_Text badgeDays;
        [SerializeField] private TMP_Text badgeStatus;
        [SerializeField] private TMP_Text badgeRewardPill;
        [SerializeField] private GameObject badgeAlertDot;

        [Header("Overlay")]
        [SerializeField] private GameObject overlay;
        [SerializeField] private RectTransform card;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button topCloseButton;
        [SerializeField] private Button backdropButton;

        [Header("Summary Header")]
        [SerializeField] private TMP_Text headline;
        [SerializeField] private TMP_Text instruction;
        [SerializeField] private TMP_Text nextReward;
        [SerializeField] private TMP_Text best;

        [Header("Monthly Calendar (42 Cells)")]
        [SerializeField] private TMP_Text monthTitle;
        [SerializeField] private Button prevMonthButton;
        [SerializeField] private Button nextMonthButton;
        [SerializeField] private Image[] calendarCellBgs;
        [SerializeField] private TMP_Text[] calendarDayNumbers;
        [SerializeField] private Image[] calendarDropIcons;
        [SerializeField] private GameObject[] calendarTodayRings;
        [SerializeField] private GameObject[] calendarMilestoneStars;

        [Header("Weekly 7-Day Track")]
        [SerializeField] private Image[] dayDrops;
        [SerializeField] private TMP_Text[] dayNumbers;
        [SerializeField] private TMP_Text[] dayGoldLabels;
        [SerializeField] private Image fill;

        [Header("Cycle Milestone Bonus Claims (3)")]
        [SerializeField] private Button[] milestoneButtons;
        [SerializeField] private TMP_Text[] milestoneTitles;
        [SerializeField] private TMP_Text[] milestoneRewards;
        [SerializeField] private TMP_Text[] milestoneButtonLabels;
        [SerializeField] private Image[] milestoneCardBgs;

        private int lastDay;
        private float nextCheck;
        private int displayedYear;
        private int displayedMonth;

        private void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(Open);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (topCloseButton != null) topCloseButton.onClick.AddListener(Close);
            if (backdropButton != null) backdropButton.onClick.AddListener(Close);
            if (prevMonthButton != null) prevMonthButton.onClick.AddListener(() => ShiftMonth(-1));
            if (nextMonthButton != null) nextMonthButton.onClick.AddListener(() => ShiftMonth(1));

            if (milestoneButtons != null)
            {
                for (int i = 0; i < milestoneButtons.Length; i++)
                {
                    int index = i;
                    if (milestoneButtons[index] != null)
                        milestoneButtons[index].onClick.AddListener(() => ClaimMilestone(index));
                }
            }
        }

        private void OnEnable()
        {
            ResetDisplayedMonth();
            Refresh();
        }

        private void OnDisable() => Close();

        private void OnApplicationFocus(bool focused)
        {
            if (focused && isActiveAndEnabled) Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 20f;
            if (lastDay != DailyStreak.Today)
            {
                ResetDisplayedMonth();
                Refresh();
            }
        }

        private void ResetDisplayedMonth()
        {
            var today = DateTime.Today;
            displayedYear = today.Year;
            displayedMonth = today.Month;
        }

        private void ShiftMonth(int delta)
        {
            var today = DateTime.Today;
            var current = new DateTime(displayedYear, displayedMonth, 1).AddMonths(delta);
            var minAllowed = new DateTime(today.Year, today.Month, 1).AddMonths(-2);
            var maxAllowed = new DateTime(today.Year, today.Month, 1);
            if (current < minAllowed || current > maxAllowed) return;

            displayedYear = current.Year;
            displayedMonth = current.Month;
            RefreshCalendar(DailyStreak.Read(DailyStreak.Today));
        }

        private void ClaimMilestone(int index)
        {
            if (!DailyStreak.TryClaimMilestone(index)) return;

            GameFeedback.Play(GameFeedback.Sound.GoldReward, vibrate: true);
            var menu = GetComponentInParent<MainMenuUIManager>();
            menu?.UpdateUserBar();
            Refresh();
        }

        private void Open()
        {
            ResetDisplayedMonth();
            Refresh();
            if (overlay == null) return;
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
            if (GameFeedback.ReducedMotion || card == null) return;
            card.DOKill();
            card.localScale = Vector3.one * .94f;
            card.DOScale(1f, .22f).SetUpdate(true).SetEase(Ease.OutCubic).SetLink(overlay);
        }

        private void Close()
        {
            if (card != null)
            {
                card.DOKill();
                card.localScale = Vector3.one;
            }
            if (overlay != null) overlay.SetActive(false);
        }

        public void Refresh()
        {
            var today = DateTime.Today;
            lastDay = DailyStreak.DayNumber(today);
            if (displayedYear <= 0 || displayedMonth <= 0)
            {
                displayedYear = today.Year;
                displayedMonth = today.Month;
            }

            var streak = DailyStreak.Read(lastDay);
            int nextDay = streak.Days < int.MaxValue ? streak.Days + 1 : streak.Days;
            int payout = DailyStreak.RewardFor(nextDay);
            bool hasClaimable = DailyStreak.HasClaimableMilestone(streak);

            if (badgeDays != null) badgeDays.text = streak.Days + " GÜN";
            if (badgeStatus != null)
            {
                badgeStatus.text = hasClaimable ? "ÖDÜL HAZIR!" : streak.Done ? "BUGÜN TAMAM" : "BUGÜN OYNA";
                badgeStatus.color = hasClaimable
                    ? new Color32(255, 223, 130, 255)
                    : streak.Done ? new Color32(157, 251, 220, 255) : new Color32(255, 223, 151, 255);
            }
            if (badgeRewardPill != null) badgeRewardPill.text = $"+{payout} · TAKVİM";
            if (badgeAlertDot != null) badgeAlertDot.SetActive(!streak.Done || hasClaimable);

            if (headline != null)
                headline.text = streak.Days > 0 ? $"{streak.Days} GÜNLÜK SERİ" : "İLK DAMLANI TOPLA";
            if (instruction != null)
            {
                instruction.text = hasClaimable
                    ? "Haftalık kilometre taşı ödülün hazır!"
                    : streak.Done
                        ? "Bugünün damlası tamam. Yarın serini sürdür."
                        : "Bugün 1 tur tamamla ve damlanı kazan.";
            }
            if (best != null) best.text = $"REKOR\n{streak.Best} GÜN";
            if (nextReward != null)
                nextReward.text = streak.Done ? $"YARIN +{payout} ALTIN" : $"BUGÜN +{payout} ALTIN";

            if (fill != null) fill.fillAmount = streak.CycleDay / (float)DailyStreak.CycleLength;

            if (dayDrops != null)
            {
                for (int day = 0; day < dayDrops.Length; day++)
                {
                    bool done = day < streak.CycleDay;
                    if (dayDrops[day] != null)
                        dayDrops[day].color = done ? Color.white : new Color32(119, 171, 191, 95);

                    int cycleDay = day + 1;
                    bool milestone = cycleDay == 3 || cycleDay == DailyStreak.CycleLength;
                    if (dayNumbers != null && day < dayNumbers.Length && dayNumbers[day] != null)
                    {
                        dayNumbers[day].text = cycleDay.ToString();
                        dayNumbers[day].color = milestone
                            ? new Color32(255, 219, 139, 255) : new Color32(232, 249, 255, 255);
                    }
                    if (dayGoldLabels != null && day < dayGoldLabels.Length && dayGoldLabels[day] != null)
                    {
                        dayGoldLabels[day].text = "+" + DailyStreak.RewardForCycleDay(cycleDay);
                        dayGoldLabels[day].color = milestone
                            ? new Color32(255, 219, 120, 255)
                            : done ? new Color32(170, 255, 228, 255) : new Color32(180, 224, 242, 220);
                    }
                }
            }

            RefreshCalendar(streak);
            RefreshMilestones(streak);
        }

        private void RefreshCalendar(DailyStreak.Progress streak)
        {
            if (calendarCellBgs == null || calendarCellBgs.Length == 0) return;

            var today = DateTime.Today;
            int todayNum = DailyStreak.DayNumber(today);
            var completed = DailyStreak.ReadCompletedDays();

            var firstOfMonth = new DateTime(displayedYear, displayedMonth, 1);
            int startOffset = ((int)firstOfMonth.DayOfWeek + 6) % 7; // Monday = 0
            int daysInMonth = DateTime.DaysInMonth(displayedYear, displayedMonth);

            if (monthTitle != null)
                monthTitle.text = $"{TurkishMonths[displayedMonth - 1]} {displayedYear}";

            var curMonth = new DateTime(displayedYear, displayedMonth, 1);
            var minMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-2);
            var maxMonth = new DateTime(today.Year, today.Month, 1);
            if (prevMonthButton != null) prevMonthButton.interactable = curMonth > minMonth;
            if (nextMonthButton != null) nextMonthButton.interactable = curMonth < maxMonth;

            int cycleMilestone3DayNum = -1;
            int cycleMilestone7DayNum = -1;
            if (streak.CycleDay < 3)
            {
                int offsetTo3 = 3 - streak.CycleDay - (streak.Done ? 0 : 1);
                if (offsetTo3 > 0) cycleMilestone3DayNum = todayNum + offsetTo3;
            }
            if (streak.CycleDay < DailyStreak.CycleLength)
            {
                int offsetTo7 = DailyStreak.CycleLength - streak.CycleDay - (streak.Done ? 0 : 1);
                if (offsetTo7 > 0) cycleMilestone7DayNum = todayNum + offsetTo7;
            }

            for (int i = 0; i < calendarCellBgs.Length; i++)
            {
                int dayOfMonth = i - startOffset + 1;
                bool inMonth = dayOfMonth >= 1 && dayOfMonth <= daysInMonth;

                Image bg = calendarCellBgs[i];
                TMP_Text num = calendarDayNumbers != null && i < calendarDayNumbers.Length ? calendarDayNumbers[i] : null;
                Image drop = calendarDropIcons != null && i < calendarDropIcons.Length ? calendarDropIcons[i] : null;
                GameObject ring = calendarTodayRings != null && i < calendarTodayRings.Length ? calendarTodayRings[i] : null;
                GameObject star = calendarMilestoneStars != null && i < calendarMilestoneStars.Length ? calendarMilestoneStars[i] : null;

                if (!inMonth)
                {
                    if (bg != null) bg.color = new Color(0f, 0f, 0f, 0f);
                    if (num != null) num.gameObject.SetActive(false);
                    if (drop != null) drop.gameObject.SetActive(false);
                    if (ring != null) ring.SetActive(false);
                    if (star != null) star.SetActive(false);
                    continue;
                }

                int cellDayNum = DailyStreak.DayNumber(new DateTime(displayedYear, displayedMonth, dayOfMonth));
                bool isToday = cellDayNum == todayNum;
                bool isCompleted = completed.Contains(cellDayNum);
                bool isPast = cellDayNum < todayNum;
                bool isFutureMilestone = !isCompleted && (cellDayNum == cycleMilestone3DayNum || cellDayNum == cycleMilestone7DayNum);

                if (bg != null)
                {
                    bg.color = isToday
                        ? (isCompleted ? CellTodayDoneBg : CellTodayPendingBg)
                        : isCompleted ? CellCompletedBg
                        : isFutureMilestone ? CellMilestoneBg
                        : isPast ? CellPastMissedBg : CellFutureBg;
                }

                if (num != null)
                {
                    num.gameObject.SetActive(true);
                    num.text = dayOfMonth.ToString();
                    num.color = isToday
                        ? new Color32(255, 244, 188, 255)
                        : isCompleted ? Color.white
                        : isPast ? new Color32(150, 190, 212, 160) : new Color32(205, 236, 250, 215);
                }

                if (drop != null) drop.gameObject.SetActive(isCompleted);
                if (ring != null) ring.SetActive(isToday);
                if (star != null) star.SetActive(isFutureMilestone);
            }
        }

        private void RefreshMilestones(DailyStreak.Progress streak)
        {
            if (milestoneButtons == null) return;
            for (int i = 0; i < DailyStreak.Milestones.Length && i < milestoneButtons.Length; i++)
            {
                var milestone = DailyStreak.Milestones[i];
                bool claimed = DailyStreak.IsMilestoneClaimed(i, streak);
                bool canClaim = DailyStreak.CanClaimMilestone(i, streak);

                if (milestoneTitles != null && i < milestoneTitles.Length && milestoneTitles[i] != null)
                    milestoneTitles[i].text = milestone.Title;
                if (milestoneRewards != null && i < milestoneRewards.Length && milestoneRewards[i] != null)
                    milestoneRewards[i].text = milestone.RewardText;

                if (milestoneButtons[i] != null)
                {
                    milestoneButtons[i].interactable = canClaim;
                    var btnImg = milestoneButtons[i].GetComponent<Image>();
                    if (btnImg != null)
                    {
                        btnImg.color = canClaim
                            ? new Color32(255, 214, 92, 255)
                            : claimed ? new Color32(95, 200, 170, 180) : new Color32(100, 145, 175, 160);
                    }
                }

                if (milestoneButtonLabels != null && i < milestoneButtonLabels.Length && milestoneButtonLabels[i] != null)
                {
                    milestoneButtonLabels[i].text = claimed
                        ? "ALINDI"
                        : canClaim ? "AL" : $"{streak.CycleDay}/{milestone.TargetDay}";
                    milestoneButtonLabels[i].color = canClaim
                        ? new Color32(45, 28, 8, 255)
                        : claimed ? new Color32(205, 255, 238, 255) : new Color32(220, 240, 252, 210);
                }

                if (milestoneCardBgs != null && i < milestoneCardBgs.Length && milestoneCardBgs[i] != null)
                {
                    milestoneCardBgs[i].color = canClaim
                        ? new Color32(42, 138, 166, 245)
                        : claimed ? new Color32(24, 118, 132, 210) : new Color32(16, 68, 102, 195);
                }
            }
        }
    }
}
