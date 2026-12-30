using UnityEngine;

namespace Sqen
{
    /// <summary>カードの絵の差し替え口。空の項目は仮の見た目（文字と色）で表示する。</summary>
    [CreateAssetMenu(menuName = "Sqen/カードの見た目")]
    public sealed class CardSkin : ScriptableObject
    {
        [Header("トランプ（比率 3:4）")]
        [SerializeField] Sprite playingCardFrame;
        [SerializeField] Sprite spade;
        [SerializeField] Sprite heart;
        [SerializeField] Sprite diamond;
        [SerializeField] Sprite club;

        [Header("特殊カードの枠")]
        [SerializeField] Sprite frameG;
        [SerializeField] Sprite frameC;
        [SerializeField] Sprite frameR;
        [SerializeField] Sprite frameSR;
        [SerializeField] Sprite frameSSR;

        public Sprite PlayingCardFrame => playingCardFrame;

        public Sprite Of(Suit suit) => suit switch
        {
            Suit.Spade => spade,
            Suit.Heart => heart,
            Suit.Diamond => diamond,
            _ => club,
        };

        public Sprite FrameOf(Rarity rarity) => rarity switch
        {
            Rarity.G => frameG,
            Rarity.C => frameC,
            Rarity.R => frameR,
            Rarity.SR => frameSR,
            _ => frameSSR,
        };
    }
}
