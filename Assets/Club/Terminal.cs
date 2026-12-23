using UnityEngine;
using UnityEngine.UIElements;

namespace Club
{
    public sealed partial class ClubRoom
    {
        UIDocument terminal, instruments;
        PanelSettings deskSettings, replaySettings;
        Label category, model, contents, cost, prompt;
        bool deskEnglish;

        UIDocument DisplayPanel(string name,int width,int height)
        {
            // Dedicated render targets never participate in HUD navigation.
            var screen=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32)
            {
                name=name, useMipMap=true, autoGenerateMips=true,
                filterMode=FilterMode.Trilinear, anisoLevel=4, mipMapBias=-.32f
            };
            screen.Create();
            var panel=ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet=Resources.Load<ThemeStyleSheet>("ClubTheme");
            panel.targetTexture=screen;
            panel.scaleMode=PanelScaleMode.ConstantPixelSize;
            panel.clearColor=true;
            var document=Group(root,name,Vector3.zero).gameObject.AddComponent<UIDocument>();
            document.panelSettings=panel;
            var view=document.rootVisualElement;
            view.pickingMode=PickingMode.Ignore;
            view.style.width=width;
            view.style.height=height;
            return document;
        }

        // One atlas for every playback instance. No per-driver label updates or texture uploads.
        RenderTexture InstrumentAtlas()
        {
            const int cell=96;
            instruments=DisplayPanel("Replay instruments",16*cell,144);
            replaySettings=instruments.panelSettings;
            var view=instruments.rootVisualElement;
            view.style.backgroundColor=Color.black;
            void Glyph(string value,int start,int width,int size)
            {
                var label=new Label(value) {pickingMode=PickingMode.Ignore};
                var style=label.style;
                style.position=Position.Absolute;
                style.left=cell*start;
                style.top=0;
                style.width=cell*width;
                style.height=144;
                style.marginLeft=style.marginRight=style.marginTop=style.marginBottom=0;
                style.fontSize=size;
                style.unityTextAlign=TextAnchor.MiddleCenter;
                style.unityFontStyleAndWeight=FontStyle.BoldAndItalic;
                style.whiteSpace=WhiteSpace.NoWrap;
                style.color=Color.white;
                view.Add(label);
            }
            for (int i=0;i<10;i++) Glyph(i.ToString(),i,1,113);
            Glyph("LAP",10,2,77);
            Glyph("/",12,1,89);
            Glyph("km/h",13,3,83);
            return instruments.panelSettings.targetTexture;
        }

        void BuildTerminal()
        {
            terminal=DisplayPanel("Reception screen",1280,720);
            deskSettings=terminal.panelSettings;
            var view=terminal.rootVisualElement;
            view.style.backgroundColor=Tint("131B23");

            void Place(VisualElement item,int x,int y,int w,int h)
            {
                item.pickingMode=PickingMode.Ignore;
                item.style.position=Position.Absolute;
                item.style.left=x;
                item.style.top=y;
                item.style.width=w;
                item.style.height=h;
                view.Add(item);
            }
            void Block(int x,int y,int w,int h,string color)
            {
                var item=new VisualElement();
                item.style.backgroundColor=Tint(color);
                Place(item,x,y,w,h);
            }
            Label Text(string value,int size,int x,int y,int w,string color,bool bold=false)
            {
                var item=new Label(value);
                item.style.fontSize=size;
                item.style.unityFontStyleAndWeight=bold ? FontStyle.Bold : FontStyle.Normal;
                item.style.color=Tint(color);
                item.style.unityTextAlign=TextAnchor.MiddleLeft;
                item.style.whiteSpace=WhiteSpace.NoWrap;
                Place(item,x,y,w,size+28);
                return item;
            }

            Block(0,0,1280,118,"222F3C");
            for (int i=0;i<3;i++) Block(55+21*i,38,14,42,i==2?"FF764A":"EFF4F8");
            Text("SIM CLUB",45,128,19,380,"F6FAFF",true);
            category=Text("",41,650,21,568,"CCD9E5");
            category.style.unityTextAlign=TextAnchor.MiddleRight;
            Block(58,192,88,9,"FF764A");
            model=Text("S1",113,50,201,502,"F6FAFF",true);
            contents=Text("",47,54,326,561,"C6D8E6");
            contents.name="desk-state";
            cost=Text("",66,52,413,515,"FFFFFF",true);
            cost.name="desk-price";
            Block(57,548,490,105,"FF794F");
            prompt=Text("",42,60,561,478,"10171F",true);
            prompt.name="desk-action";
            prompt.style.unityTextAlign=TextAnchor.MiddleCenter;
            Block(641,177,579,476,"202E3B");
            var drawing=new VisualElement();
            drawing.generateVisualContent+=OutlineRig;
            Place(drawing,625,198,600,420);

            var finish=new Material(shader) {name="Terminal",color=Color.black};
            finish.SetFloat("_Smoothness",.22f);
            finish.EnableKeyword("_EMISSION");
            finish.SetTexture("_EmissionMap",terminal.panelSettings.targetTexture);
            finish.SetColor("_EmissionColor",Color.white*1.12f);
            palette.Add(finish.name,finish);

            // A single plane facing the player. No texture wrapping across the bezel.
            const float x=.38f, y=x*9/16;
            var glass=new Mesh {name="Screen glass"};
            glass.vertices=new Vector3[]{new(-x,-y,0),new(-x,y,0),new(x,y,0),new(x,-y,0)};
            glass.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            glass.triangles=new[]{0,1,2,0,2,3};
            glass.RecalculateNormals();
            glass.RecalculateTangents();
            models.Add(glass.name,glass);
            var display=Part(root,"Display",glass,Dark);
            display.localPosition=new Vector3(-2.7f,1.29f,-.687f);
            display.GetComponent<Renderer>().sharedMaterial=finish;
        }

        static void OutlineRig(MeshGenerationContext context)
        {
            var pen=context.painter2D;
            pen.lineCap=LineCap.Round;
            pen.lineJoin=LineJoin.Round;
            void Line(string color,float width,params Vector2[] points)
            {
                pen.strokeColor=Tint(color);
                pen.lineWidth=width;
                pen.BeginPath();
                pen.MoveTo(points[0]);
                for(int i=1;i<points.Length;i++) pen.LineTo(points[i]);
                pen.Stroke();
            }
            const string silver="B5CDDE", hot="FF8456", white="F2FAFF";
            Line("101920",17,new Vector2(73,362),new Vector2(543,362));
            Line(silver,13,new Vector2(161,352),new Vector2(161,332));
            Line(silver,13,new Vector2(484,352),new Vector2(484,332));
            Line(silver,10,new Vector2(435,327),new Vector2(435,127),new Vector2(412,127));
            Line(white,16,new Vector2(407,61),new Vector2(407,173));
            Line(white,16,new Vector2(394,328),new Vector2(353,189),new Vector2(314,189));
            Line(hot,12,new Vector2(286,155),new Vector2(309,217));
            Line(silver,9,new Vector2(297,171),new Vector2(333,180));
            Line(silver,10,new Vector2(424,325),new Vector2(508,291),new Vector2(484,247));
            Line(hot,12,new Vector2(474,242),new Vector2(496,280));
            Line(silver,13,new Vector2(195,326),new Vector2(181,275),new Vector2(270,275),new Vector2(261,326));
            Line(white,18,new Vector2(127,329),new Vector2(514,329));
            pen.fillColor=Tint("526B82");
            pen.BeginPath();
            pen.MoveTo(new(86,70));
            pen.LineTo(new(128,70));
            pen.LineTo(new(204,208));
            pen.LineTo(new(246,228));
            pen.LineTo(new(282,224));
            pen.LineTo(new(313,250));
            pen.LineTo(new(261,285));
            pen.LineTo(new(171,285));
            pen.LineTo(new(104,139));
            pen.ClosePath();
            pen.Fill();
            Line(white,10,new Vector2(126,74),new Vector2(213,244),new Vector2(277,224));
            Line(hot,12,new Vector2(92,76),new Vector2(111,142),new Vector2(177,278),new Vector2(256,278),new Vector2(303,250));
        }

        internal void LocalizeDesk(bool english,ClubState state)
        {
            deskEnglish=english;
            category.text=english ? "Equipment catalogue" : "Каталог оборудования";
            prompt.text=english ? "E    Open catalogue" : "E    Открыть каталог";
            UpdateOffer(state);
        }

        // Update on order transitions, including a delivery that arrives while the player walks.
        void UpdateOffer(ClubState state)
        {
            string T(string ru,string en) => deskEnglish ? en : ru;
            bool ordered=state.delivery!=Delivery.None;
            if (state.Modular)
            {
                var part=ordered?state.shipment:state.Required;
                model.text=(part==ComponentPack.Profile || part==ComponentPack.Direct || part==ComponentPack.Wide) ? "D1" : "S1";
                contents.text=state.delivery switch
                {
                    Delivery.InTransit => T("В пути","On the way"),
                    Delivery.Box => T("На складе","In storage"),
                    Delivery.Kit => T("Распаковано","Unpacked"),
                    _ => part==ComponentPack.Belt || part==ComponentPack.Direct ?
                        T("Руль и педали","Wheel and pedals") : T("ПК и монитор","PC and screen")
                };
                cost.text=ordered ? T("Оплачено","Paid") : "$"+ClubState.Cost(part);
                cost.style.color=Tint(ordered ? "8EDFC4" : "FFFFFF");
                return;
            }
            bool upgrade=!ordered && state.NextUpgrade>=0;
            model.text=upgrade ? "D1" : "S1";
            contents.text=state.delivery switch
            {
                Delivery.InTransit => T("В пути","On the way"),
                Delivery.Box => T("На складе","In storage"),
                Delivery.Kit => T("Распаковано","Unpacked"),
                _ => upgrade ? T("Прямой привод","Direct drive") : T("Полный комплект","Complete kit")
            };
            cost.text=ordered ? T("Оплачено","Paid") : "$"+(upgrade ? ClubState.UpgradePrice : ClubState.Price);
            cost.style.color=Tint(ordered ? "8EDFC4" : "FFFFFF");
        }

        static void DisposePanel(UIDocument document,PanelSettings settings)
        {
            if (document) document.enabled=false;
            if (!settings) return;
            Object.Destroy(settings.targetTexture);
            Object.Destroy(settings);
        }
    }
}
