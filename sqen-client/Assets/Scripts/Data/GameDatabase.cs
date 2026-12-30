using System.Collections.Generic;
using UnityEngine;

namespace Sqen
{
    /// <summary>ゲームで使うデータの入口。シーンからはこれだけを参照する。</summary>
    [CreateAssetMenu(menuName = "Sqen/データベース")]
    public sealed class GameDatabase : ScriptableObject
    {
        [SerializeField] BattleConfig battleConfig;
        [SerializeField] HandRankTable handRankTable;
        [SerializeField] List<SpecialCardData> specialCards = new();
        [SerializeField] List<EnemyData> enemies = new();

        public BattleConfig BattleConfig => battleConfig;
        public HandRankTable HandRankTable => handRankTable;
        public IReadOnlyList<SpecialCardData> SpecialCards => specialCards;
        public IReadOnlyList<EnemyData> Enemies => enemies;
    }
}
