using System;
using System.Collections.Generic;

namespace Sqen
{
    /// <summary>最初から遊んでゲームオーバーになるまで。戦闘とリザルトをくり返す。</summary>
    public sealed class GameRun
    {
        readonly GameDatabase database;
        readonly IRandomSource random;
        readonly List<ItemData> itemOffers = new();

        public GameRun(GameDatabase database, IRandomSource random)
        {
            this.database = database;
            this.random = random;
            Player = new PlayerState(database.BattleConfig);
            StartBattle();
        }

        public PlayerState Player { get; }
        public Battle Battle { get; private set; }
        public int Wins { get; private set; }

        /// <summary>リザルト画面にいる間だけ true。合成できるのはこの間だけ。</summary>
        public bool InResult { get; private set; }

        /// <summary>報酬の候補。1つ選ぶと空になる。</summary>
        public IReadOnlyList<ItemData> ItemOffers => itemOffers;

        public void EnterResult()
        {
            if (InResult || Battle.Phase != BattlePhase.Won) throw new InvalidOperationException("まだ勝っていません");
            InResult = true;
            Wins++;
            if (Wins % database.BattleConfig.ItemRewardInterval == 0) OfferItems();
        }

        public SpecialCardData Synthesize(int first, int second)
        {
            RequireResult();
            if (first == second) throw new ArgumentException("別のカードを選んでください");
            IReadOnlyList<SpecialCardData> cards = Player.SpecialCards;
            SpecialCardData result = Synthesis.Draw(cards[first], cards[second], database, random);
            // 後ろから消さないと位置がずれる
            Player.RemoveSpecialCardAt(Math.Max(first, second));
            Player.RemoveSpecialCardAt(Math.Min(first, second));
            Player.AddSpecialCard(result);
            return result;
        }

        public void TakeItem(int offerIndex)
        {
            RequireResult();
            Player.AddItem(itemOffers[offerIndex]);
            itemOffers.Clear();
        }

        public void StartNextBattle()
        {
            RequireResult();
            if (itemOffers.Count > 0) throw new InvalidOperationException("アイテムを選んでください");
            InResult = false;
            StartBattle();
        }

        void StartBattle() => Battle = new Battle(database, Player, database.LoopEnemy, random);

        void OfferItems()
        {
            var pool = new List<ItemData>(database.Items);
            for (int i = 0; i < database.BattleConfig.ItemOfferCount && pool.Count > 0; i++)
            {
                int index = random.NextIndex(pool.Count);
                itemOffers.Add(pool[index]);
                pool.RemoveAt(index);
            }
        }

        void RequireResult()
        {
            if (!InResult) throw new InvalidOperationException("リザルト画面でだけできます");
        }
    }
}
