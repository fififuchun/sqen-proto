using System;
using System.Collections.Generic;

namespace Sqen
{
    /// <summary>主人公。HP・特殊カード・アイテムは戦闘をまたいで残る。</summary>
    public sealed class PlayerState
    {
        readonly List<SpecialCardData> specialCards;
        readonly List<ItemData> items = new();

        public PlayerState(BattleConfig config)
        {
            MaxHp = config.PlayerMaxHp;
            Hp = MaxHp;
            SpecialCardLimit = config.SpecialCardLimit;
            specialCards = new List<SpecialCardData>(config.InitialSpecialCards);
        }

        public int MaxHp { get; }
        public int Hp { get; private set; }
        public int SpecialCardLimit { get; }
        public IReadOnlyList<SpecialCardData> SpecialCards => specialCards;
        public IReadOnlyList<ItemData> Items => items;
        public bool IsOverLimit => specialCards.Count > SpecialCardLimit;

        internal void TakeDamage(int amount) => Hp = Math.Max(0, Hp - amount);
        internal void Heal(int amount) => Hp = Math.Min(MaxHp, Hp + amount);
        internal void AddSpecialCard(SpecialCardData card) => specialCards.Add(card);
        internal void RemoveSpecialCardAt(int index) => specialCards.RemoveAt(index);
        internal void AddItem(ItemData item) => items.Add(item);
        internal void RemoveItem(ItemData item) => items.Remove(item);
    }

    public sealed class EnemyState
    {
        public EnemyState(EnemyData data)
        {
            Data = data;
            Hp = data.MaxHp;
            TurnsUntilAction = data.ActionInterval;
        }

        public EnemyData Data { get; }
        public int Hp { get; private set; }
        public int TurnsUntilAction { get; private set; }

        /// <summary>強化待機中なら、次の行動で与えるダメージ。</summary>
        public int? ChargedDamage { get; private set; }

        internal void TakeDamage(int amount) => Hp = Math.Max(0, Hp - amount);
        internal void Delay(int turns) => TurnsUntilAction += turns;
        internal void Charge(int damage) => ChargedDamage = damage;
        internal void ClearCharge() => ChargedDamage = null;

        /// <summary>カウントを1減らし、行動する番なら true を返してカウントを戻す。</summary>
        internal bool CountDown()
        {
            TurnsUntilAction--;
            if (TurnsUntilAction > 0) return false;
            TurnsUntilAction = Data.ActionInterval;
            return true;
        }
    }
}
