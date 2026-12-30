using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Sqen.Tests
{
    public sealed class BattleTests
    {
        const string OnePair = "S2 H2 D9 CJ SK";
        const string HighCard = "S2 H5 D9 CJ SK";

        GameDatabase database;
        PlayerState player;

        [SetUp]
        public void SetUp()
        {
            database = TestCards.LoadDatabase();
            player = new PlayerState(database.BattleConfig);
            while (player.SpecialCards.Count > 0) player.RemoveSpecialCardAt(0);
        }

        Battle StartBattle(string enemy = "トランプ兵(赤)", params double[] randomValues) =>
            new(database, player, database.Enemies.Single(e => e.DisplayName == enemy), new FixedRandom(randomValues));

        SpecialCardData Find(string name) => database.SpecialCards.Single(c => c.DisplayName == name);

        void Give(params string[] names)
        {
            foreach (string name in names) player.AddSpecialCard(Find(name));
        }

        static void SetHand(Battle battle, string hand) => battle.SetHandForTest(TestCards.Parse(hand));

        [Test]
        public void 初期状態は仕様どおり()
        {
            var fresh = new PlayerState(database.BattleConfig);
            Assert.That(fresh.Hp, Is.EqualTo(50));
            Assert.That(fresh.SpecialCardLimit, Is.EqualTo(6));
            Assert.That(fresh.SpecialCards.Select(c => c.DisplayName), Is.EqualTo(new[] { "溜め攻撃", "歪んだ針" }));
        }

        [Test]
        public void 仕様書の計算例は144ダメージ()
        {
            Battle battle = StartBattle();
            SetHand(battle, OnePair);
            Give("双撃", "騎士の一撃", "溜め攻撃", "ハートの剣");
            while (player.SpecialCards.Count > 0) battle.UseSpecialCard(0);
            Assert.That(battle.ExpectedDamage, Is.EqualTo(144));
        }

        [Test]
        public void 倍率をかけたダメージは切り捨て()
        {
            Battle battle = StartBattle();
            SetHand(battle, HighCard);
            Give("溜め攻撃");
            battle.UseSpecialCard(0);
            battle.Attack();
            Assert.That(battle.Enemy.Hp, Is.EqualTo(20 - 7));
        }

        [Test]
        public void バフは防御しても残り攻撃すると消える()
        {
            Battle battle = StartBattle();
            Give("ハートの剣");
            battle.UseSpecialCard(0);
            battle.Defend();
            Assert.That(battle.Buff.Addition, Is.EqualTo(12));
            SetHand(battle, HighCard);
            battle.Attack();
            Assert.That(battle.Enemy.Hp, Is.EqualTo(3));
            Assert.That(battle.Buff.Addition, Is.Zero);
        }

        [Test]
        public void 防御すると被ダメージは半減する()
        {
            Battle battle = StartBattle();
            battle.Defend();
            Assert.That(player.Hp, Is.EqualTo(48));
        }

        [Test]
        public void 軽減は掛け算で重なり毒煙は2ターン続く()
        {
            Battle battle = StartBattle();
            Give("毒煙");
            battle.UseSpecialCard(0);
            battle.Defend();
            Assert.That(player.Hp, Is.EqualTo(49), "4 × 0.5 × 0.5");
            battle.Defend();
            Assert.That(player.Hp, Is.EqualTo(48), "2ターン目も毒煙が残る");
            battle.Defend();
            Assert.That(player.Hp, Is.EqualTo(46), "3ターン目は防御だけ");
        }

        [Test]
        public void ブタで攻撃するとガーベッジが手に入り生成はできない()
        {
            Battle battle = StartBattle();
            SetHand(battle, HighCard);
            Assert.That(battle.CanGenerate, Is.False);
            Assert.Throws<InvalidOperationException>(battle.Generate);
            battle.Attack();
            Assert.That(player.SpecialCards.Single().Rarity, Is.EqualTo(Rarity.G));
            Assert.That(battle.CanUse(player.SpecialCards[0], out _), Is.False);
        }

        [Test]
        public void 生成はレアと役割を順に抽選しダメージはない()
        {
            // 0.96 → ワンペアの R（95%〜100%）、0.7 → 補助
            Battle battle = StartBattle("トランプ兵(赤)", 0.96, 0.7);
            SetHand(battle, OnePair);
            battle.Generate();
            SpecialCardData card = player.SpecialCards.Single();
            Assert.That((card.Rarity, card.Role), Is.EqualTo((Rarity.R, CardRole.Support)));
            Assert.That(battle.Enemy.Hp, Is.EqualTo(20));
        }

        [Test]
        public void 上限を超えたら1枚捨てるまで行動できない()
        {
            Battle battle = StartBattle();
            Give("ハートの剣", "ハートの剣", "ハートの剣", "ハートの剣", "ハートの剣", "ハートの剣");
            SetHand(battle, OnePair);
            battle.Generate();
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Discarding));
            Assert.Throws<InvalidOperationException>(battle.Attack);
            battle.DiscardSpecialCard(6);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.PlayerTurn));
        }

        [Test]
        public void 同じ種類は1ターンに1枚だけで次のターンには使える()
        {
            Battle battle = StartBattle();
            Give("毒煙", "ティーカップの癒やし", "歪んだ針");
            battle.UseSpecialCard(0);
            Assert.That(battle.CanUse(Find("ティーカップの癒やし"), out _), Is.False);
            Assert.That(battle.CanUse(Find("歪んだ針"), out _), Is.True, "種類が違えば使える");
            battle.Defend();
            Assert.That(battle.CanUse(Find("ティーカップの癒やし"), out _), Is.True);
        }

        [Test]
        public void 連続発動はターンをまたいでも重ねられない()
        {
            Battle battle = StartBattle();
            Give("双撃", "三重の舞");
            battle.UseSpecialCard(0);
            battle.Defend();
            Assert.That(battle.CanUse(Find("三重の舞"), out _), Is.False);
            Assert.That(battle.Buff.RepeatCount, Is.EqualTo(2));
        }

        [Test]
        public void いばらの床は直接ダメージと遅延()
        {
            Battle battle = StartBattle();
            Give("いばらの床");
            battle.UseSpecialCard(0);
            Assert.That(battle.Enemy.Hp, Is.EqualTo(8));
            battle.Defend();
            Assert.That(player.Hp, Is.EqualTo(50), "1ターン遅れる");
            battle.Defend();
            Assert.That(player.Hp, Is.EqualTo(48));
        }

        [Test]
        public void 直接ダメージで倒すと敵は行動しない()
        {
            Battle battle = StartBattle();
            Give("切り裂きジャック");
            battle.UseSpecialCard(0);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Won));
            Assert.That(player.Hp, Is.EqualTo(50));
        }

        [Test]
        public void 芋虫スープは半分回復して3ターン遅延()
        {
            player.TakeDamage(40);
            Battle battle = StartBattle();
            Give("芋虫スープ");
            battle.UseSpecialCard(0);
            Assert.That(player.Hp, Is.EqualTo(35));
            Assert.That(battle.Enemy.TurnsUntilAction, Is.EqualTo(4));
        }

        [Test]
        public void 女王の盾は全回復して1回だけ無効()
        {
            player.TakeDamage(40);
            Battle battle = StartBattle();
            Give("女王の盾");
            battle.UseSpecialCard(0);
            battle.Defend();
            Assert.That(player.Hp, Is.EqualTo(50));
            battle.Defend();
            Assert.That(player.Hp, Is.EqualTo(48));
        }

        [Test]
        public void 青いトランプ兵は強化待機の次に10ダメージ()
        {
            Battle battle = StartBattle("トランプ兵(青)", 0.34);
            Give("毒煙");
            battle.UseSpecialCard(0);
            battle.Defend();
            Assert.That(player.Hp, Is.EqualTo(50));
            Assert.That(battle.Enemy.ChargedDamage, Is.EqualTo(10));
            battle.Defend();
            Assert.That(player.Hp, Is.EqualTo(48), "10 × 0.5 × 0.5 = 2.5 → 2");
            Assert.That(battle.Enemy.ChargedDamage, Is.Null);
        }

        [Test]
        public void 手札を書き換えるカード()
        {
            Battle battle = StartBattle();
            Give("歪んだ針");
            SetHand(battle, HighCard);
            battle.UseSpecialCard(0, new CardTarget { HandIndex = 4, Direction = 1 });
            Assert.That(battle.Hand[4], Is.EqualTo(new Card(Suit.Spade, 1)));

            battle = StartBattle();
            Give("双子の鏡");
            SetHand(battle, HighCard);
            battle.UseSpecialCard(0, new CardTarget { HandIndex = 0, SourceIndex = 4 });
            Assert.That(battle.Hand[0], Is.EqualTo(battle.Hand[4]));
            Assert.That(battle.CurrentRank.rank, Is.EqualTo(HandRank.OnePair));

            battle = StartBattle();
            Give("スートの勅令");
            battle.UseSpecialCard(0, new CardTarget { Suit = Suit.Heart });
            Assert.That(battle.Hand.All(c => c.Suit == Suit.Heart));

            battle = StartBattle();
            Give("チェシャの気まぐれ");
            SetHand(battle, "H10 HJ HQ C2 C3");
            battle.UseSpecialCard(0, new CardTarget
            {
                Edits = new Dictionary<int, Card> { [3] = new(Suit.Heart, 13), [4] = new(Suit.Heart, 1) },
            });
            Assert.That(battle.CurrentRank.rank, Is.EqualTo(HandRank.RoyalStraightFlush));
        }

        [Test]
        public void 対象がないときカードは消えない()
        {
            Battle battle = StartBattle();
            Give("歪んだ針");
            Assert.Throws<ArgumentException>(() => battle.UseSpecialCard(0));
            Assert.That(player.SpecialCards.Count, Is.EqualTo(1));
        }

        [Test]
        public void 交換は1ターン1回で同じカードは来ない()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var battle = new Battle(database, player, database.Enemies[0], new SystemRandomSource(seed));
                Card[] before = battle.Hand.ToArray();
                battle.Exchange(new[] { 0, 1, 2, 3, 4 });
                Assert.That(before.Concat(battle.Hand), Is.Unique);
                Assert.Throws<InvalidOperationException>(() => battle.Exchange(new[] { 0 }));
            }
        }

        [Test]
        public void HPが0になると負け()
        {
            player.TakeDamage(48);
            Battle battle = StartBattle();
            battle.Defend();
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Lost));
        }
    }
}
