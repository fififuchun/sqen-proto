using System.Collections.Generic;
using UnityEngine;

namespace Sqen
{
    /// <summary>アイテム。効果は特殊カードと同じ部品で作る。手札を選ぶ効果は使えない。</summary>
    [CreateAssetMenu(menuName = "Sqen/アイテム")]
    public sealed class ItemData : ScriptableObject
    {
        [SerializeField] string displayName;
        [SerializeField, TextArea] string description;
        [SerializeField] List<CardEffect> effects = new();

        public string Id => name;
        public string DisplayName => displayName;
        public string Description => description;
        public IReadOnlyList<CardEffect> Effects => effects;
    }
}
