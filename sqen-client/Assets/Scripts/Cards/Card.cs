using System;

namespace Sqen
{
    public enum Suit
    {
        Spade,
        Heart,
        Diamond,
        Club,
    }

    /// <summary>トランプ1枚。Rank は 1(A)〜13(K)。</summary>
    public readonly struct Card : IEquatable<Card>
    {
        public const int MinRank = 1;
        public const int MaxRank = 13;

        public readonly Suit Suit;
        public readonly int Rank;

        public Card(Suit suit, int rank)
        {
            if (rank < MinRank || rank > MaxRank) throw new ArgumentOutOfRangeException(nameof(rank), rank, null);
            Suit = suit;
            Rank = rank;
        }

        /// <summary>数字を1つずらす。K の次は A、A の前は K（docs/decision.md の D2）。</summary>
        public Card Shifted(int delta)
        {
            int zeroBased = (Rank - 1 + delta) % MaxRank;
            if (zeroBased < 0) zeroBased += MaxRank;
            return new Card(Suit, zeroBased + 1);
        }

        public Card WithSuit(Suit suit) => new Card(suit, Rank);

        public bool Equals(Card other) => Suit == other.Suit && Rank == other.Rank;
        public override bool Equals(object obj) => obj is Card other && Equals(other);
        public override int GetHashCode() => (int)Suit * 100 + Rank;
        public override string ToString() => CardText.Of(Suit) + CardText.OfRank(Rank);
    }

    public static class CardText
    {
        public static string Of(Suit suit) => suit switch
        {
            Suit.Spade => "♠",
            Suit.Heart => "♥",
            Suit.Diamond => "♦",
            _ => "♣",
        };

        public static string OfRank(int rank) => rank switch
        {
            1 => "A",
            11 => "J",
            12 => "Q",
            13 => "K",
            _ => rank.ToString(),
        };
    }
}
