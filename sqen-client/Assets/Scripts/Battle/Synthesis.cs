using System;
using System.Collections.Generic;

namespace Sqen
{
    /// <summary>2枚合成の結果の確率。</summary>
    public readonly struct SynthesisOdds
    {
        /// <summary>昇格しなかったときのレア。確定のときは Upgraded と同じ。</summary>
        public readonly Rarity Kept;
        public readonly Rarity Upgraded;
        public readonly float UpgradeRate;
        /// <summary>主役になる確率。残りは補助。</summary>
        public readonly float MainRate;

        public SynthesisOdds(Rarity kept, Rarity upgraded, float upgradeRate, float mainRate)
        {
            Kept = kept;
            Upgraded = upgraded;
            UpgradeRate = upgradeRate;
            MainRate = mainRate;
        }

        public bool IsRarityFixed => Kept == Upgraded;
    }

    /// <summary>特殊カードの2枚合成（docs/synthesis.md）。</summary>
    public static class Synthesis
    {
        public static bool CanCombine(SpecialCardData a, SpecialCardData b) => Math.Abs(a.Rarity - b.Rarity) <= 1;

        public static SynthesisOdds GetOdds(SpecialCardData a, SpecialCardData b, BattleConfig config)
        {
            if (!CanCombine(a, b)) throw new InvalidOperationException("レアが 2 段階以上離れています");

            Rarity higher = a.Rarity > b.Rarity ? a.Rarity : b.Rarity;
            Rarity upgraded = higher == Rarity.SSR ? Rarity.SSR : higher + 1;
            // 同じレアどうしは確定で昇格する
            Rarity kept = a.Rarity == b.Rarity ? upgraded : higher;

            bool hasMaterial = a.Role == CardRole.Material || b.Role == CardRole.Material;
            float mainRate = hasMaterial ? config.MaterialSynthesisMainRate : (MainShare(a) + MainShare(b)) / 2;
            return new SynthesisOdds(kept, upgraded, config.SynthesisUpgradeRate, mainRate);
        }

        public static SpecialCardData Draw(
            SpecialCardData a, SpecialCardData b, GameDatabase database, IRandomSource random)
        {
            SynthesisOdds odds = GetOdds(a, b, database.BattleConfig);
            bool upgrades = odds.IsRarityFixed || random.NextValue() < odds.UpgradeRate;
            return SpecialCardLottery.DrawOne(
                database.SpecialCards, upgrades ? odds.Upgraded : odds.Kept, odds.MainRate, random);
        }

        static float MainShare(SpecialCardData card) => card.Role == CardRole.Main ? 1 : 0;
    }
}
