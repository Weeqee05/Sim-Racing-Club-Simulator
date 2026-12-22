using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Club
{
    public sealed class ClubView
    {
        readonly VisualElement hud, menu;
        readonly Label cash, objective, prompt, note;
        readonly PanelSettings settings;
        readonly VisualElement root;
        static readonly Color Ink = new Color32(14,27,38,240);
        static readonly Color Hot = new Color32(255,117,66,255);

        public ClubView(GameObject host)
        {
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("ClubTheme");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1280,720);
            settings.match = .5f;
            var doc = host.AddComponent<UIDocument>();
            doc.panelSettings = settings;
            root = doc.rootVisualElement;
            root.style.flexGrow = 1;
            root.style.alignItems = Align.Center;
            root.style.justifyContent = Justify.Center;
            hud = new VisualElement();
            hud.style.position = Position.Absolute;
            hud.style.width = hud.style.height = Length.Percent(100);
            root.Add(hud);
            cash = Tag(22, 24, 22);
            objective = Tag(17, 24, 79);
            prompt = Tag(18, 24, null);
            prompt.style.bottom = 26;
            var dot = new VisualElement();
            dot.style.width = dot.style.height = 6;
            dot.style.backgroundColor = Color.white;
            dot.style.position = Position.Absolute;
            dot.style.left = dot.style.top = Length.Percent(50);
            dot.style.marginTop = dot.style.marginLeft = -3;
            hud.Add(dot);
            menu = new VisualElement();
            menu.style.backgroundColor = Ink;
            menu.style.width = 480;
            menu.style.paddingTop = menu.style.paddingBottom = 24;
            menu.style.paddingLeft = menu.style.paddingRight = 30;
            menu.style.borderTopWidth = 4;
            menu.style.borderTopColor = Hot;
            root.Add(menu);
            note = Text("",16);
            note.style.position = Position.Absolute;
            note.style.bottom = 16;
            note.style.backgroundColor = Ink;
            root.Add(note);
        }

        Label Tag(int size, int x, int? y)
        {
            var t = Text("",size);
            t.style.position = Position.Absolute;
            t.style.left = x;
            if (y.HasValue) t.style.top = y.Value;
            t.style.backgroundColor = Ink;
            t.style.paddingLeft = t.style.paddingRight = 15;
            t.style.paddingTop = t.style.paddingBottom = 9;
            hud.Add(t);
            return t;
        }

        static Label Text(string value, int size)
        {
            var t = new Label(value);
            t.style.fontSize = size;
            t.style.color = Color.white;
            t.style.whiteSpace = WhiteSpace.Normal;
            t.style.marginBottom = 8;
            return t;
        }

        public void Message(string value)
        {
            note.text = value;
            note.style.display = value.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        public void Screen(string title, string detail)
        {
            Message("");
            bool play = title == null;
            hud.style.display = play ? DisplayStyle.Flex : DisplayStyle.None;
            menu.style.display = play ? DisplayStyle.None : DisplayStyle.Flex;
            menu.Clear();
            if (play) return;
            var badge = Text("PIT  /  01      +      SIM RACING CLUB     ·     0.1",15);
            badge.style.color = Hot;
            menu.Add(badge);
            menu.Add(Text(title,32));
            menu.Add(Text(detail,18));
        }

        public void Action(string id, string text, Action callback, bool available = true)
        {
            var b = new Button(callback) { text = text, name = id };
            b.style.height = 48;
            b.style.marginTop = 7;
            b.style.fontSize = 19;
            b.style.color = Color.white;
            Color normal = new Color32(43,69,85,255);
            b.style.backgroundColor = normal;
            b.RegisterCallback<PointerEnterEvent>(_ => b.style.backgroundColor = (Color)new Color32(170,67,29,255));
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.backgroundColor = normal);
            b.SetEnabled(available);
            menu.Add(b);
        }

        public void Status(string balance, string task, string hint)
        {
            cash.text = balance;
            objective.text = task;
            prompt.text = hint;
        }

        public void Dispose() => UnityEngine.Object.Destroy(settings);
    }
}
