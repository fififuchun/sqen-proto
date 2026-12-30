using System;
using System.Linq;
using NUnit.Framework;

namespace Sqen.Tests
{
    /// <summary>ScriptableObject の入れ忘れや入れ間違いを見つける。</summary>
    public sealed class GameDataTests
    {
        GameDatabase database;

        [SetUp]
        public void SetUp() => database = TestCards.LoadDatabase();

        [Test]
        public void 特殊カードは20種と素材1種()
        {
            Assert.That(database.SpecialCards, Has.None.Null);
            Assert.That(database.SpecialCards.Select(c => c.DisplayName), Is.Unique);
            Assert.That(database.SpecialCards.Count(c => c.Role == CardRole.Main), Is.EqualTo(12));
            Assert.That(database.SpecialCards.Count(c => c.Role == CardRole.Support), Is.EqualTo(8));
            Assert.That(database.SpecialCards.Count(c => c.Role == CardRole.Material), Is.EqualTo(1));
        }

        [Test]
        public void 重ねがけできるのは加算と乗算だけ()
        {
            foreach (SpecialCardData card in database.SpecialCards.Where(c => c.Role != CardRole.Material))
            {
                bool stackable = card.Effects.All(e => e.kind is EffectKind.AddDamage or EffectKind.MultiplyDamage);
                Assert.That(card.ExclusiveGroup == ExclusiveGroup.None, Is.EqualTo(stackable), card.DisplayName);
            }
        }

        [Test]
        public void 役の表はすべての役をふくみ確率の合計は100()
        {
            foreach (HandRank rank in Enum.GetValues(typeof(HandRank)))
            {
                Assert.That(database.HandRankTable.Get(rank).generation.Total, Is.EqualTo(100f), rank.ToString());
            }
        }

        [Test]
        public void 生成で出るレアには主役と補助が両方ある()
        {
            foreach (Rarity rarity in new[] { Rarity.C, Rarity.R, Rarity.SR, Rarity.SSR })
            {
                Assert.That(database.SpecialCards.Any(c => c.Rarity == rarity && c.Role == CardRole.Main), rarity.ToString());
                Assert.That(database.SpecialCards.Any(c => c.Rarity == rarity && c.Role == CardRole.Support), rarity.ToString());
            }
        }

        [Test]
        public void 特殊カードのIDは重複せず効果文がある()
        {
            Assert.That(database.SpecialCards.Select(c => c.Id), Is.Unique);
            Assert.That(database.SpecialCards.Select(c => c.Id), Has.None.Empty);
            Assert.That(database.SpecialCards.Select(c => c.Description), Has.None.Empty);
        }

        [Test]
        public void アイテムは4種で手札を選ぶ効果を持たない()
        {
            Assert.That(database.Items, Has.None.Null);
            Assert.That(database.Items.Select(i => i.DisplayName), Is.Unique);
            Assert.That(database.Items.Count, Is.EqualTo(4));
            Assert.That(database.Items.SelectMany(i => i.Effects).Select(e => e.kind), Has.None.Matches<EffectKind>(
                k => k is EffectKind.ShiftRank or EffectKind.CopyCard or EffectKind.UnifySuit or EffectKind.FreeEdit));
        }

        [Test]
        public void 小ループの敵とカードの見た目が設定されている()
        {
            Assert.That(database.LoopEnemy, Is.Not.Null);
            Assert.That(database.CardSkin, Is.Not.Null);
        }
    }
}
