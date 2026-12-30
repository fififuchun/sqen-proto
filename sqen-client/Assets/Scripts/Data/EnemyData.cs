using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sqen
{
    public enum EnemyActionKind
    {
        [InspectorName("強化待機：次の行動で 値 ダメージ")] Charge,
    }

    [Serializable]
    public struct EnemySpecialAction
    {
        public EnemyActionKind kind;
        [Range(0, 1)] public float probability;
        public int value;
    }

    [CreateAssetMenu(menuName = "Sqen/敵")]
    public sealed class EnemyData : ScriptableObject
    {
        [SerializeField] string displayName;
        [SerializeField] int maxHp = 1;
        [SerializeField] int attack;
        [SerializeField, Min(1), Tooltip("何ターンに1回行動するか")] int actionInterval = 1;
        [SerializeField, Tooltip("どれにも当たらなければ通常攻撃")] List<EnemySpecialAction> specialActions = new();

        public string DisplayName => displayName;
        public int MaxHp => maxHp;
        public int Attack => attack;
        public int ActionInterval => actionInterval;
        public IReadOnlyList<EnemySpecialAction> SpecialActions => specialActions;
    }
}
