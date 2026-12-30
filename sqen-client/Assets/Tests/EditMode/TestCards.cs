using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace Sqen.Tests
{
    static class TestCards
    {
        /// <summary>"SA H10" のような文字列からカードを作る。</summary>
        public static Card[] Parse(string text) => text.Split(' ').Select(ParseOne).ToArray();

        static Card ParseOne(string text)
        {
            Suit suit = text[0] switch
            {
                'S' => Suit.Spade,
                'H' => Suit.Heart,
                'D' => Suit.Diamond,
                'C' => Suit.Club,
                _ => throw new ArgumentException(text),
            };
            int rank = text.Substring(1) switch
            {
                "A" => 1,
                "J" => 11,
                "Q" => 12,
                "K" => 13,
                var number => int.Parse(number),
            };
            return new Card(suit, rank);
        }

        public static GameDatabase LoadDatabase() =>
            AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Data/GameDatabase.asset");
    }

    /// <summary>NextValue は指定した値を順に返し、なくなったら 0.99（敵は通常攻撃）。NextIndex は常に先頭。</summary>
    sealed class FixedRandom : IRandomSource
    {
        readonly Queue<double> values;

        public FixedRandom(params double[] values) => this.values = new Queue<double>(values);

        public double NextValue() => values.Count > 0 ? values.Dequeue() : 0.99;
        public int NextIndex(int max) => 0;
    }
}
