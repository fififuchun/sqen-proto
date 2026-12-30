using System.Collections.Generic;
using System.Linq;

namespace Sqen
{
    /// <summary>弱い順に並べる。</summary>
    public enum HandRank
    {
        HighCard,
        OnePair,
        TwoPair,
        ThreeOfAKind,
        Straight,
        Flush,
        FullHouse,
        FourOfAKind,
        StraightFlush,
        RoyalStraightFlush,
    }

    public static class HandEvaluator
    {
        public static HandRank Evaluate(IReadOnlyList<Card> hand)
        {
            int[] counts = hand.GroupBy(c => c.Rank).Select(g => g.Count()).OrderByDescending(n => n).ToArray();
            bool flush = hand.All(c => c.Suit == hand[0].Suit);
            bool straight = IsStraight(hand, out bool aceHigh);

            if (straight && flush) return aceHigh ? HandRank.RoyalStraightFlush : HandRank.StraightFlush;
            // 双子の鏡などで同じ数字が5枚になってもフォーカードとして扱う
            if (counts[0] >= 4) return HandRank.FourOfAKind;
            if (counts[0] == 3 && counts[1] == 2) return HandRank.FullHouse;
            if (flush) return HandRank.Flush;
            if (straight) return HandRank.Straight;
            if (counts[0] == 3) return HandRank.ThreeOfAKind;
            if (counts[0] == 2 && counts[1] == 2) return HandRank.TwoPair;
            return counts[0] == 2 ? HandRank.OnePair : HandRank.HighCard;
        }

        // A は 10-J-Q-K-A と A-2-3-4-5 の両端だけに使える。Q-K-A-2-3 は役にならない。
        static bool IsStraight(IReadOnlyList<Card> hand, out bool aceHigh)
        {
            int[] ranks = hand.Select(c => c.Rank).Distinct().OrderBy(r => r).ToArray();
            aceHigh = ranks.SequenceEqual(new[] { 1, 10, 11, 12, 13 });
            return aceHigh || (ranks.Length == 5 && ranks[4] - ranks[0] == 4);
        }
    }
}
