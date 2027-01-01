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
        const string PackingBand="234A40";

        // Two ink stencils on the kraft flap. The print lies in the XZ plane and
        // batches with the grip inserts, without a second texture or a decal projector.
        void HandlingMarks(Transform box)
        {
            var points=new System.Collections.Generic.List<Vector3>();
            var indices=new System.Collections.Generic.List<int>();
            void Strip(float y,float left,float right,float bottom,float lo,float hi)
            {
                int n=points.Count;
                Vector3 Ink(float u,float v)=>new(.075f+v*.00225f,.501f,-.339f+u*.00124f);
                points.Add(Ink(left,y));
                points.Add(Ink(right,y));
                points.Add(Ink(hi,bottom));
                points.Add(Ink(lo,bottom));
                indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            void Bar(float x,float y,float w,float h)=>Strip(y,x,x+w,y+h,x,x+w);
            foreach(int x in new[]{0,110})
            {
                Bar(x,0,100,5);
                Bar(x,95,100,5);
                Bar(x,5,5,90);
                Bar(x+95,5,5,90);
            }
            // Fragile glass with a broken rim.
            Strip(16,22,42,33,25,36);
            Strip(16,50,78,33,40,75);
            Strip(33,25,45,48,32,39);
            Strip(33,51,75,48,41,68);
            Strip(48,32,68,59,46,54);
            Bar(46,59,8,18);
            Bar(30,77,40,7);
            // Keep dry. Raindrops and a solid umbrella with a hooked handle.
            for(int x=138;x<=182;x+=22) Strip(12,x,x+6,22,x-5,x+1);
            Strip(28,151,169,36,135,185);
            Strip(36,135,185,51,125,195);
            Bar(156,51,8,26);
            Strip(77,137,164,84,143,158);
            Bar(137,70,7,7);
            var mesh=new Mesh {name="Carton stencils"};
            mesh.SetVertices(points);
            mesh.SetUVs(0,points.ConvertAll(p=>new Vector2(p.z,p.x)));
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            models.Add(mesh.name,mesh);
            Part(box,mesh.name,mesh,Rubber);
        }

        GameObject ShippingCarton()
        {
            var box=Group(root,"Delivery",Vector3.zero);
            box.gameObject.AddComponent<BoxCollider>();
            const string kraft="B68552", liner="916545", tape="CFA87D";
            // Fine grain on the matte kraft liner, satin tape over the flap joint.
            Surface(Paint(kraft),"brushed_concrete_03","FFD193",Vector2.one*.82f,.13f);
            Paint(kraft).SetFloat("_Smoothness",.08f);
            Paint(tape).SetFloat("_Smoothness",.51f);
            Paint(PackingBand).SetFloat("_Smoothness",.36f);
            Detail(box,"Carton",0,-.004f,0,1,.988f,1,kraft,.009f);
            for(int side=-1;side<=1;side+=2)
            {
                Detail(box,"Lid flap",0,.494f,side*.251f,.997f,.012f,.497f,kraft,.004f);
                Detail(box,"Sealing tape",side*.501f,.435f,0,.003f,.131f,.079f,tape);
                Detail(box,"Handle patch",0,.25f,side*.501f,.294f,.139f,.005f,liner,.002f);
                Detail(box,"Handhold",0,.25f,side*.504f,.213f,.061f,.004f,Rubber,.0018f);
                Detail(box,"Rolled lip",0,.279f,side*.505f,.218f,.016f,.013f,kraft,.006f);
                var z=side*.391f;
                Detail(box,"Band",0,.509f,z,1.019f,.004f,.021f,PackingBand,.0018f);
                foreach(int end in new[]{-1,1})
                {
                    // Double-wall corner pads spread tension at both bends of the strap.
                    foreach(int level in new[]{-1,1})
                    {
                        float edge=level==1?.5f:-.487f;
                        Detail(box,"Edge guard",end*.458f,edge+level*.003f,z,.098f,.007f,.105f,liner,.003f);
                        Detail(box,"End guard",end*.503f,edge-level*.044f,z,.008f,.092f,.105f,liner,.003f);
                        foreach(int lip in new[]{-1,1})
                            Detail(box,"Guide rib",end*.466f,edge+level*.009f,z+lip*.018f,.068f,.007f,.006f,liner,.002f);
                    }
                    Detail(box,"Band",end*.509f,.005f,z,.004f,1.009f,.021f,PackingBand,.001f);
                    Detail(box,"Corner return",end*.501f,-.008f,side*.475f,.005f,.982f,.055f,liner,.002f);
                    Detail(box,"Corner spine",end*.475f,-.008f,side*.501f,.055f,.982f,.005f,liner,.002f);
                }
                Detail(box,"Overlap",-.175f,.512f,z,.116f,.003f,.021f,PackingBand);
                Detail(box,"Crimp seal",-.18f,.515f,z,.056f,.009f,.033f,Alloy,.003f);
                for(int i=-1;i<=1;i++)
                    Detail(box,"Compression groove",-.18f+i*.014f,.520f,z,.005f,.002f,.025f,Rubber);
            }
            Detail(box,"Tape",0,.501f,0,1.003f,.002f,.079f,tape);
            Detail(box,"Fold",0,.5025f,0,.989f,.001f,.003f,"896647");
            HandlingMarks(box);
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
            return box.gameObject;
        }

        void SetShipment(ClubState state)
        {
            int target=state.telemetryTarget;
            ComponentPack pack=state.shipment;
            bool coffee=state.CoffeePending;
            string T(string ru,string en)=>deskEnglish?en:ru;
            bool d1=pack==ComponentPack.Profile || pack==ComponentPack.Direct || pack==ComponentPack.Wide;
            string tier=state.BudgetRigPending?"B1":d1?"D1":"S1";
            bool frame=pack==ComponentPack.Steel || pack==ComponentPack.Profile;
            bool controls=pack==ComponentPack.Belt || pack==ComponentPack.Direct;
            bool full=pack==ComponentPack.None;
            var size=state.BulkCoffeePending ? new Vector3(.48f,.40f,.59f) :
                coffee?(state.CoffeeInstalled?new Vector3(.38f,.31f,.54f):new Vector3(.57f,.604f,.58f)):
                target>0?new Vector3(.41f,.32f,.53f) : full?new Vector3(1.04f,.86f,.98f) :
                frame?new Vector3(.84f,.69f,1.09f) :
                controls?new Vector3(.56f,.396f,.717f) : new Vector3(.64f,.626f,d1?1.09f:.885f);
            parcel.transform.localPosition=new Vector3(-2.72f,.153f+size.y*.5f,1.33f);
            parcel.transform.localScale=size;
            // Dedicated PET strapping distinguishes frame, controls and display cartons.
            Paint(PackingBand).color=Tint(coffee?"9A5B24":target>0?"267464":full?"23282B":frame?PackingBand:controls?"255882":"AD4A26");
            // A lid flap only fits 16 cm between tape and strap. Keep the full 2:1
            // print on the approach face, inside both bands and below the tape return.
            float width=target>0?.382f:.42f;
            sticker.localPosition=new Vector3(.503f,target>0?.05f:.067f,0);
            sticker.localScale=new Vector3(1,width*.5f/size.y,width/size.z);
            sticker.GetComponent<Renderer>().sharedMaterial.color=target>0?Color.white*1.42f:Color.white;
            if(coffee)
            {
                packNumber.text="1 / 1";
                manifest.text=state.BulkCoffeePending ? T("Кофе · 24 порции","Coffee · 24 cups") :
                    state.CoffeeInstalled ? T("Кофе · 12 порций","Coffee · 12 cups") :
                    T("Кофемашина","Coffee machine");
                return;
            }
            if(target>0)
            {
                packNumber.text="T1   /   "+T("Место ","Rig ")+target;
                manifest.text=T("Экран телеметрии","Timing display");
                return;
            }
            packNumber.text=tier+"   "+(full?"1 / 1":frame?"1 / 3":controls?"2 / 3":"3 / 3");
            manifest.text=state.BudgetRigPending?T("Стол и руль","Desk and wheel"):full?T("Полный комплект","Complete kit"):
                frame?T("Рама и кресло","Frame and seat"):
                controls?T("Руль и педали","Wheel and pedals"):T("ПК и монитор","PC and monitor");
        }

        UnityEngine.UIElements.Image product;
        internal static readonly Vector3 ScreenCentre=new(-2.7f,1.29f,-.687f);
        internal const float ScreenHalfWidth=.38f;
        void BuildTerminal()
        {
            terminal=DisplayPanel("Reception screen",1280,720);
            deskSettings=terminal.panelSettings;
            var view=terminal.rootVisualElement;
            view.style.backgroundColor=Tint("F8FAFC");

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
                item.style.unityFontDefinition=FontDefinition.FromFont(Resources.Load<Font>(bold?"Desk/PT_Sans-Web-Bold":"Desk/PT_Sans-Web-Regular"));
                item.style.fontSize=size;

                item.style.color=Tint(color);
                item.style.unityTextAlign=TextAnchor.MiddleLeft;
                item.style.whiteSpace=WhiteSpace.NoWrap;
                Place(item,x,y,w,size+28);
                return item;
            }

            Block(0,0,1280,110,"203B62");
            var cart=ClubView.Mark(view,"cart",62,Color.white);
            cart.style.marginLeft=48;
            cart.style.marginTop=24;
            category=Text("",50,134,12,1030,"FFFFFF",true);
            model=Text("S1",94,55,149,525,"192F4A",true);
            contents=Text("",46,58,278,550,"3E5468");
            contents.name="desk-state";
            cost=Text("",69,56,358,545,"176449",true);
            cost.name="desk-price";
            Block(60,542,510,110,"176BCD");
            prompt=Text("",43,60,561,510,"FFFFFF",true);
            prompt.name="desk-action";
            prompt.style.unityTextAlign=TextAnchor.MiddleCenter;
            product=new UnityEngine.UIElements.Image {scaleMode=ScaleMode.ScaleToFit};
            Block(606,110,674,610,"DEE5E8");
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

            // Resources/Keep*.mat retain runtime-only Lit variants in Windows builds.
            var finish=new Material(shader) {name="Terminal",color=Color.black};
            finish.SetFloat("_Smoothness",.22f);
            finish.EnableKeyword("_EMISSION");
            finish.SetTexture("_EmissionMap",terminal.panelSettings.targetTexture);
            finish.SetColor("_EmissionColor",Color.white*1.12f);
            palette.Add(finish.name,finish);

            // A single plane facing the player. No texture wrapping across the bezel.
            const float x=ScreenHalfWidth, y=x*9/16;
            var glass=new Mesh {name="Screen glass"};
            glass.vertices=new Vector3[]{new(-x,-y,0),new(-x,y,0),new(x,y,0),new(x,-y,0)};
            glass.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            glass.triangles=new[]{0,1,2,0,2,3};
            glass.RecalculateNormals();
            glass.RecalculateTangents();
            models.Add(glass.name,glass);
            var display=Part(root,"Display",glass,Dark);
            display.localPosition=ScreenCentre;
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
            if (parcel.activeSelf) SetShipment(state);
        }

        // Refresh the world monitor only on a change of guest or offer, never per frame.
        int displayedQuote;
        static int DeskQuote(ClubState state)
        {
            if(!state.waitingAtDesk || state.closed || state.Modular || state.delivery!=Delivery.None) return 0;
            return state.AgreedDeskPrice>0 ? -state.AgreedDeskPrice : state.DeskOfferPrice;
        }

        internal void RefreshDeskGuest(ClubState state)
        {
            if(DeskQuote(state)!=displayedQuote) UpdateOffer(state);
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
            displayedQuote=DeskQuote(state);
            if(displayedQuote!=0)
            {
                bool agreed=displayedQuote<0;
                int price=Mathf.Abs(displayedQuote);
                Product(price==ClubState.Fee ? "S1" : "D1",0);
                category.text=T("Гость у стойки","Guest at reception");
                contents.text=agreed ? T("Согласовано до","Agreed up to") : T("Бюджет гостя","Guest budget");
                cost.text="$"+price;
                cost.style.color=Tint(agreed?"176449":"8C4327");
                if(!agreed) prompt.text=T("E    Тарифы","E    Session rates");
                return;
            }
            if(summary)
            {
                model.text=T("День ","Day ")+state.Day;
                contents.text=T("На счёте","Available funds");
                cost.text="$"+state.money;
                cost.style.color=Tint("176449");
                daySales.text=T("Выручка","Revenue");
                dayRevenue.text="$"+state.TodayRevenue;
                daySessions.text=T("Сеансы","Sessions");
                dayCount.text=state.TodaySessions.ToString();
                return;
            }
            if(state.CoffeePending)
            {
                product.style.display=DisplayStyle.None;
                model.text=T("Кофе","Coffee");
                contents.text=state.BulkCoffeePending ? T("24 порции","24 cups") :
                    state.CoffeeInstalled?T("12 порций","12 cups"):T("Кофемашина","Coffee machine");
                cost.text=state.delivery==Delivery.Box?T("На складе","In storage"):
                    state.delivery==Delivery.Kit?T("Распаковано","Unpacked"):T("В пути","In transit");
                cost.style.color=Tint("176449");
                return;
            }
            if(state.TelemetryPending)
            {
                Product(state.IsDirect(state.telemetryTarget-1)?"D1":"S1",0);
                model.text="T1";
                contents.text=T("Экран · место ","Display · rig ")+state.telemetryTarget;
                cost.text=state.delivery==Delivery.Box?T("На складе","In storage"):
                    state.delivery==Delivery.Kit?T("К установке","Ready to fit"):T("В пути","In transit");
                cost.style.color=Tint("176449");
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
                cost.style.color=Tint(ordered ? "176449" : "172C45");
                return;
            }
            bool upgrade=!ordered && state.NextUpgrade>=0;
            if(state.CanOrderBudgetRig)
            {
                Product("B1",0);
                contents.text=T("Стол с рулём","Wheel and desk");
                cost.text="$"+ClubState.BudgetRigPrice;
                cost.style.color=Tint("172C45");
                return;
            }
            if(state.BudgetRigPending) Product("B1",0);
            else Product(upgrade?"D1":"S1",0);
            contents.text=state.delivery switch
            {
                Delivery.InTransit => T("В пути","On the way"),
                Delivery.Box => T("На складе","In storage"),
                Delivery.Kit => T("Распаковано","Unpacked"),
                _ => upgrade ? T("Прямой привод","Direct drive") : T("Полный комплект","Complete kit")
            };
            cost.text=ordered ? T("Оплачено","Paid") : "$"+(upgrade ? ClubState.UpgradePrice : ClubState.Price);
            cost.style.color=Tint(ordered ? "176449" : "172C45");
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
