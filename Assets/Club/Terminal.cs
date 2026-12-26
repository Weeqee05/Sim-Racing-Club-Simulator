using UnityEngine;
using UnityEngine.UIElements;

namespace Club
{
    public sealed partial class ClubRoom
    {
        UIDocument terminal, instruments;
        PanelSettings deskSettings, replaySettings;
        Label category, model, contents, cost, prompt;
        VisualElement dayPanel;
        Label daySales,daySessions,dayRevenue,dayCount;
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

        UnityEngine.UIElements.Image product;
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

            Block(0,0,1280,118,"101821");
            for (int i=0;i<3;i++) Block(55+21*i,38,14,42,i==2?"FF764A":"EFF4F8");
            Text("SIM CLUB",45,128,19,380,"F6FAFF",true);
            category=Text("",41,650,21,568,"CCD9E5");
            category.style.unityTextAlign=TextAnchor.MiddleRight;
            Block(58,192,88,9,"FF6437");
            model=Text("S1",106,50,201,502,"F6FAFF");
            model.style.unityFontDefinition=FontDefinition.FromFont(Resources.Load<Font>("Desk/RussoOne-Regular"));
            contents=Text("",47,54,326,561,"C6D8E6");
            contents.name="desk-state";
            cost=Text("",66,52,413,515,"FFFFFF",true);
            cost.name="desk-price";
            Block(57,548,490,105,"FF764A");
            prompt=Text("",42,60,561,478,"10171F",true);
            prompt.name="desk-action";
            prompt.style.unityTextAlign=TextAnchor.MiddleCenter;
            Block(606,118,674,602,"DEE5E8");
            product=new UnityEngine.UIElements.Image {scaleMode=ScaleMode.ScaleToFit};
            Place(product,606,154,660,516);
            // Share the existing 1280 × 720 render target. Refresh on state changes only.
            dayPanel=new VisualElement();
            Place(dayPanel,606,118,674,602);
            Label Result(int top,int size,bool value)
            {
                var label=Text("",size,58,top,570,value?"123E38":"334955",value);
                dayPanel.Add(label);
                return label;
            }
            daySales=Result(56,44,false);
            dayRevenue=Result(133,86,true);
            daySessions=Result(308,44,false);
            dayCount=Result(386,86,true);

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

        void Product(string tier,int stage)
        {
            model.text=tier;
            product.image=Resources.Load<Texture2D>("Desk/"+tier+stage);
        }

        internal void LocalizeDesk(bool english,ClubState state)
        {
            deskEnglish=english;
            UpdateOffer(state);
            if (parcel.activeSelf) SetShipment(state.shipment);
        }

        // Update on order transitions, including a delivery that arrives while the player walks.
        void UpdateOffer(ClubState state)
        {
            string T(string ru,string en) => deskEnglish ? en : ru;
            bool ordered=state.delivery!=Delivery.None;
            category.text=state.closed?T("Клуб закрыт","Club closed"):T("Каталог оборудования","Equipment catalogue");
            prompt.text=state.closed?T("E    Итоги дня","E    Day summary"):T("E    Открыть каталог","E    Open catalogue");
            bool summary=state.closed && !ordered && !state.Modular;
            product.style.display=summary?DisplayStyle.None:DisplayStyle.Flex;
            dayPanel.style.display=summary?DisplayStyle.Flex:DisplayStyle.None;
            if(summary)
            {
                model.text=T("День ","Day ")+state.Day;
                contents.text=T("На счёте","Available funds");
                cost.text="$"+state.money;
                cost.style.color=Tint("8EDFC4");
                daySales.text=T("Выручка","Revenue");
                dayRevenue.text="$"+state.TodayRevenue;
                daySessions.text=T("Сеансы","Sessions");
                dayCount.text=state.TodaySessions.ToString();
                return;
            }
            if (state.Modular)
            {
                var part=ordered?state.shipment:state.Required;
                Product((part==ComponentPack.Profile || part==ComponentPack.Direct || part==ComponentPack.Wide) ? "D1" : "S1",
                    part==ComponentPack.Belt || part==ComponentPack.Direct ? 1 :
                    part==ComponentPack.Wide || part==ComponentPack.Flat ? 2 : 0);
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
            Product(upgrade?"D1":"S1",0);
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
