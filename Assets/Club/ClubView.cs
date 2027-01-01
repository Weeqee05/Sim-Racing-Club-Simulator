using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Club
{
    public sealed class ClubView
    {
        public int DeliverySeconds { get; set; }=3;
        public int RideSeconds { get; set; }=30;
        readonly VisualElement root,hud,menu,help,shade;
        readonly ClubGame game;
        static readonly string FirstOrderRu="Закажите S1 за $"+ClubState.Price+" на ПК у стойки";
        static readonly string FirstOrderEn="Order the $"+ClubState.Price+" S1 at the front desk PC";
        readonly PanelSettings settings;
        readonly Texture2D fade;
        readonly Label cash,occupancy,objective,note,day,guest;
        readonly VisualElement seats,cleaning,progress;
        readonly Label wipeStage,serviceMarker;
        Label optionsCountdown;
        int markedRig;
        VisualElement taskbar;
        string currentApp;
        static readonly Color Ink=new Color32(26,50,76,255);
        static readonly Color Blue=new Color32(13,87,162,255);
        readonly Font display=Resources.Load<Font>("Desk/RussoOne-Regular");
        readonly Font regular=Resources.Load<Font>("Desk/PT_Sans-Web-Regular");
        readonly Font bold=Resources.Load<Font>("Desk/PT_Sans-Web-Bold");
        static readonly Color Orange=new Color32(255,100,55,255);
        static readonly Color Navy=new Color32(16,24,33,255);
        string lastHint;
        VisualElement rail,workspace,front;
        Button first;
        Action cancelStaffReview,cancelExpansionReview,cancelTelemetryReview,cancelCoffeeReview;
        bool english;
        string T(string ru,string en)=>english?en:ru;

        static VisualElement Box(VisualElement owner,string classes="",string id="")
        {
            var node=new VisualElement { name=id };
            foreach(string c in classes.Split(' ')) if (c.Length>0) node.AddToClassList(c);
            owner.Add(node);
            return node;
        }

        static void Face(VisualElement node,Font font)
        {
            node.style.unityFont=font;
            node.style.unityFontDefinition=FontDefinition.FromFont(font);
        }

        Label Write(VisualElement owner,string value,int size=17,string style="",Font font=null)
        {
            var node=new Label(value){pickingMode=PickingMode.Ignore};
            if(style!="") node.AddToClassList(style);
            node.style.fontSize=size;
            Face(node,font?font:regular);
            owner.Add(node);
            return node;
        }

        // Shared outline set in a 24 unit grid. The same marks appear on the
        // physical terminal, the manager's HUD and the menu.
        internal static VisualElement Mark(VisualElement owner,string kind,int size,Color color)
        {
            var icon=Box(owner);
            icon.pickingMode=PickingMode.Ignore;
            icon.style.width=icon.style.height=size;
            icon.style.flexShrink=0;
            icon.generateVisualContent+=ctx=>
            {
                if(icon.contentRect.width<1) return;
                var p=ctx.painter2D;
                float unit=icon.contentRect.width/24;
                p.strokeColor=p.fillColor=color;
                p.lineJoin=LineJoin.Round;
                p.lineCap=LineCap.Round;
                p.lineWidth=unit*1.9f;
                void Path(bool fill,params float[] lines)
                {
                    p.BeginPath();
                    p.MoveTo(new Vector2(lines[0],lines[1])*unit);
                    for(int i=2;i<lines.Length;i+=2)p.LineTo(new Vector2(lines[i],lines[i+1])*unit);
                    if(fill){p.ClosePath();p.Fill();}else p.Stroke();
                }
                switch(kind)
                {
                    case "brand":
                        for(int i=0;i<3;i++)
                        {
                            float x=i*7;
                            p.fillColor=i==2?Orange:color;
                            Path(true,x,19,x+4,5,x+9,5,x+5,19);
                        }
                        break;
                    case "load": Path(false,4,7,4,13,10,13);Path(false,4,13,7,6,13,3,19,6,21,12,19,18,13,21,8,19);Path(false,13,7,13,13,16,15);break;
                    case "save": Path(false,3,3,17,3,21,7,21,21,3,21,3,3);Path(false,7,21,7,13,17,13,17,21);Path(false,8,3,8,8,15,8,15,3);break;
                    case "language": Path(false,3,12,4,7,8,4,12,3,16,4,20,7,21,12,20,17,16,20,12,21,8,20,4,17,3,12,21,12);Path(false,12,3,9,8,9,16,12,21,15,16,15,8,12,3);break;
                    case "seat": Path(false,3,20,21,20,21,7,16,7);Path(false,3,4,7,15,14,15,14,20);Path(false,16,4,16,11);break;
                    case "funds": Path(false,20,8,4,8,4,6,16,3,16,8,21,8,21,20,4,20,4,8);Path(false,21,12,15,12,15,16,21,16);break;
                    case "floor":Path(false,3,3,21,3,21,21,3,21,3,3);Path(false,10,3,10,13,3,13);Path(false,15,12,21,12);break;
                    case "goal": Path(false,5,21,5,4,20,4,17,9,20,14,5,14);break;
                    case "return-floor":Path(false,9,3,3,3,3,21,9,21);Path(false,8,12,21,12,15,6);Path(false,21,12,15,18);break;
                    case "day":Path(false,3,5,21,5,21,21,3,21,3,5);Path(false,3,10,21,10);Path(false,8,3,8,7);Path(false,16,3,16,7);Path(false,8,15,11,18,16,13);break;
                    case "close-day":Path(false,5,10,19,10,19,21,5,21,5,10);Path(false,8,10,8,7,10,4,14,4,16,7,16,10);Path(false,12,15,12,17);break;
                    case "open-day":Path(false,5,10,19,10,19,21,5,21,5,10);Path(false,8,10,8,7,10,4,14,4,16,7);Path(false,12,15,12,17);break;
                    case "report":Path(false,3,3,3,21,21,21);Path(false,8,16,8,11);Path(false,13,16,13,5);Path(false,18,16,18,8);break;
                    case "prices":Path(false,3,3,12,3,22,13,13,22,3,12,3,3);Path(false,7,7,8,7,8,8,7,8,7,7);break;
                    case "coffee":
                        Path(false,3,8,17,8,17,15,15,18,6,18,3,15,3,8);
                        Path(false,17,9,20,9,22,11,21,14,17,15);
                        Path(false,2,21,20,21); Path(false,8,5,7,2); Path(false,13,5,12,2);
                        break;
                    case "staff":
                        Path(false,12,3,15,4,16,7,15,10,12,11,9,10,8,7,9,4,12,3);
                        Path(false,4,21,4,18,6,15,10,14,12,17,14,14,18,15,20,18,20,21,4,21);
                        break;
                    case "check":Path(false,3,12,9,18,21,5);break;
                    case "parts":Path(false,3,7,12,3,21,7,21,17,12,21,3,17,3,7,12,11,21,7);Path(false,12,11,12,21);Path(false,8,5,16,9);break;
                    case "cart":Path(false,2,4,5,4,8,15,19,15,22,7,6,7);Path(false,10,19,10,20);Path(false,18,19,18,20);break;
                    case "refund": case "return": case "back": case "cancel": case "title": case "quit":
                        Path(false,10,5,3,12,10,19);Path(false,3,12,21,12);break;
                    default:Path(true,6,3,20,12,6,21);break;
                }
            };
            return icon;
        }

        public ClubView(GameObject host)
        {
            game=host.GetComponent<ClubGame>();
            settings=ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet=Resources.Load<ThemeStyleSheet>("ClubTheme");
            settings.scaleMode=PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution=new Vector2Int(1280,720);
            settings.screenMatchMode=PanelScreenMatchMode.Expand;
            var doc=host.AddComponent<UIDocument>();
            doc.panelSettings=settings;
            root=doc.rootVisualElement;
            root.styleSheets.Add(Resources.Load<StyleSheet>("Desk/ClubDesk"));
            root.AddToClassList("club");
            hud=Box(root,"layer middle","hud");
            var account=Box(hud,"","account");
            cash=Write(account,"",26,"",bold);
            cash.name="balance";
            var info=Box(account,"row");
            day=Write(info,"",17,"",bold);
            day.name="shift-day";
            var clock=Write(info,"",17,"",bold);
            clock.style.marginLeft=12;
            Clock(clock);
            seats=Box(account,"row");
            Mark(seats,"seat",19,Color.white).style.marginRight=5;
            occupancy=Write(seats,"",16,"",bold);
            occupancy.name="occupancy";
            var mission=Box(hud,"","objective");
            objective=Write(mission,"",18,"",bold);
            objective.name="session-lines";
            guest=Write(mission,"",17,"",bold);
            guest.name="guest-request";
            guest.style.display=DisplayStyle.None;
            help=Box(hud,"row","keys");
            Box(hud,"","reticle");
            serviceMarker=Write(hud,"",15,"",bold);
            serviceMarker.name="service-marker";
            serviceMarker.style.display=DisplayStyle.None;
            cleaning=Box(hud,"","cleaning");
            wipeStage=Write(cleaning,"",17,"",bold);
            wipeStage.name="wipe-stage";
            progress=Box(Box(cleaning,"","track"),"","wipe-progress");
            Wiping(-1);
            shade=Box(root,"layer");
            fade=new Texture2D(256,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int x=0;x<256;x++)
            {
                var ink=Navy;
                ink.a=.98f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(33,156,x)));
                fade.SetPixel(x,0,ink);
            }
            fade.Apply(false,true);
            menu=Box(root,"layer middle");
            note=Write(root,"",18,"",bold);
            note.name="notice";
        }

        // Show the PC's wall clock. A shift has no artificial time limit.
        static void Clock(Label clock)
        {
            void Tick()=>clock.text=DateTime.Now.ToString("HH:mm");
            Tick();
            clock.schedule.Execute(Tick).Every(1000);
        }

        public void Message(string value)
        {
            note.text=value;
            note.style.display=value.Length==0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        void Reset(bool play=false,bool side=false)
        {
            optionsCountdown=null;
            cancelStaffReview=cancelExpansionReview=cancelTelemetryReview=cancelCoffeeReview=null;
            first=null;
            rail=workspace=front=taskbar=null;
            Message("");
            menu.Clear();
            hud.style.display=play?DisplayStyle.Flex:DisplayStyle.None;
            shade.style.display=menu.style.display=play?DisplayStyle.None:DisplayStyle.Flex;
            shade.style.backgroundImage=side?new StyleBackground(fade):new StyleBackground(StyleKeyword.None);
            shade.style.backgroundColor=side?Color.clear:(Color)new Color32(3,9,15,182);
        }

        public void DeskMotion(bool moving)
        {
            root.style.display=moving?DisplayStyle.None:DisplayStyle.Flex;
            if(!moving && first!=null) FocusControl(first.name);
        }

        public void Localize(bool en)
        {
            english=en;
            markedRig=-1;
            ServiceMarker(0,default);
            lastHint=null;

        }

        public void Screen(string title,string detail)
        {
            Reset(title==null,true);
            if(title==null)return;
            front=Box(menu,"","front");
            if(title=="Sim Racing Club Simulator")
            {
                Write(front,"SIM RACING",38,"word",display);
                Write(front,"CLUB",88,"word",display);
                var line=Box(front,"row");
                Mark(line,"brand",34,Color.white).style.marginRight=9;
                Write(line,"SIMULATOR",21,"",display).style.letterSpacing=3;
                line.style.marginBottom=44;
            }
            else
            {
                Write(front,title,36,"",bold);
                Write(front,detail,18,"sub");
            }
        }
        Button AddButton(VisualElement parent,string id,string caption,Action action,bool enabled,bool hot=false,string icon=null)
        {
            var b=new Button(action){text=caption,name=id};
            Face(b,bold);
            if(enabled && hot)b.AddToClassList("hot");
            if(icon!=null)
            {
                bool tab=parent==rail || id=="coffee";
                var symbol=Mark(b,icon,21,!enabled?new Color32(128,142,154,255):
                    tab?(id==currentApp?Blue:Ink):Color.white);
                symbol.style.position=Position.Absolute;
                symbol.style.left=tab?13:9;
                symbol.style.top=id=="coffee"?9:tab?13:11;
            }
            parent.Add(b);
            b.SetEnabled(enabled);
            if(enabled && first==null && parent!=rail && id!="return" && id!="refund" && id!="coffee" && id!="coffee-refund")
            {
                first=b;
                b.schedule.Execute(()=>{if(first==b && b.panel!=null)b.Focus();});
            }
            return b;
        }

        public void FocusControl(string id)
        {
            var button=menu.Q<Button>(id);
            if(button==null || !button.enabledInHierarchy) return;
            first=button;
            button.schedule.Execute(()=>{if(first==button && button.panel!=null) button.Focus();});
        }

        void Shortcut(Button button)
        {
            var key=Write(button,"Esc",14,"shortcut",bold);
            key.name="escape-hint";
        }

        public void Action(string id,string text,Action callback,bool available=true)
        {
            if(rail!=null)
            {
                bool bottom=id=="back" || id=="return-floor" || id=="return" || id=="coffee";
                if(id==currentApp) callback=()=>{};
                var action=AddButton(bottom?taskbar:rail,id,text,callback,available,false,bottom && id!="coffee"?null:id);
                if(id==currentApp) action.AddToClassList("current");
                if(id=="back")
                {
                    taskbar.Insert(0,action);
                    Shortcut(action);
                    Spacer(taskbar);
                    Clock(Write(taskbar,"",17,"",bold));
                }
                if(id=="return")action.AddToClassList("danger");
                return;
            }
            var button=AddButton(front,id,text,callback,available);
            if(id=="resume" || id=="cancel" || id=="keep") Shortcut(button);
            Mark(button,"play",17,Orange).AddToClassList("pointer");
        }

        static void Spacer(VisualElement parent)=>Box(parent).style.flexGrow=1;

        VisualElement SettingsPanel(string id,string title)
        {
            Reset();
            var panel=Box(menu,"settings-panel",id);
            var heading=Box(panel,"row settings-heading");
            Mark(heading,"brand",30,Color.white).style.marginRight=14;
            Write(heading,title,32,"",bold);
            return panel;
        }

        public void Options(int music,int effects,int sensitivity,Vector2Int[] modes,int selected,
            bool fullscreen,int quality,int fps,Action<int,int,int,int,bool,int,int> apply,Action cancel,Action<int,int,bool> listen)
        {
            var panel=SettingsPanel("options",T("Настройки","Settings"));
            int[] limits={60,100,120,0};
            string[] levels={T("Низкое","Low"),T("Среднее","Medium"),T("Высокое","High")};
            int limit=Array.IndexOf(limits,fps);
            if(limit<0) limit=2;
            quality=Mathf.Clamp(quality,0,2);
            if(modes==null || modes.Length==0)
                modes=new[]{new Vector2Int(UnityEngine.Screen.width,UnityEngine.Screen.height)};
            selected=Mathf.Clamp(selected,0,modes.Length-1);

            VisualElement Row(string caption)
            {
                var row=Box(panel,"row between settings-row");
                Write(row,caption,20);
                return Box(row,"row between settings-control");
            }
            SliderInt Slider(string id,string caption,int initial,int low,int high)
            {
                var control=Row(caption);
                var slider=new SliderInt {name=id,lowValue=low,highValue=high,value=Mathf.Clamp(initial,low,high)};
                control.Add(slider);
                var value=Write(control,slider.value+"%",20,"settings-percent",bold);
                value.name=id+"-value";
                slider.RegisterValueChangedCallback(e=>value.text=e.newValue+"%");
                slider.RegisterCallback<FocusInEvent>(_=>control.AddToClassList("adjusting"));
                slider.RegisterCallback<FocusOutEvent>(_=>control.RemoveFromClassList("adjusting"));
                return slider;
            }
            Label Selector(string id,string caption,int count,Action<int> move)
            {
                var control=Row(caption);
                AddButton(control,id+"-prev","‹",()=>move(-1),count>1).AddToClassList("step");
                var value=Write(control,"",20,"settings-choice",bold);
                value.name=id+"-value";
                AddButton(control,id+"-next","›",()=>move(1),count>1).AddToClassList("step");
                control.RegisterCallback<NavigationMoveEvent>(e=>
                {
                    if(e.direction==NavigationMoveEvent.Direction.Left) move(-1);
                    else if(e.direction==NavigationMoveEvent.Direction.Right) move(1);
                    else return;
                    e.StopPropagation();
                });
                return value;
            }

            Write(panel,T("Звук и управление","Audio and controls"),17,"settings-section",bold);
            var musicLevel=Slider("music",T("Музыка","Music"),music,0,100);
            var effectsLevel=Slider("effects",T("Звуковые эффекты","Sound effects"),effects,0,100);
            musicLevel.RegisterValueChangedCallback(e=>listen(e.newValue,effectsLevel.value,false));
            effectsLevel.RegisterValueChangedCallback(e=>listen(musicLevel.value,e.newValue,true));
            var mouse=Slider("sensitivity",T("Чувствительность мыши","Mouse sensitivity"),sensitivity,25,200);

            Write(panel,T("Изображение","Display"),17,"settings-section",bold);
            Label resolution=null,graphics=null,cap=null;
            Button window=null;
            resolution=Selector("resolution",T("Разрешение","Resolution"),modes.Length,delta=>
            {
                selected=(selected+delta+modes.Length)%modes.Length;
                Refresh();
            });
            window=AddButton(Row(T("Режим экрана","Display mode")),"fullscreen","",()=>
            {
                fullscreen=!fullscreen;
                Refresh();
            },true);
            graphics=Selector("quality",T("Качество графики","Graphics quality"),levels.Length,delta=>
            {
                quality=(quality+delta+levels.Length)%levels.Length;
                Refresh();
            });
            cap=Selector("fps",T("Частота кадров","Frame rate limit"),limits.Length,delta=>
            {
                limit=(limit+delta+limits.Length)%limits.Length;
                Refresh();
            });
            void Refresh()
            {
                var mode=modes[selected];
                resolution.text=mode.x+" × "+mode.y+(selected==modes.Length-1?T("  (родное)","  (native)"):"");
                window.text=fullscreen?T("Во весь экран","Fullscreen"):T("В окне","Windowed");
                graphics.text=levels[quality];
                cap.text=limits[limit]==0?T("Без ограничений","Unlimited"):limits[limit]+" FPS";
            }
            Refresh();
            var actions=Box(panel,"row settings-actions");
            Shortcut(AddButton(actions,"options-cancel",T("Назад","Back"),cancel,true));
            Spacer(actions);
            AddButton(actions,"options-reset",T("Рекомендуемые","Recommended"),()=>
            {
                musicLevel.value=35;
                effectsLevel.value=80;
                mouse.value=100;
                selected=modes.Length-1;
                fullscreen=true;
                quality=2;
                limit=2;
                Refresh();
            },true);
            AddButton(actions,"options-apply",T("Применить","Apply"),()=>
            {
                if(panel.panel!=null) apply(musicLevel.value,effectsLevel.value,mouse.value,
                    selected,fullscreen,quality,limits[limit]);
            },true).AddToClassList("primary");
            first=null;
            musicLevel.schedule.Execute(()=>{if(panel.panel!=null && first==null) musicLevel.Focus();});
        }

        public void VerifyOptions(Action keep,Action revert)
        {
            var panel=SettingsPanel("verify-options",T("Сохранить изменения?","Keep these settings?"));
            var timer=Box(panel,"row between settings-timer");
            Write(timer,T("Возврат к прежним настройкам через","Restoring previous settings in"),20);
            optionsCountdown=Write(timer,"",26,"",bold);
            optionsCountdown.name="options-seconds";
            SecondsLeft(15);
            var actions=Box(panel,"row between settings-actions");
            Shortcut(AddButton(actions,"options-revert",T("Вернуть","Revert"),revert,true));
            AddButton(actions,"options-keep",T("Сохранить","Keep changes"),keep,true).AddToClassList("primary");
        }

        public void SecondsLeft(int seconds)
        {
            if(optionsCountdown!=null) optionsCountdown.text=Mathf.Max(0,seconds)+T(" с"," s");
        }

        VisualElement Display(string title,string funds,string icon)
        {
            Reset();
            shade.style.display=DisplayStyle.None;
            var desk=Box(menu,"","computer");
            var bar=Box(desk,"row","bar");
            Mark(bar,icon,25,Color.white).style.marginRight=11;
            Write(bar,title,21,"",bold);
            Spacer(bar);
            Write(bar,T("На счёте","Balance"),16,"muted").style.marginRight=10;
            Write(bar,funds,22,"",bold).name="funds";
            return desk;
        }

        public VisualElement Catalogue(string title,string funds,string summary,string section)
        {
            currentApp=section;
            var desk=Display(title,funds,section);
            rail=Box(desk,"row","rail");
            workspace=Box(desk,"","workspace");
            var head=Box(workspace,"row","section");
            if(section=="seat" && game.Current.stations.Count==0)
            {
                if(game.Current.CanOrderBudgetRig)
                    summary=T("Выберите первое место. Позже можно улучшить B1 до S1, а S1 до D1.",
                        "Choose your first station. You can upgrade B1 to S1, then S1 to D1.");
                else if(game.Current.BudgetRigPending)
                    summary=T("Стол B1 оплачен. Esc для возврата в зал.","B1 desk paid. Esc to return to the club.");
                else if(game.Current.CanOrder)
                    summary=T("Начните с S1. Оплата в корзине. После установки можно перейти на D1.",
                        "Start with S1 and pay in the cart. Upgrade to D1 once your rig is installed.");
                else if(game.Current.delivery!=Delivery.None)
                    summary=T("Заказ S1 оплачен. Нажмите Esc, чтобы вернуться в зал.",
                        "S1 order paid. Press Esc to return to the club.");
            }
            Write(head,summary,18,"summary").name="section-summary";
            taskbar=Box(desk,"row","taskbar");
            return Box(workspace,"row between","spread");
        }

        public void DeskOffer(Action click)
        {
            var state=game.Current;
            if(state.CanOrderBudgetRig)
            {
                int price=ClubState.BudgetRigPrice;
                Offer(workspace.Q("spread"),"B1",T("Настольный комплект","Desk kit"),
                    T("Стол, стул, ПК, монитор, руль и педали.\nДоплата за S1 — $",
                      "Desk, chair, PC, monitor, wheel and pedals.\nUpgrade to S1 for $")+ClubState.BudgetUpgradePrice+
                    T(". Итого с B1 — $"," · Total with B1 $")+(price+ClubState.BudgetUpgradePrice),
                    "$"+ClubState.BudgetRigFee+T(" за сеанс"," per session"),
                    T("После покупки   $","Balance after purchase   $")+(state.money-price),
                    "budget",T("Купить B1","Buy B1"),click,true,price,0);
                return;
            }
            var header=workspace.Q("section");
            Spacer(header);
            var button=AddButton(header,"budget",
                T("B1 → S1   ·   План зала","B1 → S1   ·   Floor plan"),click,true);
            button.style.flexShrink=0;
            button.style.height=40;
            button.style.width=326;
        }

        string Shortfall(int price)
        {
            int gap=price-game.Current.money;
            bool desk=game.Current.IsBudgetRig(0) && game.Current.stations.Count==1;
            int rate=desk ? ClubState.BudgetRigFee : game.Current.StandardPrice;
            return T("Не хватает $","Short by $")+gap+"\n"+
                (desk?T("Сеансов B1   ","B1 sessions   "):T("Сеансов S1 без доплат   ","Base S1 sessions needed   "))+(gap+rate-1)/rate;
        }

        public void Offer(VisualElement row,string model,string title,string detail,string rate,
            string balance,string id,string caption,Action callback,bool available,int price,int shot,
            Action<string,string,string,int,Action,int> review=null,bool paid=false)
        {
            var product=Box(row,"listing");
            if(row.childCount==2) product.AddToClassList("second");
            var line=Box(product,"row");
            Write(line,model,23,"model",bold);
            Write(line,title,21,"",bold);
            var art=Box(product,"row photo");
            var preview=new Image {image=Resources.Load<Texture2D>("Desk/"+model+shot),
                scaleMode=ScaleMode.ScaleToFit,name=model+"-preview",pickingMode=PickingMode.Ignore};
            preview.style.flexGrow=1;
            preview.style.flexBasis=0;
            preview.style.height=206;
            art.Add(preview);
            if(currentApp=="seat" && model!="B1") Gallery(art,preview,model);
            Write(product,detail,17,"spec");
            var amount=Box(product,"row between price-line");
            Write(amount,"$"+price,26,"",bold).name=id+"-price";
            if(currentApp=="seat")
            {
                rate+="   ·   "+RideSeconds+T(" с"," s");
                // A blocked order keeps its delivery or installation instructions.
                var state=game.Current;
                bool fundingOnly=id=="upgrade" || (id=="order" && !paid && !state.Modular &&
                    !state.CoffeePending && !state.TelemetryPending && state.delivery==Delivery.None);
                if(fundingOnly && !available && state.money<price) balance=Shortfall(price);
            }
            Write(amount,rate,17,"rate",bold).name=id+"-rate";
            var order=Box(product,"row between");
            var status=Write(order,balance,16,available?"status":paid?"shipment":"issue",paid?bold:regular);
            status.name=id+"-status";
            AddButton(order,id,caption,review==null ? callback :
                ()=>review(model,title,detail,price,callback,shot),available,true,
                (id=="order" || id=="budget") && available?"cart":null);
        }

        // Changing the photo must never change the item reviewed or billed.
        void Gallery(VisualElement art,Image preview,string model)
        {
            var strip=Box(art,"between thumbs");
            string[] captions={T("Кокпит","Cockpit"),T("Руль","Wheel"),T("Монитор","Monitor")};
            for(int i=0;i<captions.Length;i++)
            {
                var texture=Resources.Load<Texture2D>("Desk/"+model+i);
                var thumb=new Button {name=model+"-photo-"+i,tooltip=captions[i]};
                thumb.AddToClassList("thumb");
                thumb.EnableInClassList("selected",i==0);
                thumb.Add(new Image {image=texture,scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore});
                thumb.clicked+=()=>
                {
                    preview.image=texture;
                    foreach(var other in strip.Children()) other.EnableInClassList("selected",other==thumb);
                };
                strip.Add(thumb);
            }
        }

        public void Basket(string model,string title,string detail,int price,int balance,int shot,Action accept,Action cancel,
            bool fullOrder,int standard=ClubState.Fee)
        {
            var desk=Display(T("Оформление заказа","Checkout"),"$"+balance,"cart");
            var bill=Box(desk,"","bill");
            var header=Box(bill,"row between");
            Write(header,T("Корзина","Cart"),28,"",bold);
            bool convert=fullOrder && model=="S1" && price==ClubState.BudgetUpgradePrice;
            bool completeRig=fullOrder && !convert && (model=="S1" || model=="B1");
            if(completeRig)
            {
                Write(header,T("Склад за стойкой   ·   Доставка через ","Storage behind reception   ·   Delivery in ")+
                    DeliverySeconds+T(" с после оплаты"," s after payment"),17,"sub").name="delivery-info";
            }
            var heading=Box(bill,"row table-head");
            Write(heading,T("Товар","Item"),17,"",bold).style.width=660;
            Write(heading,T("Количество","Quantity"),17,"",bold);
            Spacer(heading);
            Write(heading,T("Сумма","Amount"),17,"",bold);
            var item=Box(bill,"row","checkout-item");
            item.Add(new Image {image=Resources.Load<Texture2D>(model=="B1"?"Desk/B10":"Desk/"+model+shot),scaleMode=ScaleMode.ScaleToFit,name="product"});
            var copy=Box(item);
            copy.style.width=400;
            Write(copy,model+"   "+title,21,"",bold);
            Write(copy,detail,17,"sub");
            Write(item,"1",20,"",bold).style.marginLeft=34;
            Spacer(item);
            Write(item,"$"+price,23,"",bold);
            var dest=Box(bill,"row between");
            Write(dest,T("Останется на счёте","Remaining funds"),18,"sub");
            Write(dest,"$"+(balance-price),20,"",bold).name="projected";
            var total=Box(bill,"row between");
            total.style.marginTop=16;
            Write(total,T("К оплате","Order total"),22,"",bold);
            Write(total,"$"+price,26,"rate",bold);
            if(fullOrder)
            {
                bool direct=model=="D1";
                var estimate=Box(bill,"row between estimate");
                if(convert || direct)
                {
                    var state=game.Current;
                    int groups=direct ? state.DirectPaybackGroups : state.BudgetPaybackGroups;
                    Write(estimate,T("Окупаемость замены","Upgrade payback"),18,"",bold);
                    Write(estimate,groups>0 ? T("Около ","About ")+(groups*ClubState.DemandCycle)+T(" заявок"," requests") :
                        T("Нет прироста","No uplift"),18,"",bold).name="break-even";
                    string before=direct ? "S1 $" + state.ProjectedRigRevenue(false) : "B1 $" + state.ProjectedRigRevenue(true);
                    string after=direct ? "D1 $" + state.ProjectedDirectRevenue : "S1 $" + state.ProjectedRigRevenue(false);
                    Write(bill,T("За ","Per ")+ClubState.DemandCycle+T(" заявок    "," requests    ")+before+"  →  "+after+
                        T("    ·    Одно свободное место, без доплат","    ·    One available rig, no extras"),17,"sub").name="upgrade-comparison";
                }
                else
                {
                    int rate=model=="B1" ? ClubState.BudgetRigFee : standard;
                    Write(estimate,T("Сеансов до окупаемости","Sessions to break even"),18,"",bold);
                    Write(estimate,(price+rate-1)/rate+T(" по $"," at $")+rate,18,"",bold).name="break-even";
                }
            }
            Spacer(bill);
            var actions=Box(bill,"row between");
            Shortcut(AddButton(actions,"edit",completeRig?T("К каталогу","Catalogue"):T("Назад","Back"),cancel,true));
            AddButton(actions,"pay",T("Оплатить   $","Pay   $")+price,accept,true,true);
        }

        void DrawHall(VisualElement site,ClubState state,int selected,Action<int> pick,bool wide,bool preview=false)
        {
            site.Clear();
            // One scale for both axes and wings. The two-cell gap is not buildable.
            int unit=wide?15:24;
            var headings=Box(site,"row");
            Write(headings,T("Основной зал","Main hall"),16,"hall-caption",bold).style.width=18*unit;
            if(wide)
            {
                var east=Write(headings,preview?T("Новое крыло  +20 м²","New wing  +20 m²"):
                    T("Правое крыло","Right wing"),16,"hall-caption",bold);
                east.style.width=14*unit;
                east.style.marginLeft=2*unit;
            }
            var map=Box(site,"","layout");
            map.style.width=(wide?34:18)*unit;
            map.style.height=14*unit;
            map.generateVisualContent+=ctx=>
            {
                var pen=ctx.painter2D;
                pen.lineWidth=1;
                pen.strokeColor=new Color32(181,199,214,255);
                void Grid(int left,int right,Color fill)
                {
                    pen.fillColor=fill;
                    pen.BeginPath();
                    pen.MoveTo(new Vector2(unit*left,0));
                    pen.LineTo(new Vector2(unit*right,0));
                    pen.LineTo(new Vector2(unit*right,14*unit));
                    pen.LineTo(new Vector2(unit*left,14*unit));
                    pen.ClosePath();
                    pen.Fill();
                    pen.BeginPath();
                    for(int x=left;x<=right;x+=2)
                    {
                        pen.MoveTo(new Vector2(unit*x,0));
                        pen.LineTo(new Vector2(unit*x,14*unit));
                    }
                    for(int y=0;y<=14;y+=2)
                    {
                        pen.MoveTo(new Vector2(left*unit,unit*y));
                        pen.LineTo(new Vector2(right*unit,unit*y));
                    }
                    pen.Stroke();
                }
                Grid(0,18,new Color32(230,238,245,255));
                if(wide) Grid(20,34,new Color32(220,241,233,255));
            };
            Write(site,T("Вход","Entrance"),15,"hall-caption",bold).style.marginRight=wide?16*unit:0;
            for(int i=0;i<state.stations.Count;i++)
            {
                int index=i;
                var station=state.stations[i];
                var pin=AddButton(map,"rig-"+i,(i+1)+(wide?" · ":"  /  ")+
                    (station.equipment==Equipment.Budget?"B1":station.equipment==Equipment.DirectDrive?"D1":"S1"),()=>{if(!preview)pick(index);},true);
                if(preview) { pin.focusable=false; pin.pickingMode=PickingMode.Ignore; }
                pin.AddToClassList("pin");
                if(wide) pin.AddToClassList("compact");
                if(state.IsBusy(i) || station.NeedsCleaning)
                {
                    var marker=Write(pin,station.NeedsCleaning?T("УБОРКА","CLEAN"):T("ЗАНЯТО","BUSY"),wide?11:12,"occupied",bold);
                    marker.style.top=station.turns%2==0?(wide?71:109):(wide?34:59);
                }
                else if(state.delivery==Delivery.Kit && state.telemetryTarget==i+1)
                {
                    var marker=Write(pin,"T1",wide?11:12,"occupied",bold);
                    marker.name="t1-reserved";
                    marker.style.top=station.turns%2==0?(wide?71:109):(wide?34:59);
                }
                if(!preview && selected==i)
                {
                    pin.AddToClassList("chosen");
                    first=pin;
                    pin.schedule.Execute(()=>{if(first==pin && pin.panel!=null)pin.Focus();});
                }
                pin.style.left=unit*(station.x+3-station.HalfWidth)+3;
                pin.style.top=unit*(8-station.z-station.HalfDepth)+3;
                pin.style.width=2*unit*station.HalfWidth-6;
                pin.style.height=2*unit*station.HalfDepth-6;
                var panel=Box(pin,"monitor");
                panel.pickingMode=PickingMode.Ignore;
                bool horizontal=station.turns%2==0;
                int length=wide?36:58,offset=wide?7:16,far=8*unit-18;
                panel.style.width=horizontal?length:5;
                panel.style.height=horizontal?5:length;
                panel.style.left=station.turns==1?far:station.turns==3?7:offset;
                panel.style.top=station.turns==0?7:station.turns==2?far:offset;
            }
        }

        public void FloorPlan(string funds,ClubState state,int selected,Action<int> pick,Action review,
            int standard=ClubState.Fee,int premiumRate=ClubState.DirectFee,
            bool expanded=false,int price=2400,int requiredVisits=10,Action expand=null,
            Func<int,bool> hasTelemetry=null,int telemetryTarget=0,Action<int> orderTelemetry=null,
            Action cancelTelemetry=null,int telemetryPrice=600,int telemetryFee=25,bool vacated=true)
        {
            string summary=expanded?T("60 м²   ·   Правое крыло открыто. Кокпиты приобретаются отдельно.",
                "60 m²   ·   Right wing open. Purchase rigs separately."):
                T("40 м²   ·   Выберите место для проверки или улучшения.","40 m²   ·   Select a rig to check its status or upgrade it.");
            bool ready=state.paidVisits>=requiredVisits && state.money>=price;
            if(!expanded && expand!=null && !ready)
            {
                summary=T("40 м²   ·   Оплаченные сеансы для расширения   ","40 m²   ·   Paid sessions for expansion   ")+
                    Math.Min(state.paidVisits,requiredVisits)+" / "+requiredVisits;
                if(state.money<price) summary+=T("   ·   Не хватает $","   ·   Short by $")+(price-state.money);
            }
            var row=Catalogue(T("План зала","Floor plan"),funds,summary,"floor");
            var site=Box(row,"middle","site");
            DrawHall(site,state,selected,pick,expanded);
            var card=Box(row,"","inspection");
            var rig=state.stations[selected];
            bool busy=state.IsBusy(selected);
            bool pending=rig.equipment==Equipment.Pending;
            bool premium=rig.equipment==Equipment.DirectDrive;
            bool desk=state.IsBudgetRig(selected);
            bool reserved=telemetryTarget==selected+1 && state.delivery==Delivery.Kit;
            var profile=Box(card,"row between","rig-profile");
            var still=new Image{image=Resources.Load<Texture2D>(desk?"Desk/B10":premium?"Desk/D10":"Desk/S10"),scaleMode=ScaleMode.ScaleToFit};
            still.style.backgroundColor=(Color)new Color32(222,229,232,255);
            profile.Add(still);
            var specs=Box(profile,"spec-lines");
            var header=Box(specs,"row between");
            Write(header,T("Место ","Rig ")+(selected+1),23,"",bold).name="station-number";
            Write(header,desk?"B1":premium?"D1":"S1",20,"",bold);
            Write(specs,busy?T("Занято","Occupied"):rig.NeedsCleaning?T("Нужна уборка","Needs cleaning"):
                reserved?T("Резерв для T1","Reserved for T1"):T("Свободно","Available"),17);
            Write(specs,"$"+state.Rate(selected)+T(" за сеанс"," per session"),18,"",bold).name="active-fee";
            int cost=ClubState.UpgradePrice;
            var drive=Box(card,"row between rig-option");
            if(desk)
                Write(drive,"S1   +$"+(standard-ClubState.BudgetRigFee)+T(" за сеанс"," per session"),17,"gain",bold);
            else if(!premium&&!pending)
            {
                int gain=premiumRate-standard;
                Write(drive,"D1   +$"+gain+T(" за сеанс"," per session"),17,"gain",bold).name="uplift";
            }
            else Write(drive,T("Прямой привод D1","D1 direct drive"),18,"",bold);
            var info=pending?T("Оплачено. Установка D1 после сеанса.","Paid. Fitting D1 after this session."):
                premium?T("Установлен прямой привод.","Direct drive fitted."):
                state.money<cost?Shortfall(cost):
                busy?T("Замена после сеанса. Текущая цена сохранится.","Fitting after this session. Current fee unchanged."):
                T("Установка сразу после оплаты.","Ready to fit after payment.");
            if(desk)
            {
                cost=ClubState.BudgetUpgradePrice;
                info=busy || !vacated ? T("Дождитесь ухода гостя.","Wait for the guest to leave.") :
                    rig.NeedsCleaning ? T("Сначала очистите место.","Clean the station first.") :
                    state.Modular ? T("Завершите сборку.","Finish assembly first.") :
                    state.money<cost ? Shortfall(cost) :
                    state.stations.Count>1 ? T("Замена стола на кокпит. Откроются D1 и T1.","Replace the desk with a cockpit to unlock D1 and T1.") :
                    T("За 6 гостей   ·   B1 $","Per 6 guests   ·   B1 $")+state.ProjectedRigRevenue(true)+
                    "   /   S1 $"+state.ProjectedRigRevenue(false)+T("\nПосле замены доступны D1 и T1.","\nUnlocks D1 and T1.");
            }
            bool promised=!desk && !premium && !pending && state.LastStandardPromised;
            if(promised) info=T("Гость ждёт этот S1. Улучшение доступно после оплаты сеанса.",
                "This S1 is promised to a guest. Upgrade after check-in.");
            AddButton(drive,"fit",pending?T("Оплачено","Paid"):premium?T("Установлено","Installed"):
                T("Улучшить   $","Upgrade   $")+cost,review,desk ? vacated && state.CanUpgradeBudgetRig(selected) : !promised&&!pending&&!premium&&state.money>=cost,true);
            Write(card,info,16,"explanation");
            if(!desk && (hasTelemetry!=null || orderTelemetry!=null || telemetryTarget>0))
                TelemetryOption(row,card,state,selected,hasTelemetry?.Invoke(selected)==true,telemetryTarget,
                    orderTelemetry,cancelTelemetry,telemetryPrice,telemetryFee,pending?premiumRate:state.Rate(selected));
            if(expanded || expand==null) return;
            var section=workspace.Q("section");
            var caption=section.Q<Label>("section-summary");
            Spacer(section);
            Button offer=null;
            offer=AddButton(section,"expand",T("Правое крыло   +20 м²   $","Right wing   +20 m²   $")+price,
                ReviewExpansion,ready,true);

            void ReviewExpansion()
            {
                if(!ready || row.panel==null || cancelExpansionReview!=null || cancelTelemetryReview!=null) return;
                var back=taskbar.Q<Button>("back");
                string previous=back?.text;
                if(back!=null) back.text=T("Назад","Back");
                caption.text=T("Расширение клуба   ·   Предпросмотр","Club expansion   ·   Preview");
                card.style.display=offer.style.display=DisplayStyle.None;
                DrawHall(site,state,selected,pick,true,true);
                var bill=Box(row,"","annex-review");
                Write(bill,T("Открыть правое крыло?","Open the right wing?"),23,"",bold);
                Write(bill,T("Сразу после оплаты в новом зале можно размещать кокпиты. Оборудование покупается отдельно.",
                    "You can place rigs in the new hall as soon as you pay. Equipment is sold separately."),18,"annex-copy");
                void Line(string title,string value,string id)
                {
                    var line=Box(bill,"row between shift-line");
                    Write(line,title,18);
                    Write(line,value,20,"",bold).name=id;
                }
                Line(T("Площадь клуба","Club area"),T("с 40 до 60 м²","40 to 60 m²"),"expand-area");
                Line(T("Разовая оплата","One-time cost"),"$"+price,"expand-cost");
                Line(T("Останется на счёте","Balance after purchase"),"$"+(state.money-price),"expand-after");
                Spacer(bill);
                var actions=Box(bill,"row between");
                void Restore()
                {
                    if(back!=null) back.text=previous;
                    caption.text=summary;
                    bill.RemoveFromHierarchy();
                    card.style.display=offer.style.display=DisplayStyle.Flex;
                    DrawHall(site,state,selected,pick,false);
                    FocusControl("expand");
                }
                cancelExpansionReview=Restore;
                AddButton(actions,"confirm-expand",T("Оплатить $","Pay $")+price,()=>
                {
                    if(cancelExpansionReview!=Restore) return;
                    cancelExpansionReview=null;
                    expand();
                },true,true);
                AddButton(actions,"cancel-expand",T("Отмена","Cancel"),()=>CancelExpansionReview(),true);
                FocusControl("cancel-expand");
            }
        }

        public bool CancelExpansionReview()
        {
            if(cancelExpansionReview==null) return false;
            var restore=cancelExpansionReview;
            cancelExpansionReview=null;
            restore();
            return true;
        }

        public bool CancelTelemetryReview()
        {
            if(cancelTelemetryReview==null) return false;
            var restore=cancelTelemetryReview;
            cancelTelemetryReview=null;
            restore();
            return true;
        }

        void TelemetryOption(VisualElement row,VisualElement card,ClubState state,int index,bool installed,
            int target,Action<int> order,Action refund,int price,int fee,int rate)
        {
            int number=index+1;
            var line=Box(card,"row between rig-option");
            Write(line,T("Экран телеметрии T1","T1 telemetry display"),18,"",bold);
            var status=Write(card,"",16,"explanation");
            status.name="telemetry-status";
            if(target==number)
            {
                status.text=state.delivery switch
                {
                    Delivery.Box=>T("На складе. Нажмите E у коробки, чтобы распаковать T1.",
                        "In storage. Press E at the box to unpack T1."),
                    Delivery.Kit=>state.IsBusy(index)?T("Место в резерве. Дождитесь конца сеанса.",
                        "Reserved. Wait for the current session to end."):
                        state.stations[index].NeedsCleaning?T("Место в резерве. Сначала очистите кокпит.",
                            "Reserved. Clean the rig before fitting T1."):
                        T("Место в резерве. Нажмите E у кокпита, чтобы установить T1.",
                            "Reserved. Press E at the rig to fit T1."),
                    _=>T("T1 оплачен. Доставка на склад.","T1 paid for. On the way to storage.")
                };
                AddButton(line,"return-telemetry",T("Вернуть $","Refund $")+price,refund,refund!=null);
                return;
            }

            const int maxGuestBudget=200;
            string terms=rate+fee>maxGuestBudget ?
                T("При тарифе $","At $")+rate+T(" доплат за T1 нет. Снизьте тариф до $",
                    " guests cannot pay extra for T1. Lower the rate to $")+(maxGuestBudget-fee)+T(" или ниже."," or less."):
                "+$"+fee+T(" за сеанс, если у гостя есть $"," per session if the guest can spend $")+(rate+fee)+".";
            string blocked=target>0?T("T1 уже заказан для места ","T1 already ordered for rig ")+target+".":
                state.Modular?T("Сначала завершите сборку.","Finish assembling the rig first."):
                state.delivery!=Delivery.None?T("Сначала завершите текущий заказ.","Finish the current order first."):
                state.money<price?T("Не хватает $","Short by $")+(price-state.money):"";
            status.text=installed || blocked.Length==0?terms:blocked;
            if(status.text==terms && rate+fee>maxGuestBudget) status.AddToClassList("price-warning");
            bool available=!installed && blocked.Length==0 && order!=null;
            AddButton(line,"telemetry",installed?T("Установлен","Installed"):T("Заказать   $","Order   $")+price,
                Review,available,true);

            void Review()
            {
                if(!available || card.panel==null || cancelExpansionReview!=null || cancelTelemetryReview!=null) return;
                var back=taskbar.Q<Button>("back");
                var offer=workspace.Q<Button>("expand");
                var caption=workspace.Q<Label>("section-summary");
                string previous=back?.text,summary=caption.text;
                if(back!=null) back.text=T("Назад","Back");
                if(offer!=null) offer.style.display=DisplayStyle.None;
                caption.text=T("Экран телеметрии T1   ·   Место ","T1 telemetry display   ·   Rig ")+number;
                card.style.display=DisplayStyle.None;
                var bill=Box(row,"","telemetry-review");
                Write(bill,T("Разовая оплата   $","One-time cost   $")+price,23,"",bold);
                Write(bill,terms,18,"terms",bold).EnableInClassList("price-warning",rate+fee>maxGuestBudget);
                int count=(price+fee-1)/fee;
                Write(bill,T("До окупаемости   ","Break-even   ")+count+T(" доплаты по $"," surcharges of $")+fee,
                    17,"",bold).name="telemetry-payback";
                Write(bill,T("После доставки на склад распакуйте коробку (E). Место будет в резерве. Установите T1 на чистый свободный кокпит (E). До установки можно вернуть всю сумму.",
                    "Unpack the delivery in storage (E) to reserve the rig. Fit T1 at the clean, vacant rig (E). You can cancel for a full refund until installation."),17,"instructions");
                var balance=Box(bill,"row between");
                Write(balance,T("Останется на счёте","Balance after purchase"),18);
                Write(balance,"$"+(state.money-price),21,"",bold).name="telemetry-after";
                Spacer(bill);
                var actions=Box(bill,"row between");
                void Restore()
                {
                    if(back!=null) back.text=previous;
                    if(offer!=null) offer.style.display=DisplayStyle.Flex;
                    caption.text=summary;
                    bill.RemoveFromHierarchy();
                    card.style.display=DisplayStyle.Flex;
                    FocusControl("telemetry");
                }
                cancelTelemetryReview=Restore;
                AddButton(actions,"confirm-telemetry",T("Оплатить $","Pay $")+price,()=>
                {
                    if(cancelTelemetryReview!=Restore) return;
                    cancelTelemetryReview=null;
                    order(index);
                },true,true);
                AddButton(actions,"cancel-telemetry",T("Отмена","Cancel"),()=>CancelTelemetryReview(),true);
                FocusControl("cancel-telemetry");
            }
        }

        public void Prices(string funds,int standard,int premium,Action<int,int> apply,Action cancel,
            Func<int,int,int> delay=null,bool hasDirectTelemetry=false,bool waiting=false,Action acceptOffer=null)
        {
            var row=Catalogue(T("Тарифы за сеанс","Session rates"),funds,
                game.Current.IsBudgetRig(0) ? T("У B1 фиксированная цена $60. Тарифы ниже действуют на S1 и D1.",
                    "B1 stays at $60. The rates below apply to S1 and D1.") :
                T("Новые цены действуют со следующей оплаты. Уже оплаченные сеансы не изменятся.",
                    "New rates apply at the next check-in. Paid sessions keep their original price."),"prices");
            var sheet=Box(row,"","price-list");
            var head=Box(sheet,"row price-head");
            Write(head,T("Кокпит","Rig"),17,"price-rig",bold);
            Write(head,T("Скидка","Discount"),17,"price-column",bold);
            Write(head,T("Базовая","Base"),17,"price-column",bold);
            Write(head,T("Повышенная","High"),17,"price-column",bold);
            Write(head,T("По одной модели, без доплат","Each model alone, before extras"),17,"price-impact",bold);

            // Keep the draft in this panel. Back, Esc and switching tabs all discard it.
            int s1=standard,d1=premium;
            int offer=waiting && acceptOffer!=null ? game.Current.DeskOfferPrice : 0;
            Button save=null,once=null;
            Label forecast=null,quote=null;
            int currentSales=game.Current.PreviewFloor(standard,premium).receipts;
            bool CanOffer()=>waiting && offer>0 && game.Current.DeskOfferPrice==offer && s1==standard && d1==premium;
            void Preview()
            {
                bool changed=s1!=standard || d1!=premium;
                save.SetEnabled(changed);
                save.EnableInClassList("hot",changed);
                bool available=CanOffer();
                once?.SetEnabled(available);
                int cap=waiting ? game.Current.AgreedDeskPrice : 0;
                if(cap>0)
                {
                    string model=cap==ClubState.DirectFee ? "D1" : "S1";
                    quote.text=T("Этому гостю ","This guest · ")+model+T(" до $"," up to $")+cap+
                        T("   ·   Если тариф ниже, действует он. Оплата при выдаче места.",
                          "   ·   Lower rates still apply. Payment at check-in.");
                    quote.EnableInClassList("price-warning",false);
                }
                else if(available)
                {
                    quote.text=(offer==ClubState.DirectFee ? "D1" : "S1")+
                        T("   ·   Только этому гостю. Общий тариф не изменится. Оплата при выдаче места.",
                          "   ·   This guest only. Regular rates stay the same. Payment at check-in.");
                    quote.EnableInClassList("price-warning",false);
                }
                else if(waiting)
                {
                    var request=game.Current.NextGuest;
                    bool fits=game.Current.CanServeNext(s1,d1);
                    quote.text=T("У стойки   ·   Бюджет $","At reception   ·   Budget $")+request.budget+
                        (request.needsDirect ? T("   ·   Только D1","   ·   D1 only") : "")+
                        (fits ? T("   ·   Есть подходящий тариф","   ·   Eligible rate available") :
                        game.Current.CanFitAtLowestRates ? T("   ·   Снизьте цену","   ·   Lower the rate") :
                        request.needsDirect ? T("   ·   Нужен прямой привод","   ·   Requires a direct drive rig") :
                        T("   ·   D1 от $150. Нужен S1","   ·   D1 starts at $150. Needs S1"));
                    quote.EnableInClassList("price-warning",!fits);
                }
                else if(game.Current.stations.Count>0)
                {
                    var floor=game.Current.PreviewFloor(s1,d1);
                    int delta=floor.receipts-currentSales;
                    string change=delta==0 ? "" : " ("+Signed(delta)+")";
                    string timing=floor.timing==0 ? "" : T("   ·   из них T1 $","   ·   includes T1 $")+floor.timing;
                    string saved=floor.offers==0 ? "" : T("   ·   По договорённости до +$","   ·   One-offs up to +$")+floor.extra;
                    quote.text=T("Весь зал при свободных местах   ·   ","All rigs available   ·   ")+
                        floor.sessions+T(" из "," of ")+ClubState.DemandCycle+T(" гостей   ·   $"," guests   ·   $")+
                        floor.receipts+change+timing+saved;
                }
                if(delay==null) return;
                int current=delay(standard,premium), next=delay(s1,d1);
                string unit=T(" с"," s");
                forecast.text=T("Пауза после оплаты   ","After check-in   ")+next+unit+
                    (current==next?"":T("   (сейчас ","   (currently ")+current+unit+")");
            }
            void Tier(string model,int current,int low,int normal,int high)
            {
                var line=Box(sheet,"row price-row");
                var rig=Box(line,"row price-rig");
                rig.Add(new Image {image=Resources.Load<Texture2D>("Desk/"+model+"0"),
                    scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore});
                var title=Box(rig);
                Write(title,model,22,"",bold);
                Write(title,T("Сейчас $","Now $")+current,17,"price-now");
                var options=Box(line,"row");
                string prefix=model.ToLowerInvariant()+"-";
                var effect=Write(line,"",18,"price-impact");
                effect.name=prefix+"effect";
                void Select(int amount)
                {
                    if(model=="S1") s1=amount; else d1=amount;
                    foreach(var item in options.Children())
                        item.EnableInClassList("selected",item.name==prefix+amount);
                    effect.EnableInClassList("price-warning",amount==high);
                    int count=game.Current.EligibleGuests(amount,model=="D1");
                    string demand=count+T(" из "," of ")+ClubState.DemandCycle+T(" гостей   ·   $"," guests   ·   $")+(amount*count);
                    string reason=hasDirectTelemetry && model=="D1" && amount==high ?
                        T("Доплат за T1 не будет.","No T1 surcharges.") :
                        amount==low ? T("Быстрее при наличии ","Shorter waits with ")+model :
                        amount==normal ? T("Базовый тариф","Standard rate") :
                        T("Вместо $","Down from $")+(normal*game.Current.EligibleGuests(normal,model=="D1"))+
                            T(" по базовой цене"," at the standard rate");
                    effect.text=demand+"\n"+reason;
                }
                foreach(int amount in new[]{low,normal,high})
                {
                    var price=AddButton(options,prefix+amount,"$"+amount,()=>{Select(amount);Preview();},true);
                    Mark(price,"check",17,Color.white).AddToClassList("tick");
                }
                Select(current);
            }
            Tier("S1",standard,90,ClubState.Fee,120);
            Tier("D1",premium,150,ClubState.DirectFee,200);
            quote=Write(sheet,T("Скидка на каждый тип кокпита в зале сокращает паузу после оплаты на 1 с. Минимальная пауза — 2 с.",
                "Each discounted rig type installed in the club cuts the wait after check-in by 1 s, down to a minimum of 2 s."),17,"price-rule");
            quote.name="waiting-quote";
            if(!waiting && game.Current.stations.Count>0)
            {
                quote.style.fontSize=18;
                Face(quote,bold);
            }
            var actions=Box(sheet,"row price-actions");
            forecast=Write(actions,"",19,"",bold);
            forecast.name="price-delay";
            Spacer(actions);
            if(offer>0)
            {
                once=AddButton(actions,"desk-offer",T("Разово $","One-off $")+offer,()=>
                {
                    if(once.panel!=null && CanOffer()) acceptOffer();
                },true,true);
            }
            AddButton(actions,"cancel-prices",waiting && game.Current.AgreedDeskPrice>0 ? T("Назад","Back") : T("Отмена","Cancel"),cancel,true);
            save=AddButton(actions,"apply-prices",T("Применить","Apply"),()=>apply(s1,d1),false);
            Preview();
            FocusControl("s1-"+standard);
        }

        public bool CancelStaffConfirmation()
        {
            if(cancelStaffReview==null) return false;
            var restore=cancelStaffReview;
            cancelStaffReview=null;
            restore();
            return true;
        }

        public void Staff(string funds,ClubState state,int wage,bool hired,int services,string status,
            Action hire,Action cancel,int waitingGuests=0,
            bool barista=false,Action<bool> selectRole=null,Action hireBarista=null)
        {
            var row=Catalogue(T("Персонал","Staff"),funds,T("День ","Day ")+state.Day+
                T("   ·   Одна смена до начала следующего дня. Без автопродления.",
                  "   ·   One shift until the next day starts. No automatic renewal."),"staff");
            var job=Box(row,"shift-sheet staff-sheet");
            var pay=Box(row,"shift-sheet staff-sheet");
            void Line(VisualElement parent,string caption,string value,string id,string style="")
            {
                var line=Box(parent,"row between shift-line");
                Write(line,caption,18);
                Write(line,value,21,style,bold).name=id;
            }
            var roles=Box(job,"row between","staff-roles");
            void Role(bool coffee,string id,string caption)
            {
                var tab=AddButton(roles,id,caption,()=>
                {
                    if(roles.panel==null || coffee==barista || cancelStaffReview!=null || selectRole==null) return;
                    selectRole(coffee);
                    FocusControl(id);
                },selectRole!=null);
                tab.EnableInClassList("selected",coffee==barista);
            }
            Role(false,"staff-tech",T("Техник","Technician"));
            Role(true,"staff-barista",T("Бариста","Barista"));
            bool available=state.CanHireAttendant;
            int desk=0,standard=0,direct=0;
            if(barista)
            {
                wage=ClubState.BaristaWage;
                hired=state.BaristaHired;
                hire=hireBarista;
                available=state.CanHireBarista && hire!=null;
                Write(job,T("Готовит кофе за 4 с. Если цена выше бюджета гостя, делает разовую скидку.",
                    "Serves in 4 s. Discounts individual orders to fit the customer’s budget."),18,"staff-copy");
                Line(job,T("Продажи в окне за всё время","All-time window sales"),state.WindowSold.ToString(),"barista-window");
                Line(job,T("Порций в запасе","Servings in stock"),state.CoffeeStock.ToString(),"barista-stock",state.CoffeeStock==0?"attention":"");
                Line(job,T("Продажи бариста сегодня","Cups sold by barista today"),state.TodayBaristaSales.ToString(),"barista-sales");
                Line(job,T("Выручка бариста сегодня","Barista revenue today"),"$"+state.TodayBaristaRevenue,"barista-revenue");
                Spacer(job);
                status=!state.CoffeeInstalled?T("Установите кофемашину.","Install a coffee machine."):
                    state.WindowSold<ClubState.BaristaUnlock?
                        T($"Продайте кофе через окно: {state.WindowSold} из {ClubState.BaristaUnlock}.",
                          $"Sell coffee at the window: {state.WindowSold} of {ClubState.BaristaUnlock}."):
                    state.closed?T("Клуб закрыт.","Club closed."):
                    state.CoffeeStock==0?T("Пополните запас кофе.","Restock coffee."):
                    !hired?T("При найме окно откроется автоматически.","Hiring opens the window automatically."):
                    !state.WindowOpen?T("Окно закрыто. Откройте в разделе «Кофе».","Window closed. Reopen it in Coffee."):
                    state.WindowPending?T("Заказ принят. Бариста подаст кофе.","Order received. The barista will serve it."):
                    T("Бариста на смене. Окно открыто.","Barista on duty. Window open.");
                Write(job,status,19,"staff-status",bold).name="barista-status";
            }
            else
            {
                int ready=0,dirty=0;
                for(int i=0;i<state.stations.Count;i++)
                {
                    if(state.Available(i)) ready++;
                    if(state.stations[i].NeedsCleaning) dirty++;
                    if(state.IsBudgetRig(i)) desk=state.Rate(i);
                    else if(state.IsDirect(i) || state.stations[i].equipment==Equipment.Pending) direct=state.PremiumPrice;
                    else standard=state.Rate(i);
                }
                Write(job,T($"Чистит руль и кресло после каждых {Station.CleaningInterval} сеансов. Работает и после закрытия.",
                    $"Cleans each wheel and seat every {Station.CleaningInterval} sessions, even after closing."),18,"staff-copy");
                Line(job,T("Свободных мест","Stations ready"),ready.ToString(),"staff-ready");
                Line(job,T("Нужна уборка","Stations to clean"),dirty.ToString(),"staff-queue",dirty>0?"attention":"");
                Line(job,T("Гостей в очереди","Guests waiting"),waitingGuests.ToString(),"staff-waiting");
                Line(job,T("Уборок за смену","Cleanings by technician"),services.ToString(),"staff-services");
                Spacer(job);
                if(!hired)
                    status=dirty>0 && waitingGuests>0 && ready==0 && available?
                        T("Гость ждёт. Уберите место сами (E) или наймите техника.",
                          "A guest is waiting. Clean a station yourself (E) or hire a technician."):
                        dirty>0?T("Для ручной уборки нажмите E у места.","Press E at a station to clean it yourself."):
                        state.stations.Count>0?T("Сейчас уборка не нужна.","No cleaning needed right now."):"";
                Write(job,status,19,"staff-status",bold).name="staff-status";
            }

            Write(pay,T("Оплата смены","Shift pay"),23,"shift-caption",bold);
            Line(pay,hired?T("Выплачено","Paid"):T("При найме","Due on hire"),"$"+wage,"staff-wage");
            if(!hired)
            {
                int remaining=state.money-wage;
                Line(pay,remaining>=0?T("Останется на счёте","Balance after hire"):T("Не хватает","Short by"),
                    "$"+Math.Abs(remaining),"staff-after",remaining<0?"attention":"");
            }
            if(barista && hired)
            {
                string Amount(long cents) => cents%100==0 ? Signed(cents/100) :
                    (cents<0?"−$":"+$")+Math.Abs(cents)/100+T(",50",".50");
                long cost=state.BaristaCostCents;
                Line(pay,T("Стоимость порций","Supply cost"),Amount(-cost),"barista-cost");
                Line(pay,T("Итог с учётом зарплаты","Net after wages"),
                    Amount((state.TodayBaristaRevenue-wage)*100-cost),"barista-net");
                Write(pay,T("Только продажи бариста. Порций из оптовой партии   ",
                    "Barista sales only. Bulk servings used   ")+state.baristaBulkToday,18,"staff-copy");
            }
            else if(barista)
            {
                // Estimate over one complete cycle of window budgets, net of refills.
                int gross=0;
                for(int i=1;i<=3;i++)
                {
                    var offer=new WindowLedger{offers=i};
                    gross+=Math.Min(state.CoffeePrice,offer.Budget);
                }
                // Estimate in half-dollars. Beyond today's stock assume ordinary refills.
                int cups=1;
                while(2L*cups*(gross-9)+3L*Math.Min(cups,state.BulkRemaining)<6L*wage) cups++;
                Write(pay,T("Чтобы покрыть зарплату при цене $","To cover the wage at $")+state.CoffeePrice,18,"staff-estimate");
                Write(pay,T($"Около {cups} чашек",$"About {cups} cups"),21,"",bold).name="barista-coverage";
                Write(pay,state.BulkRemaining>0 ?
                    T("Опт $2,50 за чашку, затем $3. Скидки учтены.","Bulk $2.50 per cup, then $3. Includes discounts.") :
                    T($"С трёх чашек после расходов   ${gross-9}",$"Per three cups after supplies   ${gross-9}"),18,"staff-copy");
            }
            // Gross receipts at the next session's base rate, excluding optional sales.
            else if(state.stations.Count>0)
            {
                Write(pay,T("Сколько сеансов покроют зарплату","Sessions to cover the wage"),18,"staff-estimate");
                string coverage="";
                void Tier(string model,int price)
                {
                    if(price<=0) return;
                    int count=(wage+price-1)/price;
                    if(coverage.Length>0) coverage+="\n";
                    coverage+=$"{model}     {count} × ${price}  =  ${count*price}";
                }
                Tier("B1",desk);
                Tier("S1",standard);
                Tier("D1",direct);
                Write(pay,coverage,19,"",bold).name="staff-coverage";
            }
            string reason=hired?T("Смена оплачена.","Shift paid."):
                state.closed?T("Для найма откройте клуб.","Open the club to hire."):
                barista && (!state.CoffeeInstalled || state.WindowSold<ClubState.BaristaUnlock)?T("Найм пока недоступен.","Hiring not yet unlocked."):
                state.stations.Count==0?T("Сначала установите игровое место.","Install a station first."):
                state.money<wage?T("Недостаточно средств.","Insufficient funds."):"";
            Spacer(pay);
            var prompt=Write(pay,reason,18,"staff-copy",bold);
            prompt.name="hire-prompt";
            var actions=Box(pay,"row","hire-actions");
            string hireId=barista?"hire-barista":"hire-staff";
            string cancelId=barista?"cancel-barista":"cancel-hire";
            void OfferHire()
            {
                actions.Clear();
                prompt.text=available?T("Оплата сразу после подтверждения.","Charged on confirmation."):reason;
                roles.SetEnabled(true);
                AddButton(actions,hireId,hired?T("На смене","On duty"):T("Нанять на смену","Hire for shift"),
                    Review,available,true);
            }
            void Review()
            {
                if(!available || actions.panel==null || cancelStaffReview!=null) return;
                var back=taskbar.Q<Button>("back");
                string previous=back?.text;
                if(back!=null) back.text=T("Назад","Back");
                roles.SetEnabled(false);
                prompt.text=(barista?T("Нанять бариста и списать $","Hire the barista and pay $"):
                    T("Нанять техника и списать $","Hire the technician and pay $"))+wage+T(" сейчас?"," now?");
                actions.Clear();
                void Restore()
                {
                    if(back!=null) back.text=previous;
                    OfferHire();
                    FocusControl(hireId);
                }
                cancelStaffReview=Restore;
                AddButton(actions,barista?"confirm-barista":"confirm-hire",T("Оплатить $","Pay $")+wage,()=>
                {
                    if(cancelStaffReview!=Restore) return;
                    cancelStaffReview=null;
                    hire();
                },true,true);
                // A second click at the original position must never confirm a payment.
                AddButton(actions,cancelId,T("Отмена","Cancel"),cancel,true);
                FocusControl(cancelId);
            }
            OfferHire();
            if(available) FocusControl(hireId);
        }

        public bool CancelCoffeeReview()
        {
            if(cancelCoffeeReview==null) return false;
            var restore=cancelCoffeeReview;
            cancelCoffeeReview=null;
            restore();
            return true;
        }

        public void Coffee(string funds,bool installed,bool canOrder,int stock,int price,int sold,
            long revenue,long spent,string status,Action order,Action refund,Action<int> changePrice,
            Action<bool> setWindow=null,Action bulkOrder=null)
        {
            var state=game.Current;
            bool pending=refund!=null;
            bool bulkPending=pending && state.BulkCoffeePending;
            int cost=pending?state.CoffeeOrderCost:installed?36:240;
            bool bulkAvailable=installed && !pending && bulkOrder!=null && state.CanOrderBulkCoffee;
            bool available=canOrder && !pending && (!installed || stock<=12);
            var row=Catalogue(T("Кофе на стойке","Counter coffee"),funds,
                string.IsNullOrWhiteSpace(status)?(installed?
                    T("Кофемашина установлена на стойке.","The coffee machine is at reception."):
                    canOrder?T("Кофемашина доступна для заказа.","The coffee machine is available to order."):
                    T("Для установки нужен хотя бы один кокпит.","Install at least one rig before ordering.")):status,"coffee");
            var supply=Box(row,"coffee-sheet","coffee-supply");
            var sales=Box(row,"coffee-sheet");
            void Line(VisualElement owner,string id,string title,string value,bool total=false)
            {
                var line=Box(owner,"row between coffee-line");
                Write(line,title,18,"",total?bold:regular);
                Write(line,value,total?22:19,total && revenue>=spent?"positive":"",bold).name=id;
            }
            Write(supply,installed?T("Запас кофе","Coffee stock"):T("Кофемашина","Coffee machine"),22,"shift-caption",bold);
            Line(supply,"coffee-stock",T("Осталось порций","Servings left"),stock+" / 24");
            var gauge=Box(supply,"","coffee-gauge");
            Box(gauge).style.width=Length.Percent(Mathf.Clamp(stock,0,24)*100f/24);
            Line(supply,"coffee-cost",bulkPending?T("Заказ · 24 порции","On order · 24 servings"):installed?T("12 порций по $3","12 servings at $3"):
                T("Машина и 12 порций","Machine and 12 servings"),"$"+cost);
            Write(supply,bulkPending?T("Экономия $12 на двух упаковках.","Saved $12 on two packs."):
                installed && !pending && bulkOrder!=null?
                (stock>12?T("12 порций при остатке до 12 · опт при нуле","12-pack at 12 or fewer · bulk at zero"):
                T("Опт при нулевом остатке · экономия $12","Bulk only when empty · save $12")):
                installed?T("Пополнение при остатке до 12 порций.","Reorder at 12 servings or fewer."):
                T("Далее $36 за 12 порций.","Refills cost $36 for 12 servings."),17,"coffee-note");
            bool open=state.WindowOpen, waiting=state.WindowPending;
            var window=Box(supply,"","window-service");
            var windowRow=Box(window,"row between");
            Write(windowRow,state.BaristaHired?T("Бариста на смене","Barista on duty"):T("Кофе с собой","Takeaway window"),20,"",bold);
            string toggleText=waiting ? T("Закрыть и отменить","Close and cancel") :
                open ? T("Закрыть окно","Close window") : T("Открыть окно","Open window");
            bool canToggle=setWindow!=null && (open || (installed && !state.closed));
            var toggle=AddButton(windowRow,"window-toggle",toggleText,()=>
            {
                if(!canToggle || window.panel==null || cancelCoffeeReview!=null || open!=state.WindowOpen) return;
                setWindow(!open);
                FocusControl("window-toggle");
            },canToggle);
            string windowStatus;
            if(!installed) windowStatus=T("Сначала установите кофемашину.","Install the coffee machine first.");
            else if(state.closed) windowStatus=T("Доступно в следующую смену.","Available next shift.");
            else if(waiting && state.BaristaHired)
            {
                int offer=Math.Min(price,state.WindowBudget);
                windowStatus=T("Бариста подаст кофе за $","Barista will serve for $")+offer+"\n"+
                    T("Можно вернуться в зал.","You can return to the floor.");
            }
            else if(waiting)
            {
                windowStatus=T("Бюджет $","Budget $")+state.WindowBudget+
                    (stock==1 ? T("   ·   Последняя порция отложена","   ·   Last cup reserved") : "")+"\n"+
                    (price>state.WindowBudget ? T("У окна F — разовая скидка, Q — отказ.","At window F discounts one cup, Q declines.") :
                    T("Выдать за $","Serve for $")+price+T(" у окна справа от двери (E)."," at the window right of the door (E)."));
            }
            else if(stock==0) windowStatus=T("Нет порций. Пополните запас для выдачи.","Out of coffee. Restock to serve walk-ups.");
            else if(state.BaristaHired)
                windowStatus=open?T("Окно открыто. Бариста выдаст кофе через 4 с.\nПри необходимости сделает скидку.",
                    "Window open. Barista serves after 4 s.\nDiscounts the cup if needed."):
                    T("Откройте окно для работы бариста.","Reopen the window for the barista.");
            else windowStatus=T("До одной заявки за заезд. Выдача у окна (E).\n","Up to one order per ride. Serve at window (E).\n")+
                (state.WindowSold<ClubState.BaristaUnlock?
                    T($"Продажи для найма бариста: {state.WindowSold} из {ClubState.BaristaUnlock}.",
                      $"Sales to unlock barista: {state.WindowSold} of {ClubState.BaristaUnlock}."):
                    T("Найм бариста в разделе «Персонал».","Hire a barista in Staff."));
            Write(window,windowStatus,17,waiting && !state.BaristaHired && price>state.WindowBudget?"window-warning":"").name="window-status";
            Spacer(supply);
            // Break-even must cover whole future cases and count paid stock only once.
            long deficit=spent-revenue+(!installed && !pending ? 240 : 0);
            int servings=stock+(bulkPending ? 24 : !installed || pending ? 12 : 0);
            long afterStock=Math.Max(0,deficit-(long)price*servings);
            int caseMargin=12*price-36;
            long refills=(afterStock+caseMargin-1)/caseMargin;
            long cups=(deficit+refills*36+price-1)/price;
            string forecast=deficit<=0?T("Кофемашина окупилась","Machine paid off"):
                T("Чашек до окупаемости без скидок и зарплат   ","Break-even cups excl. discounts and wages   ")+cups;
            var question=Write(supply,forecast,18,"",bold);
            question.name="coffee-projection";
            string prediction=question.text;
            Spacer(supply);
            var actions=Box(supply,"row","coffee-actions");

            Write(sales,T("Цена за чашку","Price per cup"),22,"shift-caption",bold);
            var rates=Box(sales,"row between price-row","coffee-rates");
            foreach(var (amount,interested) in new[]{(8,6),(12,4),(16,2)})
            {
                var choice=Box(rates,"middle");
                var button=AddButton(choice,"coffee-"+amount,"$"+amount,()=>
                {
                    if(rates.panel==null || cancelCoffeeReview!=null || amount==price) return;
                    changePrice(amount);
                    if(rates.panel!=null)
                    {
                        price=amount;
                        foreach(var option in rates.Children())
                        {
                            var key=option.Q<Button>();
                            key.EnableInClassList("selected",key.name=="coffee-"+price);
                        }
                    }
                    FocusControl("coffee-"+amount);
                },installed);
                button.EnableInClassList("selected",price==amount);
                Mark(button,"check",17,Color.white).AddToClassList("tick");
                Write(choice,interested+T(" из 6 гостей"," of 6 guests"),16,"coffee-count");
            }
            Write(sales,T("Водители сначала оплачивают заезд и T1. В окне возможна разовая скидка.",
                "Drivers pay for the ride and T1 first. Walk-ups can get a one-off discount."),17,"coffee-note");
            Line(sales,"coffee-sold",T("Продано чашек","Cups sold"),sold.ToString());
            Line(sales,"coffee-revenue",T("Выручка","Revenue"),"$"+revenue);
            Line(sales,"window-sales",T("В том числе через окно","Window sales included"),state.WindowSold+"   ·   $"+state.WindowRevenue);
            Line(sales,"coffee-spent",T("Машина и закупки","Machine and supplies"),"$"+spent);
            Line(sales,"coffee-net",T("До зарплат","Before wages"),
                (revenue<spent?"−$":revenue>spent?"+$":"$")+Math.Abs(revenue-spent),true);

            void Offer()
            {
                actions.Clear();
                question.text=prediction;
                if(pending) AddButton(actions,"coffee-refund",T("Вернуть $","Refund $")+cost,refund,true);
                else
                {
                    AddButton(actions,"coffee-order",(installed?T("12 порций   $","12 servings   $"):T("Заказать   $","Order   $"))+cost,
                        ()=>Review(false),available,true);
                    if(installed && bulkOrder!=null)
                        AddButton(actions,"coffee-bulk",T("24 оптом   $60","Bulk 24   $60"),()=>Review(true),bulkAvailable);
                }
            }
            void Review(bool bulk)
            {
                if(!(bulk?bulkAvailable:available) || actions.panel==null || cancelCoffeeReview!=null) return;
                int due=bulk?60:cost;
                var back=taskbar.Q<Button>("back");
                string previous=back?.text;
                if(back!=null) back.text=T("Назад","Back");
                rates.SetEnabled(false);
                toggle.SetEnabled(false);
                actions.Clear();
                question.text=(installed?(bulk?T("24 порции · ","24 servings · "):T("12 порций · ","12 servings · ")):"")+
                    T("Останется $","Balance after payment   $")+(game.Current.money-due);
                void Restore()
                {
                    if(back!=null) back.text=previous;
                    rates.SetEnabled(true);
                    toggle.SetEnabled(canToggle);
                    Offer();
                    FocusControl(bulk?"coffee-bulk":"coffee-order");
                }
                cancelCoffeeReview=Restore;
                AddButton(actions,"coffee-pay",T("Оплатить   $","Pay   $")+due,()=>
                {
                    if(cancelCoffeeReview!=Restore) return;
                    cancelCoffeeReview=null;
                    if(bulk) bulkOrder(); else order();
                },true,true);
                AddButton(actions,"coffee-cancel",T("Отмена","Cancel"),()=>CancelCoffeeReview(),true);
                FocusControl("coffee-cancel");
            }
            Offer();
            if(available) FocusControl("coffee-order");
            else if(installed) FocusControl("coffee-"+price);
        }

        // The first batch is part of the machine purchase. Only later refills
        // are operating costs, including refunds of orders from previous days.
        static long Refills(long spent)=>Math.Max(0L,spent-default(CoffeeLedger).OrderCost);
        static string Signed(long n)=>(n<0?"−$":n>0?"+$":"$")+Math.Abs(n);
        string OperatingTitle=>T("Операционный результат","Operating result");
        string OperatingDetail=>T("Выручка минус зарплата и пополнения кофе","Revenue less wages and coffee refills");

        public void Shift(VisualElement row,ClubState state,bool closing,Action toggle,
            long? standardRevenue=null,long? directRevenue=null,int wages=0,int expansionCost=0,long telemetryRevenue=0,
            long coffeeRevenue=0,long coffeeSpent=0)
        {
            var ledger=Box(row,"shift-sheet");
            if(wages>0 || expansionCost>0) ledger.AddToClassList(wages>0 && expansionCost>0?"six-lines":"five-lines");
            if(coffeeRevenue>0 || coffeeSpent!=0) ledger.AddToClassList("coffee-ledger");
            void Line(string id,string caption,string value,bool strong=false)
            {
                var line=Box(ledger,"row between shift-line");
                Write(line,caption,18,"",strong?bold:regular);
                Write(line,value,strong?22:19,"",bold).name=id;
            }
            Write(ledger,T("Движение средств","Cash flow"),21,"shift-caption",bold);
            Line("day-start",T("На начало дня","Opening funds"),"$"+(state.money-state.TodayNet));
            Line("day-sales",T("Выручка","Revenue"),Signed(state.TodayRevenue));
            if(coffeeRevenue>0) Line("day-coffee-sales",T("    Из неё кофе","    Coffee included"),Signed(coffeeRevenue));
            Line("day-cost",T("Оборудование","Equipment"),Signed(-state.TodayCost));
            if(coffeeSpent!=0) Line("day-coffee-spent",coffeeSpent<0?
                T("Возврат за кофе","Coffee refund"):T("Закупки кофе","Coffee purchases"),Signed(-coffeeSpent));
            if(wages>0) Line("day-wages",T("Зарплата","Wages"),Signed(-wages));
            if(expansionCost>0) Line("day-expansion",T("Правое крыло","Right wing"),Signed(-expansionCost));
            Line("day-net",T("Изменение баланса","Net cash flow"),Signed(state.TodayNet),true);
            Spacer(ledger);
            var total=Box(ledger,"shift-total");
            Write(total,T("На счёте","Available funds"),18,"",bold);
            Write(total,"$"+state.money,31,"positive",bold).name="day-end";

            var visitors=Box(row,"shift-sheet","shift-receipts");
            var head=Box(visitors,"row between");
            Write(head,T("Оплаченные сеансы","Paid sessions"),21,"shift-caption",bold);
            Write(head,state.TodaySessions.ToString(),22,"",bold).name="day-sessions";
            void Tier(string label,int count,long revenue)
            {
                var caption=Box(visitors,"row between tier-caption");
                Write(caption,label,19,"",bold).style.width=75;
                Write(caption,T("Сеансов   ","Sessions   ")+count,18,"sub");
                Spacer(caption);
                Write(caption,"$"+revenue,19,"",bold).name="day-"+label.ToLowerInvariant();
            }
            int basicCount=state.TodaySessions-state.TodayDirect-state.TodayBudgetVisits;
            if(state.TodayBudgetVisits>0)
            {
                visitors.AddToClassList("with-telemetry");
                Tier("B1",state.TodayBudgetVisits,state.TodayBudgetRevenue);
            }
            Tier("S1",basicCount,standardRevenue??(long)basicCount*ClubState.Fee);
            Tier("D1",state.TodayDirect,directRevenue??(long)state.TodayDirect*ClubState.DirectFee);
            if(telemetryRevenue>0)
            {
                visitors.AddToClassList("with-telemetry");
                var extra=Box(visitors,"row between tier-caption");
                Write(extra,T("Доплаты за T1","T1 surcharges"),18);
                Write(extra,"$"+telemetryRevenue,19,"",bold).name="day-telemetry";
            }
            void Count(string id,string text,long value)
            {
                var caption=Box(visitors,"row between shift-count");
                Write(caption,text,17);
                Write(caption,value.ToString(),18,"",bold).name=id;
            }
            if(state.MatchedTakings>0)
            {
                visitors.AddToClassList("with-telemetry");
                if(state.TodayBudgetVisits>0 || telemetryRevenue>0)
                    visitors.AddToClassList("with-extras");
                var deals=Box(visitors,"row between shift-count");
                Write(deals,T("Из них по разовой цене","Included at one-off rates"),17);
                Write(deals,(state.matchedStandard+state.matchedDirect)+"   ·   $"+state.MatchedTakings,
                    18,"",bold).name="day-matched";
            }
            Count("day-active",T("Идёт сеансов","Active sessions"),state.visits.Count);
            Count("day-lost",T("Ушли без сеанса","Guests lost"),state.TodayLost);
            long refillCost=Refills(state.CoffeeSpent)-Refills(state.CoffeeSpent-state.TodayCoffeeSpent);
            long operating=state.TodayRevenue-state.TodayWages-refillCost;
            var result=Box(visitors,"row between","shift-result");
            Write(result,OperatingTitle,18,"",bold);
            Write(result,Signed(operating),20,operating>0?"positive":"",bold).name="day-operating";
            Write(visitors,OperatingDetail,16,"sub");
            Spacer(visitors);
            string id=state.closed?"open-day":"close-day";
            string action=state.closed?T("Начать новый день","Start next day"):T("Закрыть клуб","Close club");
            AddButton(visitors,id,action,toggle,!closing,true,id);
        }

        public void LedgerRow(string id,string title,string detail,string amount,bool highlight=false)
        {
            var row=Box(workspace,"row entry");
            // The section title and the empty spread precede all ledger rows.
            int entries=workspace.childCount-2;
            if(entries==9) workspace.AddToClassList("compact-ledger");
            if(entries==11) workspace.AddToClassList("full-ledger");
            if(entries==12) workspace.AddToClassList("long-ledger");
            if(entries==14) workspace.AddToClassList("max-ledger");
            // With every revenue stream unlocked, B1 adds a fifteenth row.
            if(entries==15)
                foreach(var line in workspace.Children())
                    if(line.ClassListContains("entry")) line.style.height=27;
            if(id=="available" || id=="total") row.AddToClassList("subtotal");
            Write(row,title,18,"",bold).style.width=270;
            Write(row,detail,17,"muted");
            Spacer(row);
            Write(row,amount,20,highlight?"positive":"",bold).name=id;
            if(id=="total")
            {
                var state=game.Current;
                long operating=state.Revenue-state.TotalWages-Refills(state.CoffeeSpent);
                LedgerRow("operating",OperatingTitle,OperatingDetail,Signed(operating),operating>0);
            }
        }

        internal static string RequestText(GuestRequest request,bool english)
        {
            if(request.needsDirect) return english ? "Training · D1 only" : "Тренировка · только D1";
            if(request.budget==ClubState.Fee)
                return (english ? "Budget · up to $" : "Бюджет до $")+request.budget;
            return request.preference==ClubState.DirectFee ?
                (english ? "Enthusiast · prefers D1" : "Энтузиаст · предпочитает D1") :
                (english ? "Casual · prefers S1" : "Новичок · предпочитает S1");
        }

        public void ServiceMarker(int number,Vector3 uv)
        {
            if(markedRig!=number)
            {
                markedRig=number;
                serviceMarker.style.display=number==0?DisplayStyle.None:DisplayStyle.Flex;
                if(number>0) serviceMarker.text=number+T("  Уборка","  Clean");
            }
            if(number==0) return;
            serviceMarker.style.left=Length.Percent(100*uv.x);
            serviceMarker.style.top=Length.Percent(100*(1-uv.y));
        }

        public void Wiping(float fraction)
        {
            cleaning.style.display=fraction<0?DisplayStyle.None:DisplayStyle.Flex;
            if(fraction<0) return;
            wipeStage.text=fraction<.45f?T("Протираем руль","Wiping wheel"):T("Чистим кресло","Cleaning seat");
            progress.style.width=Length.Percent(Mathf.Clamp01(fraction)*100);
        }

        public void Status(string balance,int number,bool closed,string capacity,string task,string hint,string request,bool fitting=false)
        {
            if(!closed && game.Current.stations.Count==0 && game.Current.CanOrder)
            {
                task=game.Current.CanOrderBudgetRig ?
                    T("ПК у стойки   ·   Стол B1 $1200 или кокпит S1 $2000","At the front desk   ·   B1 desk $1200 or S1 cockpit $2000") :
                    T(FirstOrderRu,FirstOrderEn);
                // Before the first order the PC is the only usable target.
                if(hint.StartsWith("E    ",StringComparison.Ordinal))
                    hint=T("E    Открыть каталог","E    Open catalogue");
            }
            if(guest.text!=request)
            {
                guest.text=request;
                guest.style.display=request.Length>0?DisplayStyle.Flex:DisplayStyle.None;
            }
            cash.text=balance;
            occupancy.text=capacity;
            objective.text=task;
            objective.style.display=task.Length>0?DisplayStyle.Flex:DisplayStyle.None;
            objective.parent.style.display=task.Length+request.Length>0?DisplayStyle.Flex:DisplayStyle.None;
            seats.style.display=capacity=="0/0"?DisplayStyle.None:DisplayStyle.Flex;
            day.text=T("День ","Day ")+number+(closed?T("   Закрыто","   Closed"):"");
            help.EnableInClassList("context",fitting || hint.StartsWith("E    ",StringComparison.Ordinal));
            if (lastHint==hint)return;
            lastHint=hint;
            help.Clear();
            help.style.display=hint.Length>0?DisplayStyle.Flex:DisplayStyle.None;
            foreach(var binding in hint.Split(new[]{"      "},StringSplitOptions.RemoveEmptyEntries))
            {
                int split=binding.IndexOf("    ",StringComparison.Ordinal);
                if(split>0 && split<=4)
                {
                    Write(help,binding.Substring(0,split),15,"key",bold);
                    Write(help,binding.Substring(split+4),16,"",bold);
                }
                else Write(help,binding,16,"",bold).style.marginLeft=10;
            }
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(fade);
            UnityEngine.Object.Destroy(settings);
        }
    }
}
