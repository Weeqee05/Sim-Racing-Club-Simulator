using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Club
{
    public sealed class ClubView
    {
        readonly VisualElement root,hud,menu,help,shade;
        readonly PanelSettings settings;
        readonly Texture2D fade;
        readonly Label cash,occupancy,objective,note,goal,guest;
        readonly Font display=Resources.Load<Font>("Desk/RussoOne-Regular");
        readonly Font regular=Resources.Load<Font>("Desk/PT_Sans-Web-Regular");
        readonly Font bold=Resources.Load<Font>("Desk/PT_Sans-Web-Bold");
        static readonly Color Orange=new Color32(255,100,55,255);
        static readonly Color Navy=new Color32(16,24,33,255);
        string lastHint;
        VisualElement rail,workspace,front;
        Button first;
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
            hud=Box(root,"layer middle");
            var account=Box(hud,"row glass","account");
            Mark(account,"seat",21,Color.white).style.marginRight=7;
            occupancy=Write(account,"",16,"",bold);
            occupancy.name="occupancy";
            var divider=Box(account);
            divider.style.width=1;
            divider.style.height=21;
            divider.style.backgroundColor=(Color)new Color32(83,106,120,255);
            divider.style.marginLeft=divider.style.marginRight=15;
            Mark(account,"funds",20,new Color32(141,230,191,255)).style.marginRight=7;
            cash=Write(account,"",21,"positive",display);
            cash.name="balance";
            var mission=Box(hud,"glass","objective");
            var head=Box(mission,"row");
            Mark(head,"goal",15,Orange).style.marginRight=5;
            goal=Write(head,"",13,"accent",bold);
            goal.style.letterSpacing=1;
            objective=Write(mission,"",17,"",bold);
            objective.name="session-lines";
            objective.style.marginTop=2;
            guest=Write(mission,"",16,"accent",bold);
            guest.name="guest-request";
            guest.style.marginTop=4;
            guest.style.display=DisplayStyle.None;
            help=Box(hud,"row glass","keys");
            Box(hud,"","reticle");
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

        public void Message(string value)
        {
            note.text=value;
            note.style.display=value.Length==0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        void Reset(bool play=false,bool side=false)
        {
            first=null;
            rail=workspace=front=null;
            Message("");
            menu.Clear();
            hud.style.display=play?DisplayStyle.Flex:DisplayStyle.None;
            shade.style.display=menu.style.display=play?DisplayStyle.None:DisplayStyle.Flex;
            shade.style.backgroundImage=side?new StyleBackground(fade):new StyleBackground(StyleKeyword.None);
            shade.style.backgroundColor=side?Color.clear:(Color)new Color32(3,9,15,182);
        }

        public void Localize(bool en)
        {
            english=en;
            lastHint=null;
            goal.text=T("ЗАДАЧА","OBJECTIVE");
        }

        public void Screen(string title,string detail)
        {
            Reset(title==null,true);
            if(title==null)return;
            front=Box(menu,"","front");
            if(title=="Sim Racing Club Simulator")
            {
                Mark(front,"brand",55,Color.white);
                var word=Write(front,"SIM RACING",58,"word",display);
                word.style.height=66;
                var club=Write(front,"CLUB",85,"accent",display);
                club.style.height=83;
                club.style.letterSpacing=-2;
                var sub=Write(front,"SIMULATOR",21,"",display);
                sub.style.letterSpacing=7;
                sub.style.marginBottom=38;
            }
            else
            {
                var brand=Box(front,"row");
                Mark(brand,"brand",32,Color.white).style.marginRight=9;
                Write(brand,"SIM CLUB",17,"",display);
                Write(front,title,37,"",display).style.marginTop=12;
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
                var symbol=Mark(b,icon,20,!enabled?new Color32(134,151,164,255):hot?Navy:Color.white);
                symbol.style.position=Position.Absolute;
                symbol.style.left=parent==front?17:9;
                symbol.style.top=parent==front?14:12;
            }
            parent.Add(b);
            b.SetEnabled(enabled);
            if(enabled && first==null)
            {
                first=b;
                b.schedule.Execute(()=>{if(first==b && b.panel!=null)b.Focus();});
            }
            return b;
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
                if(id=="back")Spacer(rail);
                var action=AddButton(rail,id,text,callback,available,false,id);
                if(id=="back")Shortcut(action);
                if(id=="return")action.AddToClassList("danger");
                return;
            }
            AddButton(front,id,text,callback,available,id=="resume"||id=="keep"||id=="new"||id=="cancel",id);
        }

        static void Spacer(VisualElement parent)=>Box(parent).style.flexGrow=1;

        public VisualElement Catalogue(string title,string funds,string summary,string section)
        {
            Reset();
            var desk=Box(menu,"","computer");
            var bar=Box(desk,"row","bar");
            Mark(bar,"brand",35,Color.white).style.marginRight=9;
            Write(bar,"SIM CLUB",21,"",display);
            Spacer(bar);
            Mark(bar,"funds",21,new Color32(141,230,191,255)).style.marginRight=9;
            Write(bar,funds,23,"positive",display);
            var body=Box(desk,"row");
            body.style.flexGrow=1;
            rail=Box(body,"","rail");
            Write(rail,T("УПРАВЛЕНИЕ","MANAGEMENT"),13,"muted",bold).style.marginLeft=14;
            var tab=Box(rail,"row current");
            var icon=Mark(tab,section,20,Orange);
            icon.style.position=Position.Absolute;
            icon.style.left=9;
            Write(tab,section=="day"?T("Смена","Shift"):section=="floor"?T("План зала","Floor plan"):section=="seat"?T("Оборудование","Equipment"):section=="parts"?T("Сборка","Assembly"):T("Отчёт клуба","Club report"),16,"",bold);
            workspace=Box(body,"","workspace");
            workspace.style.width=833;
            Write(workspace,title,26,"",display);
            Write(workspace,summary,16,"summary");
            return Box(workspace,"row between");
        }

        public void Offer(VisualElement row,string model,string title,string detail,string rate,
            string balance,string id,string caption,Action callback,bool available,int price,int shot,
            Action<string,string,string,int,Action,int> review=null,bool paid=false)
        {
            var card=Box(row,"card");
            var picture=Box(card);
            picture.style.width=390;
            picture.style.height=195;
            picture.style.backgroundColor=(Color)new Color32(222,229,232,255);
            var image=new Image {image=Resources.Load<Texture2D>("Desk/"+model+shot),scaleMode=ScaleMode.ScaleToFit};
            image.style.height=195;
            image.style.width=390;
            picture.Add(image);
            var tag=Write(picture,model,19,"",display);
            tag.style.position=Position.Absolute;
            tag.style.left=13;
            tag.style.top=10;
            var text=Box(card);
            text.style.paddingLeft=text.style.paddingRight=16;
            text.style.paddingTop=10;
            var line=Box(text,"row between");
            Write(line,title,20,"",bold);
            Write(line,"$"+price,22,"",display).name=id+"-price";
            Write(text,detail,16,"spec");
            Write(text,rate,18,"rate",bold).style.marginTop=6;
            var status=Write(text,balance,16,available?"status":paid?"shipment":"issue",paid?bold:regular);
            status.name=id+"-status";
            status.style.height=29;
            AddButton(text,id,caption,review==null ? callback :
                ()=>review(model,title,detail,price,callback,shot),available,true);
        }

        public void Basket(string model,string title,string detail,int price,int balance,int shot,Action accept,Action cancel)
        {
            Reset();
            var bill=Box(menu,"","bill");
            var heading=Box(bill,"row");
            Mark(heading,"cart",26,Orange).style.marginRight=10;
            Write(heading,T("Корзина","Cart"),28,"",display);
            Spacer(heading);
            Write(heading,T("1 позиция","1 item"),16,"muted");
            var item=Box(bill,"row between","checkout-item");
            var image=new Image {image=Resources.Load<Texture2D>("Desk/"+model+shot),scaleMode=ScaleMode.ScaleToFit,name="product"};
            item.Add(image);
            var copy=Box(item);
            copy.style.width=424;
            var line=Box(copy,"row between");
            Write(line,model+"   /   "+title,22,"",bold);
            Write(line,"$"+price,22,"",display);
            Write(copy,detail,17,"sub");
            var after=Box(bill,"row between");
            Write(after,T("Останется на счёте","Remaining funds"),18,"muted");
            Write(after,"$"+(balance-price),20,"total",display).name="projected";
            var actions=Box(bill,"row between");
            actions.style.marginTop=28;
            Shortcut(AddButton(actions,"edit",T("Назад","Back"),cancel,true));
            AddButton(actions,"pay",T("Оплатить   $","Pay   $")+price,accept,true,true);
        }

        public void FloorPlan(string funds,ClubState state,int selected,Action<int> pick,Action review)
        {
            var row=Catalogue(T("План зала","Floor plan"),funds,
                T("Выберите место для проверки или улучшения.","Select a rig to check its status or upgrade it."),"floor");
            var site=Box(row,"middle","site");
            Write(site,"SIM CLUB",14,"muted",display);
            // One quarter metre in the placement grid equals 24 panel points.
            var map=Box(site,"","layout");
            map.generateVisualContent+=ctx=>
            {
                var pen=ctx.painter2D;
                pen.lineWidth=1;
                pen.strokeColor=new Color32(63,80,95,255);
                pen.BeginPath();
                for(int x=0;x<=18;x+=2)
                {
                    pen.MoveTo(new Vector2(24*x,0));
                    pen.LineTo(new Vector2(24*x,336));
                }
                for(int y=0;y<=14;y+=2)
                {
                    pen.MoveTo(new Vector2(0,24*y));
                    pen.LineTo(new Vector2(432,24*y));
                }
                pen.Stroke();
            };
            Write(site,T("ВХОД","ENTRANCE"),13,"muted",bold);
            for(int i=0;i<state.stations.Count;i++)
            {
                int index=i;
                var station=state.stations[i];
                var pin=AddButton(map,"rig-"+i,(i+1)+"  /  "+
                    (station.equipment==Equipment.DirectDrive?"D1":"S1"),()=>pick(index),true);
                pin.AddToClassList("pin");
                if(state.IsBusy(i) || station.NeedsCleaning)
                {
                    var marker=Write(pin,station.NeedsCleaning?T("УБОРКА","CLEAN"):T("ЗАНЯТО","BUSY"),12,"occupied",bold);
                    marker.style.top=station.turns%2==0?109:59;
                }
                if(selected==i)
                {
                    pin.AddToClassList("chosen");
                    first=pin;
                    pin.schedule.Execute(()=>{if(first==pin && pin.panel!=null)pin.Focus();});
                }
                pin.style.left=24*(station.x+3-station.HalfWidth)+3;
                pin.style.top=24*(8-station.z-station.HalfDepth)+3;
                pin.style.width=48*station.HalfWidth-6;
                pin.style.height=48*station.HalfDepth-6;
                var panel=Box(pin,"monitor");
                panel.pickingMode=PickingMode.Ignore;
                bool horizontal=station.turns%2==0;
                panel.style.width=horizontal?58:5;
                panel.style.height=horizontal?5:58;
                panel.style.left=station.turns==1?174:station.turns==3?7:16;
                panel.style.top=station.turns==0?7:station.turns==2?174:16;
            }
            var card=Box(row,"","inspection");
            var rig=state.stations[selected];
            bool busy=state.IsBusy(selected);
            bool pending=rig.equipment==Equipment.Pending;
            bool premium=rig.equipment==Equipment.DirectDrive;
            Write(card,T("Место ","Rig ")+(selected+1),24,"",display).name="station-number";
            var still=new Image{image=Resources.Load<Texture2D>(premium?"Desk/D10":"Desk/S10"),scaleMode=ScaleMode.ScaleToFit};
            still.style.width=276;
            still.style.height=129;
            still.style.marginTop=6;
            still.style.marginBottom=8;
            card.Add(still);
            var header=Box(card,"row between");
            Write(header,premium?"D1":"S1",20,"",display);
            Write(header,busy?T("Занято","Occupied"):rig.NeedsCleaning?T("Нужна уборка","Needs cleaning"):T("Свободно","Available"),17,"",bold);
            Write(card,"$"+state.Rate(selected)+T(" за сеанс"," per session"),18,"",bold).name="active-fee";
            int cost=ClubState.UpgradePrice;
            if(!premium&&!pending)
            {
                int gain=ClubState.DirectFee-ClubState.Fee;
                Write(card,"D1   +$"+gain+T(" за сеанс"," per session"),17,"gain",bold).name="uplift";
            }
            Spacer(card);
            var info=pending?T("Оплачено. Установка D1 после сеанса.","Paid. Fitting D1 after this session."):
                premium?T("Установлен прямой привод.","Direct drive fitted."):
                state.money<cost?T("Для улучшения не хватает $","Upgrade shortfall   $")+(cost-state.money):
                busy?T("Замена после сеанса. Текущая цена сохранится.","Fitting after this session. Current fee unchanged."):
                T("Установка сразу после оплаты.","Ready to fit after payment.");
            Write(card,info,16,"explanation");
            AddButton(card,"fit",pending?T("Оплачено","Paid"):premium?T("Установлено","Installed"):
                T("Улучшить до D1   $","Upgrade to D1   $")+cost,review,!pending&&!premium&&state.money>=cost,true);
        }

        public void Shift(VisualElement row,ClubState state,bool closing,Action toggle)
        {
            var ledger=Box(row,"shift-sheet");
            string Signed(long n)=>(n<0?"−$":n>0?"+$":"$")+Math.Abs(n);
            void Line(string id,string caption,string value,bool strong=false)
            {
                var line=Box(ledger,"row between shift-line");
                Write(line,caption,18,"",strong?bold:regular);
                Write(line,value,strong?22:19,"",display).name=id;
            }
            Write(ledger,T("ДВИЖЕНИЕ СРЕДСТВ","CASH FLOW"),14,"shift-caption",bold);
            Line("day-start",T("На начало дня","Opening funds"),"$"+(state.money-state.TodayNet));
            Line("day-sales",T("Выручка","Revenue"),Signed(state.TodayRevenue));
            Line("day-cost",T("Оборудование","Equipment"),Signed(-state.TodayCost));
            Line("day-net",T("Изменение баланса","Net cash flow"),Signed(state.TodayNet),true);
            Spacer(ledger);
            var total=Box(ledger,"shift-total");
            Write(total,T("На счёте","Available funds"),18,"",bold);
            Write(total,"$"+state.money,31,"positive",display).name="day-end";

            var visitors=Box(row,"shift-sheet");
            var head=Box(visitors,"row between");
            Write(head,T("ОПЛАЧЕНО СЕАНСОВ","PAID SESSIONS"),14,"shift-caption",bold);
            Write(head,state.TodaySessions.ToString(),22,"",display).name="day-sessions";
            void Tier(string label,int count,int rate,string tint)
            {
                var caption=Box(visitors,"row between tier-caption");
                Write(caption,label+"     × "+count,18,"",bold);
                Write(caption,"$"+(long)count*rate,18,"",display);
                var bar=Box(visitors,"tier-bar");
                var amount=Box(bar,tint);
                amount.style.width=Length.Percent(100f*count/Math.Max(state.TodaySessions,1));
                amount.style.height=8;
            }
            Tier("S1",state.TodaySessions-state.TodayDirect,ClubState.Fee,"standard-share");
            Tier("D1",state.TodayDirect,ClubState.DirectFee,"direct-share");
            void Count(string id,string text,long value)
            {
                var caption=Box(visitors,"row between shift-count");
                Write(caption,text,17);
                Write(caption,value.ToString(),18,"",bold).name=id;
            }
            Count("day-active",T("Идёт сеансов","Active sessions"),state.visits.Count);
            Count("day-lost",T("Ушли без сеанса","Guests lost"),state.TodayLost);
            Spacer(visitors);
            string id=state.closed?"open-day":"close-day";
            string action=state.closed?T("Начать новый день","Start next day"):T("Закрыть клуб","Close club");
            AddButton(visitors,id,action,toggle,!closing,state.closed,id);
        }

        public void LedgerRow(string id,string title,string detail,string amount,bool highlight=false)
        {
            var row=Box(workspace,"row entry");
            Write(row,title,18,"",bold).style.width=270;
            Write(row,detail,16,"muted");
            Spacer(row);
            Write(row,amount,20,highlight?"positive":"",display).name=id;
        }

        public void ShopFooter(string report,string close,Action show,Action back)
        {
            Action("report",report,show);
            Action("back",close,back);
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

        public void Status(string balance,string capacity,string task,string hint,string request)
        {
            if(guest.text!=request)
            {
                guest.text=request;
                guest.style.display=request.Length>0?DisplayStyle.Flex:DisplayStyle.None;
            }
            cash.text=balance;
            occupancy.text=capacity;
            objective.text=task;
            goal.text=task.StartsWith(T("Место ","Rig "),StringComparison.Ordinal) ?
                (task.Contains("\n")?T("СЕАНСЫ","SESSIONS"):T("СЕАНС","SESSION")) :
                request.StartsWith(T("Нужна уборка","Cleaning due"),StringComparison.Ordinal) ? T("ОБСЛУЖИВАНИЕ","MAINTENANCE") :
                request.Length>0 ? T("РЕСЕПШЕН","RECEPTION") : T("ЗАДАЧА","OBJECTIVE");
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
