using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Club
{
    public sealed class ClubView
    {
        readonly VisualElement hud, menu;
        readonly Label cash, occupancy, objective, prompt, key, note;
        static readonly Color Mint = new Color32(142,223,196,255);
        static readonly Color Secondary = new Color32(201,216,230,255);
        readonly PanelSettings settings;
        readonly VisualElement root;
        static readonly Color Ink = new Color32(19,26,34,248);
        static readonly Color Panel = new Color32(19,26,34,255);
        static readonly Color Hot = new Color32(255,103,59,255);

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
            var ledger=Overlay(22);
            ledger.style.borderTopWidth=3;
            ledger.style.borderTopColor=Hot;
            ledger.style.paddingLeft=ledger.style.paddingRight=14;
            ledger.style.paddingTop=9;
            ledger.style.paddingBottom=12;
            var header=new VisualElement();
            header.style.flexDirection=FlexDirection.Row;
            header.style.alignItems=Align.Center;
            header.style.justifyContent=Justify.SpaceBetween;
            ledger.Add(header);
            cash=Text("",22);
            cash.name="balance";
            cash.style.unityFontStyleAndWeight=FontStyle.Bold;
            cash.style.color=Mint;
            header.Add(cash);
            occupancy=Text("",15);
            occupancy.name="occupancy";
            occupancy.style.color=Secondary;
            occupancy.style.marginLeft=25;
            header.Add(occupancy);
            objective=Text("",16);
            objective.style.marginBottom=0;
            ledger.Add(objective);

            var help=Overlay(null);
            help.style.bottom=22;
            help.style.flexDirection=FlexDirection.Row;
            help.style.alignItems=Align.Center;
            help.style.paddingTop=help.style.paddingBottom=7;
            help.style.paddingLeft=7;
            help.style.paddingRight=13;
            key=Text("",16);
            key.style.marginBottom=0;
            key.style.unityFontStyleAndWeight=FontStyle.Bold;
            key.style.unityTextAlign=TextAnchor.MiddleCenter;
            key.style.backgroundColor=Hot;
            key.style.color=Panel;
            key.style.minWidth=28;
            key.style.paddingLeft=key.style.paddingRight=5;
            key.style.height=27;
            help.Add(key);
            prompt=Text("",16);
            prompt.style.marginLeft=9;
            prompt.style.marginBottom=0;
            help.Add(prompt);
            var dot = new VisualElement();
            dot.style.width = dot.style.height = 6;
            dot.style.backgroundColor = Color.white;
            dot.style.position = Position.Absolute;
            dot.style.left = dot.style.top = Length.Percent(50);
            dot.style.marginTop = dot.style.marginLeft = -3;
            dot.style.borderTopLeftRadius = dot.style.borderTopRightRadius = 3;
            dot.style.borderBottomLeftRadius = dot.style.borderBottomRightRadius = 3;
            hud.Add(dot);
            menu = new VisualElement();
            menu.style.backgroundColor = Panel;
            menu.style.width = 424;
            menu.style.borderBottomRightRadius = menu.style.borderBottomLeftRadius = 12;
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

        VisualElement Overlay(int? top)
        {
            var box=new VisualElement {pickingMode=PickingMode.Ignore};
            box.style.position=Position.Absolute;
            box.style.left=22;
            if (top.HasValue) box.style.top=top.Value;
            box.style.backgroundColor=Ink;
            box.style.borderBottomLeftRadius=box.style.borderBottomRightRadius=7;
            hud.Add(box);
            return box;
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
            menu.style.width=424;
            menu.style.backgroundColor=Panel;
            if (play) return;
            bool cover=title=="Sim Racing Club Simulator";
            menu.style.alignSelf=cover ? Align.FlexStart : Align.Center;
            menu.style.marginLeft=cover ? Length.Percent(5) : 0;
            var badge=Text(cover ? "///     CLUB SERIES      •      0.2" : "///     SIM CLUB",14);
            badge.style.color=Hot;
            badge.style.unityFontStyleAndWeight=FontStyle.Bold;
            badge.style.letterSpacing=2;
            menu.Add(badge);
            var heading=Text(cover ? "SIM RACING\nCLUB SIMULATOR" : title,cover ? 35 : 31);
            heading.style.unityFontStyleAndWeight=cover ? FontStyle.BoldAndItalic : FontStyle.Bold;
            heading.style.letterSpacing=-1;
            menu.Add(heading);
            var description=Text(detail,17);
            description.style.color=(Color)new Color32(200,205,215,255);
            description.style.marginBottom=18;
            menu.Add(description);
        }

        public VisualElement Catalogue(string title,string funds,string summary)
        {
            Screen(title,summary);
            menu.style.width=774;
            var money=Text(funds,30);
            money.style.unityFontStyleAndWeight=FontStyle.Bold;
            money.style.position=Position.Absolute;
            money.style.color=Mint;
            money.style.top=60;
            money.style.right=32;
            menu.Add(money);
            var options=new VisualElement();
            options.style.flexDirection=FlexDirection.Row;
            options.style.justifyContent=Justify.SpaceBetween;
            options.style.marginBottom=12;
            menu.Add(options);
            return options;
        }

        public void Offer(VisualElement row,string model,string title,string detail,string rate,
            string balance,string id,string caption,Action callback,bool available)
        {
            var option=new VisualElement();
            option.style.width=348;
            option.style.paddingLeft=option.style.paddingRight=18;
            option.style.paddingTop=option.style.paddingBottom=15;
            option.style.backgroundColor=(Color)new Color32(33,44,56,255);
            row.Add(option);
            var label=Text(model+"   "+title,23);
            label.style.unityFontStyleAndWeight=FontStyle.Bold;
            option.Add(label);
            var spec=Text(detail,16);
            spec.style.minHeight=68;
            spec.style.color=Secondary;
            option.Add(spec);
            var income=Text(rate,20);
            income.style.color=Mint;
            option.Add(income);
            var remaining=Text(balance,16);
            remaining.style.marginBottom=12;
            option.Add(remaining);
            AddButton(option,id,caption,callback,available);
        }

        public void LedgerRow(string id,string title,string detail,string amount,bool highlight=false)
        {
            var row=new VisualElement();
            row.style.flexDirection=FlexDirection.Row;
            row.style.alignItems=Align.Center;
            row.style.paddingLeft=row.style.paddingRight=16;
            row.style.height=51;
            row.style.marginBottom=3;
            row.style.backgroundColor=(Color)new Color32(33,44,56,255);
            menu.Add(row);
            var name=Text(title,18);
            name.style.width=263;
            var info=Text(detail,16);
            info.style.flexGrow=1;
            info.style.color=Secondary;
            var value=Text(amount,19);
            value.name=id;
            value.style.unityFontStyleAndWeight=FontStyle.Bold;
            if (highlight) value.style.color=Mint;
            name.style.marginBottom=info.style.marginBottom=value.style.marginBottom=0;
            row.Add(name);
            row.Add(info);
            row.Add(value);
        }

        public void ShopFooter(string report,string close,Action show,Action back)
        {
            var row=new VisualElement();
            row.style.flexDirection=FlexDirection.Row;
            row.style.justifyContent=Justify.SpaceBetween;
            menu.Add(row);
            AddButton(row,"report",report,show,true);
            AddButton(row,"back",close,back,true);
            row[0].style.width=row[1].style.width=348;
        }

        public void Action(string id, string text, Action callback, bool available = true) =>
            AddButton(menu,id,text,callback,available);

        static void AddButton(VisualElement parent,string id,string text,Action callback,bool available)
        {
            var b = new Button(callback) { text = text, name = id };
            b.style.height = 48;
            b.style.marginTop = 7;
            b.style.fontSize = 19;
            b.style.color = Color.white;
            bool primary=id=="basic" || id=="pro" || id=="new" || id=="order" || id=="upgrade" || id=="resume" || id=="confirm";
            Color normal=primary && available ? Hot : (Color)new Color32(42,46,56,255);
            if (primary && available)
            {
                b.style.unityFontStyleAndWeight=FontStyle.Bold;
                b.style.color=(Color)new Color32(21,22,26,255);
            }
            b.style.borderLeftWidth=b.style.borderRightWidth=b.style.borderTopWidth=b.style.borderBottomWidth=0;
            b.style.unityTextAlign=TextAnchor.MiddleLeft;
            b.style.paddingLeft=18;
            b.style.backgroundColor = normal;
            b.RegisterCallback<PointerEnterEvent>(_ => b.style.backgroundColor = primary ? (Color)new Color32(255,148,98,255) : (Color)new Color32(68,75,92,255));
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.backgroundColor = normal);
            b.SetEnabled(available);
            if (!available)
            {
                b.style.color=(Color)new Color32(185,195,208,255);
                b.style.backgroundColor=(Color)new Color32(42,51,61,255);
                b.style.opacity=1;
            }
            parent.Add(b);
        }

        string lastHint;
        public void Status(string balance,string capacity,string task,string hint)
        {
            cash.text = balance;
            occupancy.text=capacity;
            objective.text = task;
            if (lastHint==hint) return;
            lastHint=hint;
            int split=hint.IndexOf("    ",StringComparison.Ordinal);
            bool binding=split>0 && split<=4;
            key.style.display=binding ? DisplayStyle.Flex : DisplayStyle.None;
            if(binding) key.text=hint.Substring(0,split);
            prompt.text=binding ? hint.Substring(split+4) : hint;
        }

        public void Dispose() => UnityEngine.Object.Destroy(settings);
    }
}
