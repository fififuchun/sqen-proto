using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sqen
{
    [Serializable]
    public struct RarityWeights
    {
        public float g, c, r, sr, ssr;

        public float this[Rarity rarity] => rarity switch
        {
            Rarity.G => g,
            Rarity.C => c,
            Rarity.R => r,
            Rarity.SR => sr,
            _ => ssr,
        };

        public float Total => g + c + r + sr + ssr;
    }

    [Serializable]
    public struct HandRankEntry
    {
        public HandRank rank;
        public string displayName;
        public int baseDamage;
        [Tooltip("カード生成で出るレアの確率（%）")] public RarityWeights generation;
    }

    [CreateAssetMenu(menuName = "Sqen/役の表")]
    public sealed class HandRankTable : ScriptableObject
    {
        [SerializeField] List<HandRankEntry> entries = new();

        public IReadOnlyList<HandRankEntry> Entries => entries;

        public HandRankEntry Get(HandRank rank)
        {
            foreach (HandRankEntry entry in entries)
            {
                if (entry.rank == rank) return entry;
            }
            throw new InvalidOperationException($"役の表に {rank} がありません");
        }
    }
}
