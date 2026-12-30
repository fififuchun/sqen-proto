using System.Linq;
using NUnit.Framework;

namespace Sqen.Tests
{
    public sealed class HandEvaluatorTests
    {
        [TestCase("S2 H5 D9 CJ SK", HandRank.HighCard)]
        [TestCase("S2 H2 D9 CJ SK", HandRank.OnePair)]
        [TestCase("S2 H2 D9 C9 SK", HandRank.TwoPair)]
        [TestCase("S2 H2 D2 C9 SK", HandRank.ThreeOfAKind)]
        [TestCase("S5 H6 D7 C8 S9", HandRank.Straight)]
        [TestCase("SA H2 D3 C4 S5", HandRank.Straight)]
        [TestCase("S10 HJ DQ CK SA", HandRank.Straight)]
        [TestCase("SQ HK DA C2 S3", HandRank.HighCard)]
        [TestCase("H2 H5 H9 HJ HK", HandRank.Flush)]
        [TestCase("S2 H2 D2 C9 S9", HandRank.FullHouse)]
        [TestCase("S2 H2 D2 C2 S9", HandRank.FourOfAKind)]
        [TestCase("H5 H6 H7 H8 H9", HandRank.StraightFlush)]
        [TestCase("HA H2 H3 H4 H5", HandRank.StraightFlush)]
        [TestCase("H10 HJ HQ HK HA", HandRank.RoyalStraightFlush)]
        // 双子の鏡やスートの勅令で、ふつうのポーカーにはない手札になる場合
        [TestCase("S2 S2 H2 D2 C2", HandRank.FourOfAKind)]
        [TestCase("H2 H2 H5 H9 HK", HandRank.Flush)]
        [TestCase("H2 H2 H2 H9 H9", HandRank.FullHouse)]
        public void 役を判定する(string hand, HandRank expected)
        {
            Assert.That(HandEvaluator.Evaluate(TestCards.Parse(hand)), Is.EqualTo(expected));
        }

        [TestCase("SK", 1, "SA")]
        [TestCase("SA", 1, "S2")]
        [TestCase("SA", -1, "SK")]
        [TestCase("S2", -1, "SA")]
        public void 数字は輪のようにつながる(string from, int delta, string expected)
        {
            Assert.That(TestCards.Parse(from).Single().Shifted(delta), Is.EqualTo(TestCards.Parse(expected).Single()));
        }
    }
}
