using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sqen
{
    public enum Rarity
    {
        G,
        C,
        R,
        SR,
        SSR,
    }

    public enum CardRole
    {
        [InspectorName("素材")] Material,
        [InspectorName("主役")] Main,
        [InspectorName("補助")] Support,
    }

    /// <summary>同じ種類は1ターンに1枚だけ使える（docs/decision.md の D1）。None は重ねがけ可。</summary>
    public enum ExclusiveGroup
    {
        [InspectorName("なし（重ねがけ可）")] None,
        [InspectorName("連続発動")] Repeat,
        [InspectorName("直接ダメージ")] DirectDamage,
        [InspectorName("手札操作")] HandControl,
        [InspectorName("防御")] Defense,
    }

    public enum EffectKind
    {
        [InspectorName("加算：次の役に +値")] AddDamage,
        [InspectorName("乗算：次の役を 値 倍")] MultiplyDamage,
        [InspectorName("連続発動：次の役を 値 回")] RepeatAttack,
        [InspectorName("直接ダメージ：値")] DirectDamage,
        [InspectorName("数字を ±値")] ShiftRank,
        [InspectorName("手札を複製")] CopyCard,
        [InspectorName("手札を同じスートに")] UnifySuit,
        [InspectorName("値 枚まで自由に変更")] FreeEdit,
        [InspectorName("軽減：被ダメを 値 倍、ターン数の間")] ReduceDamage,
        [InspectorName("無効：被ダメを 値 回、ターン数の間")] NullifyDamage,
        [InspectorName("遅延：ターン数")] DelayEnemy,
        [InspectorName("回復：値")] HealAmount,
        [InspectorName("回復：最大HPの 値 倍")] HealRatio,
    }

    [Serializable]
    public struct CardEffect
    {
        public EffectKind kind;
        public float value;
        public int turns;
        [Tooltip("ボスの偶奇制限・糸を無視する（直接ダメージ用）")]
        public bool ignoresRestriction;
    }

    [CreateAssetMenu(menuName = "Sqen/特殊カード")]
    public sealed class SpecialCardData : ScriptableObject
    {
        [SerializeField] string displayName;
        [SerializeField, TextArea] string description;
        [SerializeField] Rarity rarity;
        [SerializeField] CardRole role;
        [SerializeField] ExclusiveGroup exclusiveGroup;
        [SerializeField] List<CardEffect> effects = new();

        /// <summary>アセットのファイル名をそのまま ID にする。</summary>
        public string Id => name;
        public string DisplayName => displayName;
        public string Description => description;
        public Rarity Rarity => rarity;
        public CardRole Role => role;
        public ExclusiveGroup ExclusiveGroup => exclusiveGroup;
        public IReadOnlyList<CardEffect> Effects => effects;
    }
}
