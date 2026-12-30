using System;
using System.Linq;
using NUnit.Framework;

namespace Sqen.Tests
{
    public sealed class GameRunTests
    {
        GameDatabase database;

        [SetUp]
        public void SetUp() => database = TestCards.LoadDatabase();

        SpecialCardData Find(string name) => database.SpecialCards.Single(c => c.DisplayName == name);
        ItemData FindItem(string name) => database.Items.Single(i => i.DisplayName == name);
        SpecialCardData First(Rarity rarity, CardRole role) =>
            database.SpecialCards.First(c => c.Rarity == rarity && c.Role == role);

        static void Win(GameRun run)
        {
            run.Battle.Enemy.TakeDamage(run.Battle.Enemy.Hp);
            run.EnterResult();
        }

        static void SetCards(GameRun run, params SpecialCardData[] cards)
        {
            while (run.Player.SpecialCards.Count > 0) run.Player.RemoveSpecialCardAt(0);
            foreach (SpecialCardData card in cards) run.Player.AddSpecialCard(card);
        }

        // ---- 連戦 ----

        [Test]
        public void ずっと赤いトランプ兵と連戦しHPと特殊カードを引き継ぐ()
        {
            var run = new GameRun(database, new SystemRandomSource(1));
            run.Player.TakeDamage(7);
            SetCards(run, Find("双撃"));
            for (int wins = 1; wins <= 5; wins++)
            {
                Assert.That(run.Battle.Enemy.Data.DisplayName, Is.EqualTo("トランプ兵(赤)"));
                Assert.That(run.Battle.Enemy.Hp, Is.EqualTo(20));
                Win(run);
                Assert.That(run.Wins, Is.EqualTo(wins));
                if (run.ItemOffers.Count > 0) run.TakeItem(0);
                run.StartNextBattle();
            }
            Assert.That(run.Player.Hp, Is.EqualTo(43));
            Assert.That(run.Player.SpecialCards.Single(), Is.EqualTo(Find("双撃")));
        }

        [Test]
        public void 勝つまでリザルトに進めず次の戦闘にも行けない()
        {
            var run = new GameRun(database, new FixedRandom());
            Assert.Throws<InvalidOperationException>(run.EnterResult);
            Assert.Throws<InvalidOperationException>(run.StartNextBattle);
        }

        [Test]
        public void ブタで倒して上限を超えたら捨ててからリザルトに進む()
        {
            var run = new GameRun(database, new FixedRandom());
            SetCards(run, Enumerable.Repeat(Find("ハートの剣"), 6).ToArray());
            run.Battle.Enemy.TakeDamage(18);
            run.Battle.SetHandForTest(TestCards.Parse("S2 H5 D9 CJ SK"));
            run.Battle.Attack();
            Assert.That(run.Battle.Phase, Is.EqualTo(BattlePhase.Discarding));
            Assert.Throws<InvalidOperationException>(run.EnterResult);
            run.Battle.DiscardSpecialCard(0);
            run.EnterResult();
            Assert.That(run.InResult);
        }

        // ---- 合成 ----

        [Test]
        public void バトル中は合成できない()
        {
            var run = new GameRun(database, new FixedRandom());
            SetCards(run, Find("溜め攻撃"), Find("ハートの剣"));
            Assert.Throws<InvalidOperationException>(() => run.Synthesize(0, 1));
            Assert.That(run.Player.SpecialCards.Count, Is.EqualTo(2));
        }

        [Test]
        public void 合成すると素材2枚が消えて1枚増える()
        {
            var run = new GameRun(database, new FixedRandom());
            SetCards(run, Find("溜め攻撃"), Find("女王の盾"), Find("ハートの剣"));
            Win(run);
            SpecialCardData result = run.Synthesize(2, 0);
            Assert.That((result.Rarity, result.Role), Is.EqualTo((Rarity.R, CardRole.Main)));
            Assert.That(run.Player.SpecialCards, Is.EqualTo(new[] { Find("女王の盾"), result }));
            Assert.Throws<ArgumentException>(() => run.Synthesize(0, 0));
        }

        [TestCase(Rarity.G, Rarity.G, Rarity.C, Rarity.C)]
        [TestCase(Rarity.C, Rarity.C, Rarity.R, Rarity.R)]
        [TestCase(Rarity.R, Rarity.R, Rarity.SR, Rarity.SR)]
        [TestCase(Rarity.SR, Rarity.SR, Rarity.SSR, Rarity.SSR)]
        [TestCase(Rarity.SSR, Rarity.SSR, Rarity.SSR, Rarity.SSR)]
        [TestCase(Rarity.G, Rarity.C, Rarity.C, Rarity.R)]
        [TestCase(Rarity.C, Rarity.R, Rarity.R, Rarity.SR)]
        [TestCase(Rarity.R, Rarity.SR, Rarity.SR, Rarity.SSR)]
        [TestCase(Rarity.SR, Rarity.SSR, Rarity.SSR, Rarity.SSR)]
        public void 合成後のレア(Rarity a, Rarity b, Rarity kept, Rarity upgraded)
        {
            SpecialCardData first = database.SpecialCards.First(c => c.Rarity == a);
            SpecialCardData second = database.SpecialCards.First(c => c.Rarity == b);
            foreach ((SpecialCardData x, SpecialCardData y) in new[] { (first, second), (second, first) })
            {
                SynthesisOdds odds = Synthesis.GetOdds(x, y, database.BattleConfig);
                Assert.That((odds.Kept, odds.Upgraded), Is.EqualTo((kept, upgraded)));
                Assert.That(odds.UpgradeRate, Is.EqualTo(0.5f));
            }
        }

        [TestCase(Rarity.G, Rarity.R)]
        [TestCase(Rarity.G, Rarity.SR)]
        [TestCase(Rarity.G, Rarity.SSR)]
        [TestCase(Rarity.C, Rarity.SR)]
        [TestCase(Rarity.C, Rarity.SSR)]
        [TestCase(Rarity.R, Rarity.SSR)]
        public void 二段階以上離れていると合成できずカードは消えない(Rarity a, Rarity b)
        {
            var run = new GameRun(database, new FixedRandom());
            SetCards(run, database.SpecialCards.First(c => c.Rarity == a), database.SpecialCards.First(c => c.Rarity == b));
            Win(run);
            Assert.That(Synthesis.CanCombine(run.Player.SpecialCards[0], run.Player.SpecialCards[1]), Is.False);
            Assert.Throws<InvalidOperationException>(() => run.Synthesize(0, 1));
            Assert.That(run.Player.SpecialCards.Count, Is.EqualTo(2));
        }

        [Test]
        public void 役割は素材から引き継ぎGを含むと主役6割()
        {
            float Rate(SpecialCardData a, SpecialCardData b) => Synthesis.GetOdds(a, b, database.BattleConfig).MainRate;
            SpecialCardData garbage = First(Rarity.G, CardRole.Material);
            SpecialCardData main = First(Rarity.C, CardRole.Main);
            SpecialCardData support = First(Rarity.C, CardRole.Support);

            Assert.That(Rate(main, main), Is.EqualTo(1f));
            Assert.That(Rate(main, support), Is.EqualTo(0.5f));
            Assert.That(Rate(support, support), Is.EqualTo(0f));
            Assert.That(Rate(garbage, garbage), Is.EqualTo(0.6f));
            Assert.That(Rate(garbage, support), Is.EqualTo(0.6f));
        }

        [Test]
        public void 実際に抽選しても確率どおりになる()
        {
            const int count = 20000;
            var random = new SystemRandomSource(1);
            SpecialCardData[] results = Enumerable.Range(0, count)
                .Select(_ => Synthesis.Draw(First(Rarity.G, CardRole.Material), First(Rarity.C, CardRole.Support), database, random))
                .ToArray();
            Assert.That(results.All(c => c.Rarity is Rarity.C or Rarity.R));
            Assert.That(results.Count(c => c.Rarity == Rarity.R) / (double)count, Is.EqualTo(0.5).Within(0.02));
            Assert.That(results.Count(c => c.Role == CardRole.Main) / (double)count, Is.EqualTo(0.6).Within(0.02));
        }

        // ---- アイテム ----

        [Test]
        public void アイテムは2勝ごとに3択で選ぶまで次に進めない()
        {
            var run = new GameRun(database, new SystemRandomSource(1));
            Win(run);
            Assert.That(run.ItemOffers, Is.Empty);
            run.StartNextBattle();
            Win(run);
            Assert.That(run.ItemOffers.Count, Is.EqualTo(3));
            Assert.That(run.ItemOffers, Is.Unique);
            Assert.Throws<InvalidOperationException>(run.StartNextBattle);
            ItemData item = run.ItemOffers[1];
            run.TakeItem(1);
            Assert.That(run.Player.Items.Single(), Is.EqualTo(item));
            run.StartNextBattle();
        }

        [Test]
        public void アイテムはターンを使わず何個でも使える()
        {
            var run = new GameRun(database, new FixedRandom());
            run.Player.TakeDamage(20);
            foreach (ItemData item in database.Items) run.Player.AddItem(item);

            run.Battle.UseItem(FindItem("回復アイテム"));
            Assert.That(run.Player.Hp, Is.EqualTo(45));
            run.Battle.UseItem(FindItem("防御アイテム"));
            run.Battle.UseItem(FindItem("遅延アイテム"));
            Assert.That(run.Battle.Turn, Is.EqualTo(1));
            Assert.That(run.Battle.Enemy.TurnsUntilAction, Is.EqualTo(2));
            Assert.That(run.Battle.Guard.Multiplier, Is.EqualTo(0.7m));

            run.Battle.UseItem(FindItem("固定ダメージアイテム"));
            Assert.That(run.Battle.Phase, Is.EqualTo(BattlePhase.Won));
            Assert.That(run.Player.Items, Is.Empty);
        }

        [Test]
        public void 持っていないアイテムは使えない()
        {
            var run = new GameRun(database, new FixedRandom());
            Assert.Throws<InvalidOperationException>(() => run.Battle.UseItem(database.Items[0]));
        }
    }
}
