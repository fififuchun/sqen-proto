using System;
using System.Collections.Generic;
using System.Linq;

namespace Sqen
{
    public enum BattlePhase
    {
        PlayerTurn,
        /// <summary>特殊カードが上限を超えていて、捨てる1枚を選ぶまで進めない。</summary>
        Discarding,
        Won,
        Lost,
    }

    /// <summary>手札を書き換える特殊カードの対象。必要な項目だけ入れる。</summary>
    public sealed class CardTarget
    {
        /// <summary>書き換える手札の位置。</summary>
        public int HandIndex;
        /// <summary>複製の元にする手札の位置。</summary>
        public int SourceIndex;
        /// <summary>数字をずらす向き。+1 か -1。</summary>
        public int Direction;
        public Suit Suit;
        /// <summary>自由に変更する手札の位置と、変更後のカード。</summary>
        public IReadOnlyDictionary<int, Card> Edits;
    }

    /// <summary>1回の戦闘。画面には依存しない。</summary>
    public sealed class Battle
    {
        public const int HandSize = 5;

        readonly GameDatabase database;
        readonly IRandomSource random;
        readonly Deck deck;
        readonly Card[] hand = new Card[HandSize];
        readonly HashSet<ExclusiveGroup> usedGroups = new();
        readonly List<string> log = new();

        public Battle(GameDatabase database, PlayerState player, EnemyData enemy, IRandomSource random)
        {
            this.database = database;
            this.random = random;
            Player = player;
            Enemy = new EnemyState(enemy);
            deck = new Deck(random);
            log.Add($"{enemy.DisplayName} があらわれた");
            StartTurn();
        }

        BattleConfig Config => database.BattleConfig;

        public PlayerState Player { get; }
        public EnemyState Enemy { get; }
        public AttackBuff Buff { get; } = new();
        public DamageGuard Guard { get; } = new();
        public IReadOnlyList<Card> Hand => hand;
        public IReadOnlyList<string> Log => log;
        public int Turn { get; private set; }
        public int ExchangesLeft { get; private set; }

        public HandRankEntry CurrentRank => database.HandRankTable.Get(HandEvaluator.Evaluate(hand));
        public int ExpectedDamage => Buff.Calculate(CurrentRank.baseDamage);
        public bool CanGenerate => Phase == BattlePhase.PlayerTurn && CurrentRank.rank != HandRank.HighCard;

        public BattlePhase Phase
        {
            get
            {
                if (Player.Hp <= 0) return BattlePhase.Lost;
                if (Player.IsOverLimit) return BattlePhase.Discarding;
                return Enemy.Hp <= 0 ? BattlePhase.Won : BattlePhase.PlayerTurn;
            }
        }

        public void Exchange(IReadOnlyCollection<int> handIndexes)
        {
            RequirePlayerTurn();
            if (ExchangesLeft <= 0) throw new InvalidOperationException("このターンはもう交換できません");
            int[] indexes = handIndexes.Distinct().ToArray();
            if (indexes.Length == 0 || indexes.Length > Config.MaxExchangeCards)
                throw new ArgumentException($"交換できるのは 1〜{Config.MaxExchangeCards} 枚です");

            foreach (int index in indexes) RequireHandIndex(index);
            foreach (int index in indexes) hand[index] = deck.Draw();
            ExchangesLeft--;
            log.Add($"手札を {indexes.Length} 枚交換した");
        }

        /// <summary>使えないときは reason に理由が入る。</summary>
        public bool CanUse(SpecialCardData card, out string reason)
        {
            reason = null;
            if (Phase != BattlePhase.PlayerTurn) reason = "今は使えません";
            else if (card.Effects.Count == 0) reason = "単体では使えません";
            else if (usedGroups.Contains(card.ExclusiveGroup)) reason = "同じ種類のカードは1ターンに1枚だけです";
            // バフは攻撃するまで残るので、前のターンの連続発動とも重ねられない
            else if (Buff.HasRepeat && card.Effects.Any(e => e.kind == EffectKind.RepeatAttack))
                reason = "連続発動は重ねがけできません";
            return reason == null;
        }

        public void UseSpecialCard(int index, CardTarget target = null)
        {
            SpecialCardData card = Player.SpecialCards[index];
            if (!CanUse(card, out string reason)) throw new InvalidOperationException(reason);
            // 途中で失敗してカードだけ消えることがないよう、先に対象を確かめる
            foreach (CardEffect effect in card.Effects) ValidateTarget(effect, target);

            Player.RemoveSpecialCardAt(index);
            if (card.ExclusiveGroup != ExclusiveGroup.None) usedGroups.Add(card.ExclusiveGroup);
            log.Add($"「{card.DisplayName}」を使った");
            foreach (CardEffect effect in card.Effects) Apply(effect, target);
            LogIfWon();
        }

        /// <summary>行動を使わず、1ターンに何個でも使える。</summary>
        public void UseItem(ItemData item)
        {
            RequirePlayerTurn();
            if (!Player.Items.Contains(item)) throw new InvalidOperationException("持っていないアイテムです");
            foreach (CardEffect effect in item.Effects) ValidateTarget(effect, null);

            Player.RemoveItem(item);
            log.Add($"「{item.DisplayName}」を使った");
            foreach (CardEffect effect in item.Effects) Apply(effect, null);
            LogIfWon();
        }

        public void DiscardSpecialCard(int index)
        {
            if (Phase != BattlePhase.PlayerTurn && Phase != BattlePhase.Discarding)
                throw new InvalidOperationException("今は捨てられません");
            log.Add($"「{Player.SpecialCards[index].DisplayName}」を捨てた");
            Player.RemoveSpecialCardAt(index);
        }

        public void Attack()
        {
            RequirePlayerTurn();
            HandRankEntry rank = CurrentRank;
            int damage = ExpectedDamage;
            Buff.Clear();
            Enemy.TakeDamage(damage);
            log.Add($"{rank.displayName}で攻撃、{damage} ダメージ");
            if (rank.rank == HandRank.HighCard) Gain(Config.GarbageCard);
            LogIfWon();
            EndTurn();
        }

        public void Generate()
        {
            RequirePlayerTurn();
            if (!CanGenerate) throw new InvalidOperationException("ブタではカード生成できません");
            Gain(SpecialCardLottery.Draw(
                database.SpecialCards, CurrentRank.generation, Config.MainRoleRate, random));
            EndTurn();
        }

        public void Defend()
        {
            RequirePlayerTurn();
            Guard.AddReduction(Config.DefendMultiplier, 1);
            log.Add("防御の構えをとった");
            EndTurn();
        }

        void Gain(SpecialCardData card)
        {
            Player.AddSpecialCard(card);
            log.Add($"[{card.Rarity}]「{card.DisplayName}」を手に入れた");
        }

        void StartTurn()
        {
            Turn++;
            ExchangesLeft = Config.ExchangesPerTurn;
            usedGroups.Clear();
            deck.Shuffle();
            for (int i = 0; i < HandSize; i++) hand[i] = deck.Draw();
        }

        void EndTurn()
        {
            if (Enemy.Hp <= 0) return;
            if (Enemy.CountDown()) ActEnemy();
            Guard.EndTurn();
            if (Player.Hp <= 0) log.Add("力尽きた…");
            else StartTurn();
        }

        void ActEnemy()
        {
            if (Enemy.ChargedDamage is int charged)
            {
                Enemy.ClearCharge();
                HitPlayer(charged, "強化攻撃");
                return;
            }

            double roll = random.NextValue();
            foreach (EnemySpecialAction action in Enemy.Data.SpecialActions)
            {
                if (roll >= action.probability)
                {
                    roll -= action.probability;
                    continue;
                }
                switch (action.kind)
                {
                    case EnemyActionKind.Charge:
                        Enemy.Charge(action.value);
                        log.Add($"{Enemy.Data.DisplayName} は力をためている");
                        return;
                    default:
                        throw new NotSupportedException(action.kind.ToString());
                }
            }
            HitPlayer(Enemy.Data.Attack, "攻撃");
        }

        void HitPlayer(int damage, string actionName)
        {
            int taken = Guard.Absorb(damage);
            Player.TakeDamage(taken);
            log.Add($"{Enemy.Data.DisplayName} の{actionName}、{taken} ダメージを受けた");
        }

        static void ValidateTarget(CardEffect effect, CardTarget target)
        {
            switch (effect.kind)
            {
                case EffectKind.ShiftRank:
                    RequireTarget(target);
                    RequireHandIndex(target.HandIndex);
                    if (Math.Abs(target.Direction) != 1) throw new ArgumentException("向きは +1 か -1 です");
                    break;
                case EffectKind.CopyCard:
                    RequireTarget(target);
                    RequireHandIndex(target.HandIndex);
                    RequireHandIndex(target.SourceIndex);
                    if (target.HandIndex == target.SourceIndex) throw new ArgumentException("別の手札を選んでください");
                    break;
                case EffectKind.UnifySuit:
                    RequireTarget(target);
                    break;
                case EffectKind.FreeEdit:
                    RequireTarget(target);
                    if (target.Edits == null || target.Edits.Count == 0 || target.Edits.Count > (int)effect.value)
                        throw new ArgumentException($"変更できるのは 1〜{(int)effect.value} 枚です");
                    foreach (int index in target.Edits.Keys) RequireHandIndex(index);
                    break;
            }
        }

        void Apply(CardEffect effect, CardTarget target)
        {
            switch (effect.kind)
            {
                case EffectKind.AddDamage:
                    Buff.Add((int)effect.value);
                    break;
                case EffectKind.MultiplyDamage:
                    Buff.Multiply(effect.value);
                    break;
                case EffectKind.RepeatAttack:
                    Buff.SetRepeat((int)effect.value);
                    break;
                case EffectKind.DirectDamage:
                    // 偶奇制限・糸はボスの実装で足す。そのとき effect.ignoresRestriction を見る
                    Enemy.TakeDamage((int)effect.value);
                    log.Add($"{(int)effect.value} の直接ダメージ");
                    break;
                case EffectKind.ShiftRank:
                    hand[target.HandIndex] = hand[target.HandIndex].Shifted(target.Direction * (int)effect.value);
                    break;
                case EffectKind.CopyCard:
                    hand[target.HandIndex] = hand[target.SourceIndex];
                    break;
                case EffectKind.UnifySuit:
                    for (int i = 0; i < hand.Length; i++) hand[i] = hand[i].WithSuit(target.Suit);
                    break;
                case EffectKind.FreeEdit:
                    foreach (KeyValuePair<int, Card> edit in target.Edits) hand[edit.Key] = edit.Value;
                    break;
                case EffectKind.ReduceDamage:
                    Guard.AddReduction(effect.value, effect.turns);
                    break;
                case EffectKind.NullifyDamage:
                    Guard.AddNullify((int)effect.value, effect.turns);
                    break;
                case EffectKind.DelayEnemy:
                    Enemy.Delay(effect.turns);
                    break;
                case EffectKind.HealAmount:
                    Player.Heal((int)effect.value);
                    break;
                case EffectKind.HealRatio:
                    Player.Heal((int)Math.Floor(Player.MaxHp * (decimal)effect.value));
                    break;
                default:
                    throw new NotSupportedException(effect.kind.ToString());
            }
        }

        void LogIfWon()
        {
            if (Enemy.Hp <= 0) log.Add($"{Enemy.Data.DisplayName} を倒した！");
        }

        void RequirePlayerTurn()
        {
            if (Phase != BattlePhase.PlayerTurn) throw new InvalidOperationException("今は行動できません");
        }

        static void RequireTarget(CardTarget target)
        {
            if (target == null) throw new ArgumentException("対象を選んでください");
        }

        static void RequireHandIndex(int index)
        {
            if (index < 0 || index >= HandSize) throw new ArgumentOutOfRangeException(nameof(index), index, null);
        }

        internal void SetHandForTest(params Card[] cards) => cards.CopyTo(hand, 0);
    }
}
