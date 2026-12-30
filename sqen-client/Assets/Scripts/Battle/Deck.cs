using System;
using System.Collections.Generic;

namespace Sqen
{
    /// <summary>52枚の山札。毎ターン Shuffle で全部戻す。引いた札はそのターン中は戻らない。</summary>
    public sealed class Deck
    {
        readonly IRandomSource random;
        readonly List<Card> cards = new();

        public Deck(IRandomSource random)
        {
            this.random = random;
            Shuffle();
        }

        public void Shuffle()
        {
            cards.Clear();
            foreach (Suit suit in (Suit[])Enum.GetValues(typeof(Suit)))
            {
                for (int rank = Card.MinRank; rank <= Card.MaxRank; rank++) cards.Add(new Card(suit, rank));
            }
        }

        public Card Draw()
        {
            int index = random.NextIndex(cards.Count);
            Card card = cards[index];
            cards.RemoveAt(index);
            return card;
        }
    }
}
