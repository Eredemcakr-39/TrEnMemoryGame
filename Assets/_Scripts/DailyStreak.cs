using System;
using System.Collections.Generic;
using System.Globalization;
using TrEnMemoryGame.Auth;
using UnityEngine;

internal static class DailyStreak
{
    internal const string DayKey = "DailyStreakDate";
    internal const string CountKey = "DailyStreakCount";
    internal const string BestKey = "DailyStreakBest";
    internal const string HistoryKey = "DailyStreakHistory";
    internal const string ClaimKey3 = "DailyStreakClaim3";
    internal const string ClaimKey5 = "DailyStreakClaim5";
    internal const string ClaimKey7 = "DailyStreakClaim7";
    internal const int CycleLength = 7;
    internal const int DailyGold = 12;
    internal const int ThreeDayBonus = 35;
    internal const int WeeklyBonus = 100;
    private const int MaxHistoryDays = 65;

    internal readonly struct Milestone
    {
        internal readonly int TargetDay;
        internal readonly string PrefKey;
        internal readonly string Title;
        internal readonly string RewardText;
        internal readonly string ItemKey;
        internal readonly int Quantity;
        internal readonly bool IsPearl;

        internal Milestone(int targetDay, string prefKey, string title, string rewardText, string itemKey, int quantity, bool isPearl)
        {
            TargetDay = targetDay;
            PrefKey = prefKey;
            Title = title;
            RewardText = rewardText;
            ItemKey = itemKey;
            Quantity = quantity;
            IsPearl = isPearl;
        }
    }

    internal static readonly Milestone[] Milestones =
    {
        new Milestone(3, ClaimKey3, "3. GÜN", "1× İPUCU", "Joker_Hint", 1, false),
        new Milestone(5, ClaimKey5, "5. GÜN", "1× +15SN", "Joker_ExtraTime", 1, false),
        new Milestone(7, ClaimKey7, "7. GÜN", "1× İNCİ", "TotalPearls", 1, true),
    };

    internal static int Today => DayNumber(DateTime.Today);

    internal static int DayNumber(DateTime date) => (int)(date.Date.Ticks / TimeSpan.TicksPerDay);

    internal readonly struct Progress
    {
        internal readonly int Days;
        internal readonly int Best;
        internal readonly bool Done;

        internal Progress(int days, int best, bool done)
        {
            Days = days;
            Best = best;
            Done = done;
        }

        internal int CycleDay => Days > 0 ? (Days - 1) % CycleLength + 1 : 0;
    }

    internal static Progress Read() => Read(Today);

    internal static Progress Read(int day)
    {
        int last = ReadValue(DayKey);
        int saved = ReadValue(CountKey);
        int current = last > 0 && last >= day - 1 ? saved : 0;
        return new Progress(current, Mathf.Max(saved, ReadValue(BestKey)), current > 0 && last >= day);
    }

    // GameGoldReward saves these keys together with the resulting gold balance.
    internal static int Complete(int day, int matchedPairs)
    {
        if (matchedPairs <= 0 || day <= ReadValue(DayKey)) return 0;
        var progress = Read(day);
        int days = progress.Days < int.MaxValue ? progress.Days + 1 : progress.Days;
        WriteValue(DayKey, day);
        WriteValue(CountKey, days);
        WriteValue(BestKey, Mathf.Max(days, progress.Best));
        RecordHistoryDay(day);
        return RewardFor(days);
    }

    internal static int RewardFor(int days)
    {
        if (days > 0 && (days - 1) % CycleLength + 1 == 3) return DailyGold + ThreeDayBonus;
        return days > 0 && days % CycleLength == 0 ? DailyGold + WeeklyBonus : DailyGold;
    }

    internal static int RewardForCycleDay(int cycleDay)
    {
        if (cycleDay == 3) return DailyGold + ThreeDayBonus;
        return cycleDay == CycleLength ? DailyGold + WeeklyBonus : DailyGold;
    }

    internal static int CurrentCycleIndex(Progress progress) =>
        progress.Days > 0 ? (progress.Days - 1) / CycleLength + 1 : 1;

    internal static bool IsMilestoneClaimed(int milestoneIndex, Progress progress)
    {
        if (milestoneIndex < 0 || milestoneIndex >= Milestones.Length || progress.Days <= 0) return false;
        int claimedCycle = ReadValue(Milestones[milestoneIndex].PrefKey);
        return claimedCycle >= CurrentCycleIndex(progress);
    }

    internal static bool CanClaimMilestone(int milestoneIndex, Progress progress)
    {
        if (milestoneIndex < 0 || milestoneIndex >= Milestones.Length || progress.Days <= 0) return false;
        return progress.CycleDay >= Milestones[milestoneIndex].TargetDay && !IsMilestoneClaimed(milestoneIndex, progress);
    }

    internal static bool HasClaimableMilestone(Progress progress)
    {
        for (int i = 0; i < Milestones.Length; i++)
            if (CanClaimMilestone(i, progress)) return true;
        return false;
    }

    internal static bool TryClaimMilestone(int milestoneIndex)
    {
        var progress = Read();
        if (!CanClaimMilestone(milestoneIndex, progress)) return false;

        var milestone = Milestones[milestoneIndex];
        string itemPrefKey = AuthManager.GetAccountPrefKey(milestone.ItemKey);
        int current = Mathf.Max(0, PlayerPrefs.GetInt(itemPrefKey, 0));
        int updated = (int)Math.Min((long)current + milestone.Quantity, int.MaxValue);
        PlayerPrefs.SetInt(itemPrefKey, updated);
        WriteValue(milestone.PrefKey, CurrentCycleIndex(progress));
        PlayerPrefs.Save();
        return true;
    }

    internal static HashSet<int> ReadCompletedDays()
    {
        var days = new HashSet<int>();
        string raw = PlayerPrefs.GetString(AuthManager.GetAccountPrefKey(HistoryKey), string.Empty);
        if (!string.IsNullOrEmpty(raw))
        {
            string[] parts = raw.Split(',');
            foreach (string part in parts)
            {
                if (int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int day) && day > 0)
                    days.Add(day);
            }
        }

        int last = ReadValue(DayKey);
        int saved = ReadValue(CountKey);
        if (last > 0 && saved > 0)
        {
            int backfill = Mathf.Min(saved, MaxHistoryDays);
            for (int i = 0; i < backfill; i++)
                days.Add(last - i);
        }

        return days;
    }

    private static void RecordHistoryDay(int day)
    {
        if (day <= 0) return;
        var days = ReadCompletedDays();
        days.Add(day);
        var sorted = new List<int>(days);
        sorted.Sort();
        if (sorted.Count > MaxHistoryDays)
            sorted.RemoveRange(0, sorted.Count - MaxHistoryDays);

        string serialized = string.Join(",", sorted);
        PlayerPrefs.SetString(AuthManager.GetAccountPrefKey(HistoryKey), serialized);
    }

    private static int ReadValue(string key) => Mathf.Max(0, PlayerPrefs.GetInt(AuthManager.GetAccountPrefKey(key)));

    private static void WriteValue(string key, int value) => PlayerPrefs.SetInt(AuthManager.GetAccountPrefKey(key), value);
}

