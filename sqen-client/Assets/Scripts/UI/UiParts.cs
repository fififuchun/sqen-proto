using System;
using UnityEngine.UIElements;

namespace Sqen
{
    /// <summary>画面どうしで使い回す部品。</summary>
    static class UiParts
    {
        public static Button CreateButton(string text, Action onClick, bool enabled = true, params string[] classNames)
        {
            var button = new Button(onClick) { text = text };
            foreach (string className in classNames) button.AddToClassList(className);
            button.SetEnabled(enabled);
            return button;
        }

        public static Label CreateLabel(string text, params string[] classNames)
        {
            // ボタンの中に置いてもクリックを邪魔しないようにする
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (string className in classNames) label.AddToClassList(className);
            return label;
        }

        public static VisualElement CreateBox(params string[] classNames)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (string className in classNames) box.AddToClassList(className);
            return box;
        }

        public static void SetVisible(this VisualElement root, string elementName, bool visible) =>
            root.Q(elementName).style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        public static void SetText(this VisualElement root, string elementName, string text) =>
            root.Q<Label>(elementName).text = text;

        public static void SetBar(this VisualElement root, string elementName, int value, int max) =>
            root.Q(elementName).style.width = Length.Percent(100f * value / max);
    }
}
