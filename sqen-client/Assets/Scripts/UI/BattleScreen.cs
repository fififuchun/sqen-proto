using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sqen
{
    /// <summary>バトル画面。ルールは Battle が持ち、ここは表示と入力だけを扱う。</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BattleScreen : MonoBehaviour
    {
        // 素材のフォントが決まるまでは OS の日本語フォントを使う
        static readonly string[] FontNames = { "Yu Gothic UI", "Meiryo", "Hiragino Sans", "Hiragino Kaku Gothic ProN" };

        [SerializeField] GameDatabase database;

        readonly SortedSet<int> selected = new();
        IRandomSource random;
        PlayerState player;
        Battle battle;
        VisualElement root;
        // スタイルからの参照だけだと、シーンの読み込み後に未使用として破棄されて文字が消える
        Font font;

        // 特殊カードの対象を選んでいる間だけ入る
        Action<int> onHandClicked;
        bool isChoosing;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            font = Font.CreateDynamicFontFromOSFont(FontNames, 32);
            root.style.unityFontDefinition = FontDefinition.FromFont(font);

            root.Q<Button>("attack").clicked += () => Act(battle.Attack);
            root.Q<Button>("generate").clicked += () => Act(battle.Generate);
            root.Q<Button>("defend").clicked += () => Act(battle.Defend);
            root.Q<Button>("exchange").clicked += () => Act(() => battle.Exchange(selected));

            random = new SystemRandomSource();
            StartRun();
        }

        void OnDisable() => Destroy(font);

        void StartRun()
        {
            player = new PlayerState(database.BattleConfig);
            StartBattle();
        }

        void StartBattle()
        {
            EnemyData enemy = database.Enemies[random.NextIndex(database.Enemies.Count)];
            battle = new Battle(database, player, enemy, random);
            EndChoice();
        }

        void Act(Action action)
        {
            action();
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
            RefreshButtons();
            if (!isChoosing) ShowPhasePrompt();
        }

        void RefreshEnemy()
        {
            EnemyState enemy = battle.Enemy;
            SetText("enemy-name", enemy.Data.DisplayName);
            SetText("enemy-hp", $"HP {enemy.Hp} / {enemy.Data.MaxHp}　攻撃力 {enemy.Data.Attack}");
            string charge = enemy.ChargedDamage is int damage ? $"　強化中：次は {damage} ダメージ" : "";
            SetText("enemy-action", $"敵の行動まで {enemy.TurnsUntilAction}{charge}");
            SetBar("enemy-hp-fill", enemy.Hp, enemy.Data.MaxHp);
        }

        void RefreshPlayer()
        {
            SetText("player-hp", $"主人公 HP {player.Hp} / {player.MaxHp}");
            SetBar("player-hp-fill", player.Hp, player.MaxHp);

            var guard = new List<string>();
            if (battle.Guard.Multiplier != 1m) guard.Add($"被ダメ ×{battle.Guard.Multiplier:0.##}");
            if (battle.Guard.NullifyCount > 0) guard.Add($"無効 {battle.Guard.NullifyCount} 回");
            SetText("guard", string.Join("　", guard));

            var log = root.Q<ScrollView>("log");
            log.Clear();
            // 新しいものを上に出す
            foreach (string line in battle.Log.Reverse()) log.Add(new Label(line));
        }

        void RefreshForecast()
        {
            SetText("rank", battle.CurrentRank.displayName);
            SetText("damage", $"予想ダメージ {battle.ExpectedDamage}");

            AttackBuff buff = battle.Buff;
            var parts = new List<string> { $"基礎 {battle.CurrentRank.baseDamage}" };
            if (buff.Addition != 0) parts.Add($"+{buff.Addition}");
            if (buff.Multiplier != 1m) parts.Add($"×{buff.Multiplier:0.##}");
            if (buff.HasRepeat) parts.Add($"{buff.RepeatCount} 回発動");
            SetText("buff", string.Join(" / ", parts));
        }

        void RefreshSpecialCards()
        {
            SetText("special-title", $"特殊カード {player.SpecialCards.Count} / {player.SpecialCardLimit}");
            var list = root.Q<ScrollView>("special-list");
            list.Clear();
            for (int i = 0; i < player.SpecialCards.Count; i++) list.Add(CreateSpecialCard(i));
        }

        VisualElement CreateSpecialCard(int index)
        {
            SpecialCardData card = player.SpecialCards[index];
            var item = new VisualElement { name = $"special-{index}" };
            item.AddToClassList("special");
            item.AddToClassList($"rarity-{card.Rarity}");

            var title = new Label($"[{card.Rarity}] {card.DisplayName}");
            title.AddToClassList("special-name");
            item.Add(title);

            bool canUse = battle.CanUse(card, out string reason);
            bool showReason = !canUse && battle.Phase == BattlePhase.PlayerTurn;
            var note = new Label(showReason ? $"{card.Description}\n{reason}" : card.Description);
            note.AddToClassList("note");
            item.Add(note);

            var buttons = new VisualElement();
            buttons.AddToClassList("special-buttons");
            bool canDiscard = battle.Phase is BattlePhase.PlayerTurn or BattlePhase.Discarding;
            buttons.Add(CreateButton("捨てる", () => Act(() => battle.DiscardSpecialCard(index)), canDiscard && !isChoosing, "small"));
            buttons.Add(CreateButton("使う", () => BeginUse(index), canUse && !isChoosing, "small"));
            item.Add(buttons);
            return item;
        }

        void RefreshHand()
        {
            VisualElement hand = root.Q("hand");
            hand.Clear();
            for (int i = 0; i < battle.Hand.Count; i++)
            {
                int index = i;
                Card card = battle.Hand[i];
                Button button = CreateButton(
                    card.ToString(), () => ClickHand(index), battle.Phase == BattlePhase.PlayerTurn, "card");
                button.EnableInClassList("red", card.Suit is Suit.Heart or Suit.Diamond);
                button.EnableInClassList("selected", selected.Contains(i));
                hand.Add(button);
            }
        }

        void RefreshButtons()
        {
            bool canAct = battle.Phase == BattlePhase.PlayerTurn && !isChoosing;
            root.Q("attack").SetEnabled(canAct);
            root.Q("generate").SetEnabled(canAct && battle.CanGenerate);
            root.Q("defend").SetEnabled(canAct);

            var exchange = root.Q<Button>("exchange");
            int max = database.BattleConfig.MaxExchangeCards;
            exchange.text = battle.ExchangesLeft > 0
                ? $"選んだ {selected.Count} 枚を交換（残り {battle.ExchangesLeft} 回）"
                : "このターンはもう交換できません";
            exchange.SetEnabled(canAct && battle.ExchangesLeft > 0 && selected.Count > 0 && selected.Count <= max);
        }

        void ShowPhasePrompt()
        {
            switch (battle.Phase)
            {
                case BattlePhase.Discarding:
                    ShowPrompt("特殊カードが上限を超えました、捨てる 1 枚を選んでください");
                    break;
                case BattlePhase.Won:
                    ShowPrompt("勝利！", CreateButton("次の敵へ", StartBattle));
                    break;
                case BattlePhase.Lost:
                    ShowPrompt("ゲームオーバー", CreateButton("最初から", StartRun));
                    break;
                default:
                    root.Q("prompt").style.display = DisplayStyle.None;
                    break;
            }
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
            foreach (CardEffect effect in player.SpecialCards[index].Effects)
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

        void Use(int index, CardTarget target) => Act(() => battle.UseSpecialCard(index, target));

        void ChooseShift(int index)
        {
            ShowChoice("数字を変える手札を選んでください", handIndex =>
            {
                Select(handIndex);
                Card card = battle.Hand[handIndex];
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
                ShowChoice($"{battle.Hand[handIndex]} を、どの手札と同じにしますか", sourceIndex =>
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
            string done = string.Join("、", edits.Select(e => $"{battle.Hand[e.Key]}→{e.Value}"));
            Button confirm = CreateButton("決定", () => Use(index, new CardTarget { Edits = edits }), edits.Count > 0);
            ShowChoice($"変える手札を選んでください（{max} 枚まで）　{done}", handIndex =>
            {
                if (!edits.ContainsKey(handIndex) && edits.Count >= max) return;
                Select(handIndex);
                ShowChoice($"{battle.Hand[handIndex]} のスートを選んでください", null, CreateSuitButtons(suit =>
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
            root.Q("prompt").style.display = DisplayStyle.Flex;
            SetText("prompt-text", text);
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

        static Button CreateButton(string text, Action onClick, bool enabled = true, string className = null)
        {
            var button = new Button(onClick) { text = text };
            if (className != null) button.AddToClassList(className);
            button.SetEnabled(enabled);
            return button;
        }

        void SetText(string elementName, string text) => root.Q<Label>(elementName).text = text;

        void SetBar(string elementName, int value, int max) =>
            root.Q(elementName).style.width = Length.Percent(100f * value / max);
    }
}
