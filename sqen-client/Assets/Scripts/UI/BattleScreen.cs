using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static Sqen.UiParts;

namespace Sqen
{
    /// <summary>バトル画面。ルールは GameRun と Battle が持ち、ここは表示と入力だけを扱う。</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BattleScreen : MonoBehaviour
    {
        [SerializeField] GameDatabase database;

        readonly SortedSet<int> selected = new();
        GameRun run;
        VisualElement root;
        ResultView resultView;

        // 特殊カードの対象を選んでいる間だけ入る
        Action<int> onHandClicked;
        bool isChoosing;

        Battle Battle => run.Battle;
        PlayerState Player => run.Player;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;

            root.Q<Button>("attack").clicked += () => Act(Battle.Attack);
            root.Q<Button>("generate").clicked += () => Act(Battle.Generate);
            root.Q<Button>("defend").clicked += () => Act(Battle.Defend);
            root.Q<Button>("exchange").clicked += () => Act(() => Battle.Exchange(selected));

            root.Q<Button>("restart").clicked += StartRun;
            resultView = new ResultView(root.Q("result"), database, () => Act(run.StartNextBattle));

            StartRun();
        }

        void StartRun()
        {
            run = new GameRun(database, new SystemRandomSource());
            EndChoice();
        }

        void Act(Action action)
        {
            action();
            if (Battle.Phase == BattlePhase.Won && !run.InResult)
            {
                run.EnterResult();
                resultView.Show(run);
            }
            EndChoice();
        }

        void EndChoice()
        {
            isChoosing = false;
            onHandClicked = null;
            selected.Clear();
            Refresh();
        }

        // ---- 表示 ----

        void Refresh()
        {
            RefreshEnemy();
            RefreshPlayer();
            RefreshForecast();
            RefreshSpecialCards();
            RefreshHand();
            RefreshItems();
            RefreshButtons();
            if (!isChoosing) ShowPhasePrompt();
            root.SetVisible("result", run.InResult);
            root.SetVisible("game-over", Battle.Phase == BattlePhase.Lost);
            root.SetText("game-over-wins", $"{run.Wins} 勝");
        }

        void RefreshEnemy()
        {
            EnemyState enemy = Battle.Enemy;
            root.SetText("enemy-name", enemy.Data.DisplayName);
            root.SetText("enemy-hp", $"HP {enemy.Hp} / {enemy.Data.MaxHp}");
            root.SetText("enemy-attack", $"攻撃力 {enemy.Data.Attack}");
            root.SetText("enemy-action", $"敵の行動まで {enemy.TurnsUntilAction}");
            root.SetText("enemy-charge", $"強化中：次は {enemy.ChargedDamage} ダメージ");
            root.SetVisible("enemy-charge", enemy.ChargedDamage != null);
            root.SetBar("enemy-hp-fill", enemy.Hp, enemy.Data.MaxHp);
        }

        void RefreshPlayer()
        {
            root.SetText("player-hp", $"HP {Player.Hp} / {Player.MaxHp}");
            root.SetBar("player-hp-fill", Player.Hp, Player.MaxHp);

            var guard = new List<string>();
            if (Battle.Guard.Multiplier != 1m) guard.Add($"被ダメ ×{Battle.Guard.Multiplier:0.##}");
            if (Battle.Guard.NullifyCount > 0) guard.Add($"無効 {Battle.Guard.NullifyCount} 回");
            root.SetText("guard", string.Join(" / ", guard));

            var log = root.Q<ScrollView>("log");
            log.Clear();
            // 新しいものを上に出す
            foreach (string line in Battle.Log.Reverse()) log.Add(new Label(line));
        }

        void RefreshForecast()
        {
            root.SetText("rank", Battle.CurrentRank.displayName);
            root.SetText("damage", Battle.ExpectedDamage.ToString());

            AttackBuff buff = Battle.Buff;
            var parts = new List<string> { $"基礎 {Battle.CurrentRank.baseDamage}" };
            if (buff.Addition != 0) parts.Add($"+{buff.Addition}");
            if (buff.Multiplier != 1m) parts.Add($"×{buff.Multiplier:0.##}");
            if (buff.HasRepeat) parts.Add($"{buff.RepeatCount} 回発動");
            root.SetText("buff", string.Join(" / ", parts));
        }

        void RefreshSpecialCards()
        {
            root.SetText("special-title", $"特殊カード {Player.SpecialCards.Count} / {Player.SpecialCardLimit}");
            var list = root.Q<ScrollView>("special-list");
            list.Clear();
            for (int i = 0; i < Player.SpecialCards.Count; i++) list.Add(CreateSpecialCard(i));
        }

        VisualElement CreateSpecialCard(int index)
        {
            SpecialCardData card = Player.SpecialCards[index];
            var item = new VisualElement { name = $"special-{index}" };
            CardView.AddSpecialCard(item, card, database.CardSkin);

            bool canUse = Battle.CanUse(card, out string reason);
            if (!canUse && Battle.Phase == BattlePhase.PlayerTurn) item.Add(CreateLabel(reason, "reason"));

            var buttons = new VisualElement();
            buttons.AddToClassList("special-buttons");
            bool canDiscard = Battle.Phase is BattlePhase.PlayerTurn or BattlePhase.Discarding;
            buttons.Add(CreateButton("捨てる", () => Act(() => Battle.DiscardSpecialCard(index)), canDiscard && !isChoosing, "small", "discard"));
            buttons.Add(CreateButton("使う", () => BeginUse(index), canUse && !isChoosing, "small"));
            item.Add(buttons);
            return item;
        }

        void RefreshHand()
        {
            VisualElement hand = root.Q("hand");
            hand.Clear();
            for (int i = 0; i < Battle.Hand.Count; i++)
            {
                int index = i;
                Card card = Battle.Hand[i];
                Button button = CreateButton(
                    "", () => ClickHand(index), Battle.Phase == BattlePhase.PlayerTurn);
                CardView.AddPlayingCard(button, card, database.CardSkin);
                button.EnableInClassList("selected", selected.Contains(i));
                hand.Add(button);
            }
        }

        void RefreshItems()
        {
            VisualElement list = root.Q("items");
            list.Clear();
            if (Player.Items.Count == 0) list.Add(CreateLabel("なし", "item-empty"));
            foreach (IGrouping<ItemData, ItemData> group in Player.Items.GroupBy(i => i))
            {
                ItemData item = group.Key;
                VisualElement row = CreateBox("item");
                VisualElement text = CreateBox("grow");
                text.Add(CreateLabel($"{item.DisplayName} ×{group.Count()}", "item-name"));
                text.Add(CreateLabel(item.Description, "note"));
                row.Add(text);
                bool canUse = Battle.Phase == BattlePhase.PlayerTurn && !isChoosing;
                row.Add(CreateButton("使う", () => Act(() => Battle.UseItem(item)), canUse, "small"));
                list.Add(row);
            }
        }

        void RefreshButtons()
        {
            bool canAct = Battle.Phase == BattlePhase.PlayerTurn && !isChoosing;
            root.Q("attack").SetEnabled(canAct);
            root.Q("generate").SetEnabled(canAct && Battle.CanGenerate);
            root.Q("defend").SetEnabled(canAct);

            var exchange = root.Q<Button>("exchange");
            int max = database.BattleConfig.MaxExchangeCards;
            exchange.text = Battle.ExchangesLeft > 0
                ? $"選んだ {selected.Count} 枚を交換（残り {Battle.ExchangesLeft} 回）"
                : "このターンはもう交換できません";
            exchange.SetEnabled(canAct && Battle.ExchangesLeft > 0 && selected.Count > 0 && selected.Count <= max);
        }

        void ShowPhasePrompt()
        {
            if (Battle.Phase == BattlePhase.Discarding)
                ShowPrompt("特殊カードが上限を超えました、捨てる 1 枚を選んでください");
            else
                root.SetVisible("prompt", false);
        }

        // ---- 入力 ----

        void ClickHand(int index)
        {
            if (isChoosing)
            {
                onHandClicked?.Invoke(index);
                return;
            }
            if (!selected.Remove(index)) selected.Add(index);
            Refresh();
        }

        void BeginUse(int index)
        {
            selected.Clear();
            foreach (CardEffect effect in Player.SpecialCards[index].Effects)
            {
                switch (effect.kind)
                {
                    case EffectKind.ShiftRank:
                        ChooseShift(index);
                        return;
                    case EffectKind.CopyCard:
                        ChooseCopy(index);
                        return;
                    case EffectKind.UnifySuit:
                        ChooseSuit(index);
                        return;
                    case EffectKind.FreeEdit:
                        ChooseEdits(index, (int)effect.value, new Dictionary<int, Card>());
                        return;
                }
            }
            Use(index, null);
        }

        void Use(int index, CardTarget target) => Act(() => Battle.UseSpecialCard(index, target));

        void ChooseShift(int index)
        {
            ShowChoice("数字を変える手札を選んでください", handIndex =>
            {
                Select(handIndex);
                Card card = Battle.Hand[handIndex];
                ShowChoice($"{card} をどちらに変えますか", null,
                    CreateButton($"+1（{card.Shifted(1)}）", () => Use(index, new CardTarget { HandIndex = handIndex, Direction = 1 })),
                    CreateButton($"−1（{card.Shifted(-1)}）", () => Use(index, new CardTarget { HandIndex = handIndex, Direction = -1 })));
            });
        }

        void ChooseCopy(int index)
        {
            ShowChoice("書き換える手札を選んでください", handIndex =>
            {
                Select(handIndex);
                ShowChoice($"{Battle.Hand[handIndex]} を、どの手札と同じにしますか", sourceIndex =>
                {
                    if (sourceIndex == handIndex) return;
                    Use(index, new CardTarget { HandIndex = handIndex, SourceIndex = sourceIndex });
                });
            });
        }

        void ChooseSuit(int index)
        {
            ShowChoice("そろえるスートを選んでください", null,
                CreateSuitButtons(suit => Use(index, new CardTarget { Suit = suit })));
        }

        void ChooseEdits(int index, int max, Dictionary<int, Card> edits)
        {
            string done = string.Join("、", edits.Select(e => $"{Battle.Hand[e.Key]}→{e.Value}"));
            Button confirm = CreateButton("決定", () => Use(index, new CardTarget { Edits = edits }), edits.Count > 0);
            ShowChoice($"変える手札を選んでください（{max} 枚まで）　{done}", handIndex =>
            {
                if (!edits.ContainsKey(handIndex) && edits.Count >= max) return;
                Select(handIndex);
                ShowChoice($"{Battle.Hand[handIndex]} のスートを選んでください", null, CreateSuitButtons(suit =>
                {
                    Button[] ranks = Enumerable.Range(Card.MinRank, Card.MaxRank).Select(rank =>
                        CreateButton(CardText.OfRank(rank), () =>
                        {
                            edits[handIndex] = new Card(suit, rank);
                            ChooseEdits(index, max, edits);
                        })).ToArray();
                    ShowChoice($"{CardText.Of(suit)} の数字を選んでください", null, ranks);
                }));
            }, confirm);
        }

        void ShowChoice(string text, Action<int> onHand, params Button[] buttons)
        {
            isChoosing = true;
            onHandClicked = onHand;
            ShowPrompt(text, buttons.Append(CreateButton("やめる", EndChoice)).ToArray());
            Refresh();
        }

        void ShowPrompt(string text, params Button[] buttons)
        {
            root.SetVisible("prompt", true);
            root.SetText("prompt-text", text);
            VisualElement area = root.Q("prompt-buttons");
            area.Clear();
            foreach (Button button in buttons) area.Add(button);
        }

        void Select(int handIndex)
        {
            selected.Clear();
            selected.Add(handIndex);
        }

        // ---- 部品 ----

        static Button[] CreateSuitButtons(Action<Suit> onClick) =>
            ((Suit[])Enum.GetValues(typeof(Suit)))
                .Select(suit => CreateButton(CardText.Of(suit), () => onClick(suit))).ToArray();
    }
}
