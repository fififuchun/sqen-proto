using System;
using System.Collections.Generic;
using System.Linq;

namespace Sqen
{
    /// <summary>特殊カードの抽選。レア → 主役/補助 → その中から均等（docs/decision.md の D6）。</summary>
    public static class SpecialCardLottery
    {
        public static SpecialCardData Draw(
            IReadOnlyList<SpecialCardData> cards, RarityWeights weights, float mainRate, IRandomSource random) =>
            DrawOne(cards, DrawRarity(weights, random), mainRate, random);

        public static SpecialCardData DrawOne(
            IReadOnlyList<SpecialCardData> cards, Rarity rarity, float mainRate, IRandomSource random)
        {
            CardRole role = random.NextValue() < mainRate ? CardRole.Main : CardRole.Support;
            List<SpecialCardData> pool = cards.Where(c => c.Rarity == rarity && c.Role == role).ToList();
            if (pool.Count == 0) throw new InvalidOperationException($"{rarity} の {role} のカードがありません");
            return pool[random.NextIndex(pool.Count)];
        }

        static Rarity DrawRarity(RarityWeights weights, IRandomSource random)
        {
            double roll = random.NextValue() * weights.Total;
            Rarity last = Rarity.G;
            foreach (Rarity rarity in (Rarity[])Enum.GetValues(typeof(Rarity)))
            {
                float weight = weights[rarity];
                if (weight <= 0) continue;
                if (roll < weight) return rarity;
                roll -= weight;
                last = rarity;
            }
            return last;
        }
    }
}
