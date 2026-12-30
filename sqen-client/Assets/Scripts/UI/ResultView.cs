using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Sqen
{
    /// <summary>戦闘に勝ったあとの画面。2枚合成、アイテム報酬、次の戦闘への入口。</summary>
    sealed class ResultView
    {
        const int MaterialCount = 2;

        readonly VisualElement root;
        readonly GameDatabase database;
        readonly List<int> selected = new();
        GameRun run;
        string message;

        public ResultView(VisualElement root, GameDatabase database, Action onNext)
        {
            this.root = root;
            this.database = database;
            root.Q<Button>("synthesize").clicked += Synthesize;
            root.Q<Button>("next-battle").clicked += onNext;
        }

        public void Show(GameRun run)
        {
            this.run = run;
            selected.Clear();
            message = "";
            Refresh();
        }

        void Refresh()
        {
            PlayerState player = run.Player;
            root.SetText("result-title", $"{run.Battle.Enemy.Data.DisplayName} を倒した！");
            root.SetText("result-wins", $"{run.Wins} 勝目");
            root.SetText("result-hp", $"HP {player.Hp} / {player.MaxHp}");
            root.SetText("result-cards-title", $"特殊カード {player.SpecialCards.Count} / {player.SpecialCardLimit}");
            RefreshCards();
            RefreshSynthesis();
            RefreshItems();
        }

        void RefreshCards()
        {
            VisualElement list = root.Q("result-cards");
            list.Clear();
            for (int i = 0; i < run.Player.SpecialCards.Count; i++)
            {
                int index = i;
                Button button = UiParts.CreateButton("", () => Toggle(index));
                CardView.AddSpecialCard(button, run.Player.SpecialCards[i], database.CardSkin);
                button.EnableInClassList("selected", selected.Contains(i));
                list.Add(button);
            }
        }

        void RefreshSynthesis()
        {
            bool canSynthesize = false;
            string materials = "左のカードから 2 枚選んでください";
            string odds = "";
            if (selected.Count == MaterialCount)
            {
                SpecialCardData a = run.Player.SpecialCards[selected[0]];
                SpecialCardData b = run.Player.SpecialCards[selected[1]];
                materials = $"[{a.Rarity}] {a.DisplayName} ＋ [{b.Rarity}] {b.DisplayName}";
                canSynthesize = Synthesis.CanCombine(a, b);
                odds = canSynthesize
                    ? Describe(Synthesis.GetOdds(a, b, database.BattleConfig))
                    : "レアが 2 段階以上離れているので合成できません";
            }
            root.SetText("synthesis-materials", materials);
            root.SetText("synthesis-odds", odds);
            root.SetText("synthesis-message", message);
            root.Q("synthesize").SetEnabled(canSynthesize);
        }

        void RefreshItems()
        {
            bool isChoosing = run.ItemOffers.Count > 0;
            root.SetVisible("item-reward", isChoosing);
            VisualElement list = root.Q("item-offers");
            list.Clear();
            for (int i = 0; i < run.ItemOffers.Count; i++)
            {
                int index = i;
                ItemData item = run.ItemOffers[i];
                Button button = UiParts.CreateButton("", () => TakeItem(index), true, "item-offer");
                button.Add(UiParts.CreateLabel(item.DisplayName, "special-name"));
                button.Add(UiParts.CreateLabel(item.Description, "note"));
                list.Add(button);
            }

            var next = root.Q<Button>("next-battle");
            next.text = isChoosing ? "アイテムを 1 つ選んでください" : "次の戦闘へ";
            next.SetEnabled(!isChoosing);
        }

        void Toggle(int index)
        {
            message = "";
            if (!selected.Remove(index))
            {
                // 3枚目を選んだら、先に選んだほうを外す
                if (selected.Count == MaterialCount) selected.RemoveAt(0);
                selected.Add(index);
            }
            Refresh();
        }

        void Synthesize()
        {
            SpecialCardData result = run.Synthesize(selected[0], selected[1]);
            selected.Clear();
            message = $"[{result.Rarity}]「{result.DisplayName}」ができた！";
            Refresh();
        }

        void TakeItem(int index)
        {
            run.TakeItem(index);
            Refresh();
        }

        static string Describe(SynthesisOdds odds)
        {
            string rarity = odds.IsRarityFixed
                ? $"{odds.Upgraded} 確定"
                : $"{odds.Kept} {Percent(1 - odds.UpgradeRate)}・{odds.Upgraded} {Percent(odds.UpgradeRate)}";
            return $"レア：{rarity}\n役割：主役 {Percent(odds.MainRate)}・補助 {Percent(1 - odds.MainRate)}";
        }

        static string Percent(float rate) => $"{rate * 100:0}%";
    }
}
