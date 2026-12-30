using System.Collections.Generic;
using UnityEngine;

namespace Sqen
{
    [CreateAssetMenu(menuName = "Sqen/バトル設定")]
    public sealed class BattleConfig : ScriptableObject
    {
        [Header("主人公")]
        [SerializeField] int playerMaxHp = 1;
        [SerializeField] int specialCardLimit = 1;
        [SerializeField] List<SpecialCardData> initialSpecialCards = new();

        [Header("手札")]
        [SerializeField, Min(0)] int exchangesPerTurn;
        [SerializeField, Min(0)] int maxExchangeCards;

        [Header("行動")]
        [SerializeField, Range(0, 1), Tooltip("防御したときの被ダメージの倍率")] float defendMultiplier = 1;
        [SerializeField, Tooltip("ブタで攻撃したときに手に入るカード")] SpecialCardData garbageCard;
        [SerializeField, Range(0, 1), Tooltip("カード生成で主役が出る確率")] float mainRoleRate;

        public int PlayerMaxHp => playerMaxHp;
        public int SpecialCardLimit => specialCardLimit;
        public IReadOnlyList<SpecialCardData> InitialSpecialCards => initialSpecialCards;
        public int ExchangesPerTurn => exchangesPerTurn;
        public int MaxExchangeCards => maxExchangeCards;
        public float DefendMultiplier => defendMultiplier;
        public SpecialCardData GarbageCard => garbageCard;
        public float MainRoleRate => mainRoleRate;
    }
}
