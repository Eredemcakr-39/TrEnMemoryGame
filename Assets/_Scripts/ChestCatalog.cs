using System;
using System.Collections.Generic;
using UnityEngine;

public static class ChestCatalog
{
    public readonly struct Grant
    {
        public readonly string StockKey;
        public readonly string Name;
        public readonly int Quantity;

        public Grant(string stockKey, string name, int quantity)
        {
            StockKey = stockKey;
            Name = name;
            Quantity = quantity;
        }

        public string Description => $"{Quantity}× {Name}";
    }

    public sealed class Outcome
    {
        public readonly int Probability;
        public readonly int Gold;
        public readonly IReadOnlyList<Grant> Items;

        public Outcome(int probability, int gold, Grant[] items)
        {
            Probability = probability;
            Gold = gold;
            Items = items;
        }

        public string[] Describe()
        {
            var lines = new string[Items.Count + 1];
            lines[0] = $"{Gold} Altın";
            for (int i = 0; i < Items.Count; i++) lines[i + 1] = Items[i].Description;
            return lines;
        }
    }

    public sealed class Definition
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Theme;
        public readonly int Price;
        public readonly Color32 Color;
        public readonly float Rock;
        public readonly float Lift;
        public readonly IReadOnlyList<Outcome> Outcomes;

        public Definition(string id, string name, string theme, int price, Color32 color,
            float rock, float lift, params Outcome[] outcomes)
        {
            int total = 0;
            foreach (var outcome in outcomes) total += outcome.Probability;
            if (outcomes.Length != RarityNames.Length || total != 100)
                throw new ArgumentException($"Sandık olasılıkları %100 olmalı: {id}");

            Id = id;
            Name = name;
            Theme = theme;
            Price = price;
            Color = color;
            Rock = rock;
            Lift = lift;
            Outcomes = outcomes;
        }

        public int Pick(int roll)
        {
            if (roll < 0 || roll >= 100) throw new ArgumentOutOfRangeException(nameof(roll));
            for (int index = 0; index < Outcomes.Count; index++)
            {
                roll -= Outcomes[index].Probability;
                if (roll < 0) return index;
            }
            throw new InvalidOperationException("Eksik sandık ödülü.");
        }
    }

    public static readonly string[] RarityNames = { "YAYGIN", "NADİR", "EPİK", "EFSANEVİ" };
    public static readonly Color32[] RarityColors =
    {
        new Color32(190, 225, 233, 255), new Color32(108, 223, 255, 255),
        new Color32(220, 170, 255, 255), new Color32(255, 211, 116, 255)
    };

    public static readonly IReadOnlyList<Definition> All = new[]
    {
        new Definition("Explorer", "Kâşif Sandığı", "Başlangıç için XP ve ipucu", 45, Hue(91, 201, 255), 5, 18,
            Pack(55, 18, Boost(BoosterKind.ExperienceBook)),
            Pack(30, 25, Joker("Hint", "Radar")),
            Pack(12, 45, Joker("Hint", "Radar", 2)),
            Pack(3, 85, Joker("AI", "Yapay Zekâ"))),

        new Definition("World", "Dünya Sandığı", "İpucu ve hafıza jokerleri", 65, Hue(125, 233, 231), -5, 23,
            Pack(50, 24, Joker("Hint", "Radar")),
            Pack(32, 30, Joker("Memory", "Hafıza")),
            Pack(14, 55, Joker("Hint", "Radar", 2)),
            Pack(4, 105, Joker("AI", "Yapay Zekâ"), Joker("Memory", "Hafıza"))),

        new Definition("Academy", "Akademi Sandığı", "XP ve hatasız oyun ödülleri", 90, Hue(253, 202, 99), 7, 26,
            Pack(48, 32, Boost(BoosterKind.ExperienceBook)),
            Pack(32, 38, Boost(BoosterKind.MasteryMedal, 2)),
            Pack(15, 70, Boost(BoosterKind.ExperienceBook, 2)),
            Pack(5, 140, Boost(BoosterKind.MasteryMedal, 3), Boost(BoosterKind.ExperienceBook, 2))),

        new Definition("Sprout", "Filiz Sandığı", "Koruma ve eşleşme desteği", 110, Hue(157, 239, 119), -5, 29,
            Pack(47, 38, Boost(BoosterKind.TidalShield), Boost(BoosterKind.OctopusInk)),
            Pack(33, 48, Boost(BoosterKind.MatchPouch, 2)),
            Pack(15, 85, Joker("Koruma", "Koruma Kalkanı"), Boost(BoosterKind.TidalShield)),
            Pack(5, 175, Joker("Koruma", "Koruma Kalkanı", 2), Boost(BoosterKind.MatchPouch, 2))),

        new Definition("Crown", "Taç Sandığı", "Rekabetçi jokerleri ve otomatik eşleşmeler", 145, Hue(200, 138, 255), 8, 22,
            Pack(43, 55, Joker("Risk", "Riskli Joker", 2)),
            Pack(33, 70, Joker("DoubleScore", "2× Skor", 2)),
            Pack(17, 130, Joker("AI", "Yapay Zekâ", 2)),
            Pack(7, 260, Joker("AI", "Yapay Zekâ", 3), Joker("Risk", "Riskli Joker", 2))),

        new Definition("Heart", "Kalp Sandığı", "Altın ve galibiyet güçlendiricileri", 165, Hue(255, 139, 200), -7, 32,
            Pack(43, 58, Boost(BoosterKind.GoldPearl), Boost(BoosterKind.VictoryChest)),
            Pack(32, 76, Boost(BoosterKind.VictoryChest, 3)),
            Pack(18, 138, Boost(BoosterKind.GoldPearl, 2), Boost(BoosterKind.MatchPouch)),
            Pack(7, 270, Boost(BoosterKind.GoldPearl, 3), Boost(BoosterKind.VictoryChest, 2))),

        new Definition("Translation", "Çeviri Sandığı", "Kartları açan ve eşini gösteren jokerler", 190, Hue(83, 245, 213), 6, 34,
            Pack(40, 68, Joker("HalfOpen", "Yarı Aç", 2)),
            Pack(33, 80, Joker("Memory", "Hafıza", 2)),
            Pack(19, 150, Joker("Hint", "Radar", 3), Joker("HalfOpen", "Yarı Aç", 2)),
            Pack(8, 295, Joker("Memory", "Hafıza", 4), Joker("Hint", "Radar", 3))),

        new Definition("Thunder", "Şimşek Sandığı", "Zamana Karşı için süre desteği", 230, Hue(255, 153, 83), -11, 31,
            Pack(37, 80, Joker("ExtraTime", "Ekstra Zaman", 3)),
            Pack(33, 95, Boost(BoosterKind.OxygenTank, 2), Boost(BoosterKind.CoralClock, 2)),
            Pack(21, 175, Joker("ExtraTime", "Ekstra Zaman", 4), Joker("DoubleScore", "2× Skor", 2)),
            Pack(9, 350, Boost(BoosterKind.OxygenTank, 4), Boost(BoosterKind.CoralClock, 4), Joker("ExtraTime", "Ekstra Zaman", 2))),

        new Definition("Night", "Gece Sandığı", "En büyük karma ödül paketleri", 295, Hue(158, 151, 255), 9, 41,
            Pack(34, 110, Joker("AI", "Yapay Zekâ", 2)),
            Pack(33, 140, Boost(BoosterKind.ExperienceBook, 2), Boost(BoosterKind.GoldPearl, 2)),
            Pack(23, 230, Joker("Koruma", "Koruma Kalkanı", 2), Joker("AI", "Yapay Zekâ", 3)),
            Pack(10, 460, Boost(BoosterKind.GoldPearl, 3), Boost(BoosterKind.ExperienceBook, 3), Joker("AI", "Yapay Zekâ", 3)))
    };

    private static Color32 Hue(byte red, byte green, byte blue) => new Color32(red, green, blue, 255);
    private static Grant Boost(BoosterKind kind, int quantity = 1) =>
        new Grant(BoosterInventory.InventoryKey(kind), BoosterInventory.GetProduct(kind).Name, quantity);
    private static Grant Joker(string key, string name, int quantity = 1) =>
        new Grant("Joker_" + key, name, quantity);
    private static Outcome Pack(int chance, int gold, params Grant[] rewards) => new Outcome(chance, gold, rewards);
}