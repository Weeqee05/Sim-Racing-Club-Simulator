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

        UIDocument waybill;
        PanelSettings waybillSettings;
        Label manifest, packNumber;
        Transform sticker;

        GameObject ShippingCarton()
        {
            var box=Group(root,"Delivery",Vector3.zero);
            box.gameObject.AddComponent<BoxCollider>();
            const string kraft="B68552";
            Surface(Paint(kraft),"scuba_suede",kraft,new Vector2(2,2),.12f,false);
            Detail(box,"Carton",0,-.004f,0,1,.988f,1,kraft,.009f);
            for(int side=-1;side<=1;side+=2)
            {
                Detail(box,"Lid flap",0,.494f,side*.251f,.997f,.012f,.497f,kraft,.004f);
                Detail(box,"Sealing tape",side*.501f,.435f,0,.003f,.131f,.079f,"CFA87D");
                var z=side*.391f;
                Detail(box,"Band",0,.504f,z,1.005f,.006f,.021f,Rubber,.002f);
                foreach(int end in new[]{-1,1})
                {
                    Detail(box,"Edge guard",end*.47f,.502f,z,.062f,.004f,.062f,"916545");
                    Detail(box,"End guard",end*.502f,.47f,z,.004f,.063f,.062f,"916545");
                    Detail(box,"Band",end*.505f,.003f,z,.004f,1.008f,.021f,Rubber,.001f);
                }
                Detail(box,"Buckle",-.18f,.51f,z,.043f,.01f,.028f,Frame,.003f);
            }
            Detail(box,"Tape",0,.501f,0,1.003f,.002f,.079f,"CFA87D");
            Detail(box,"Fold",0,.5025f,0,.989f,.001f,.003f,"896647");
            Batch(box,"Kraft");

            waybill=DisplayPanel("Packing slip",768,384);
            waybillSettings=waybill.panelSettings;
            var view=waybill.rootVisualElement;
            view.style.backgroundColor=Tint("F7F4EA");
            var ink=Tint("182328");
            Label Print(string value,int x,int y,int size)
            {
                var label=new Label(value);
                label.style.position=Position.Absolute;
                label.style.left=x;
                label.style.top=y;
                label.style.fontSize=size;
                label.style.unityFontStyleAndWeight=FontStyle.Bold;
                label.style.color=ink;
                view.Add(label);
                return label;
            }
            void Bar(int x,int y,int w,int h,Color color)
            {
                var mark=new VisualElement();
                mark.style.position=Position.Absolute;
                mark.style.left=x;
                mark.style.top=y;
                mark.style.width=w;
                mark.style.height=h;
                mark.style.backgroundColor=color;
                view.Add(mark);
            }
            Bar(0,0,768,77,ink);
            Print("///  SIM CLUB",28,7,46).style.color=Color.white;
            packNumber=Print("",499,7,46);
            packNumber.style.color=Tint("FF885E");
            manifest=Print("",26,103,60);
            manifest.name="packing-list";
            Bar(33,202,702,4,ink);
            int x=36;
            for(int j=0;j<57;j++)
            {
                int width=4+(j*7%5);
                Bar(x,235,width,108,ink);
                x+=width+4+(j%3);
            }
            foreach(int arrow in new[]{673,714})
            {
                Bar(arrow,266,8,76,ink);
                for(int i=0;i<6;i++) Bar(arrow-i*3,236+i*5,8+i*6,6,ink);
            }

            var paper=new Material(shader){name="Paper",color=Color.white};
            paper.SetTexture("_BaseMap",waybillSettings.targetTexture);
            paper.SetFloat("_Smoothness",.13f);
            palette.Add(paper.name,paper);
            var labelMesh=new Mesh {name="Carton label"};
            labelMesh.vertices=new Vector3[]{new(0,-.5f,-.5f),new(0,.5f,-.5f),new(0,.5f,.5f),new(0,-.5f,.5f)};
            labelMesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            labelMesh.triangles=new[]{0,1,2,0,2,3};
            labelMesh.RecalculateNormals();
            labelMesh.RecalculateTangents();
            models.Add(labelMesh.name,labelMesh);
            sticker=Part(box,"Shipping label",labelMesh,Dark);
            sticker.GetComponent<Renderer>().sharedMaterial=paper;
            sticker.localPosition=new Vector3(.503f,.067f,0);
            return box.gameObject;
        }

        void SetShipment(ComponentPack pack)
        {
            string T(string ru,string en)=>deskEnglish?en:ru;
            bool d1=pack==ComponentPack.Profile || pack==ComponentPack.Direct || pack==ComponentPack.Wide;
            string tier=d1?"D1":"S1";
            bool frame=pack==ComponentPack.Steel || pack==ComponentPack.Profile;
            bool controls=pack==ComponentPack.Belt || pack==ComponentPack.Direct;
            bool full=pack==ComponentPack.None;
            var size=full?new Vector3(1.04f,.86f,.98f) :
                frame?new Vector3(.84f,.69f,1.09f) :
                controls?new Vector3(.56f,.396f,.717f) : new Vector3(.64f,.626f,d1?1.09f:.885f);
            parcel.transform.localPosition=new Vector3(-2.72f,.153f+size.y*.5f,1.33f);
            parcel.transform.localScale=size;
            sticker.localScale=new Vector3(1,.21f/size.y,.42f/size.z);
            packNumber.text=tier+"   "+(full?"1 / 1":frame?"1 / 3":controls?"2 / 3":"3 / 3");
            manifest.text=full?T("Полный комплект","Complete kit"):
                frame?T("Рама и кресло","Frame and seat"):
                controls?T("Руль и педали","Wheel and pedals"):T("ПК и монитор","PC and monitor");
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
            if (parcel.activeSelf) SetShipment(state.shipment);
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
