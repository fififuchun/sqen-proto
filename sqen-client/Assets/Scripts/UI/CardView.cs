using UnityEngine;
using UnityEngine.UIElements;

namespace Sqen
{
    /// <summary>トランプと特殊カードの共通表示。本番の絵は CardSkin に入れると切り替わる。</summary>
    static class CardView
    {
        public static void AddPlayingCard(VisualElement container, Card card, CardSkin skin)
        {
            container.AddToClassList("card");
            container.EnableInClassList("red", card.Suit is Suit.Heart or Suit.Diamond);
            SetFrame(container, skin.PlayingCardFrame);
            container.Add(UiParts.CreateLabel(CardText.OfRank(card.Rank), "card-rank"));

            Sprite suit = skin.Of(card.Suit);
            if (suit == null)
            {
                container.Add(UiParts.CreateLabel(CardText.Of(card.Suit), "card-suit"));
                return;
            }
            VisualElement image = UiParts.CreateBox("card-suit-image");
            image.style.backgroundImage = new StyleBackground(suit);
            container.Add(image);
        }

        public static void AddSpecialCard(VisualElement container, SpecialCardData card, CardSkin skin)
        {
            container.AddToClassList("special");
            SetFrame(container, skin.FrameOf(card.Rarity));
            VisualElement header = UiParts.CreateBox("special-header");
            header.Add(UiParts.CreateLabel(card.Rarity.ToString(), "rarity", $"rarity-{card.Rarity}"));
            header.Add(UiParts.CreateLabel(TextOf(card.Role), "role", $"role-{card.Role}"));
            header.Add(UiParts.CreateLabel(card.DisplayName, "special-name"));
            container.Add(header);
            container.Add(UiParts.CreateLabel(card.Description, "note"));
        }

        static string TextOf(CardRole role) => role switch
        {
            CardRole.Main => "主",
            CardRole.Support => "補",
            _ => "素材",
        };

        static void SetFrame(VisualElement container, Sprite frame)
        {
            if (frame == null) return;
            container.style.backgroundImage = new StyleBackground(frame);
            container.AddToClassList("framed");
        }
    }
}
