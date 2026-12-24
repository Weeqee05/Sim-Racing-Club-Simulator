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
        readonly Label cash,occupancy,objective,note,goal;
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
                    case "goal": Path(false,5,21,5,4,20,4,17,9,20,14,5,14);break;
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
            objective.style.marginTop=2;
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

        public void Action(string id,string text,Action callback,bool available=true)
        {
            if(rail!=null)
            {
                if(id=="back")Spacer(rail);
                var action=AddButton(rail,id,text,callback,available,false,id);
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
            Write(tab,section=="seat"?T("Оборудование","Equipment"):section=="parts"?T("Сборка","Assembly"):T("Отчёт клуба","Club report"),16,"",bold);
            workspace=Box(body,"","workspace");
            workspace.style.width=833;
            Write(workspace,title,26,"",display);
            Write(workspace,summary,16,"summary");
            return Box(workspace,"row between");
        }

        public void Offer(VisualElement row,string model,string title,string detail,string rate,
            string balance,string id,string caption,Action callback,bool available,int price,int shot,
            Action<string,string,string,int,Action> review)
        {
            var card=Box(row,"card");
            var picture=Box(card);
            picture.style.width=390;
            picture.style.height=173;
            picture.style.backgroundColor=(Color)new Color32(222,229,232,255);
            var image=new Image {image=Resources.Load<Texture2D>("Desk/"+model+shot),scaleMode=ScaleMode.ScaleToFit};
            image.style.height=173;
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
            Write(line,"$"+price,21,"",display);
            Write(text,detail,16,"spec");
            Write(text,rate,17,"rate",bold).style.marginTop=6;
            Write(text,balance,16,available?"status":"issue").style.height=29;
            AddButton(text,id,caption,()=>review(model,title,detail,price,callback),available,true);
        }

        public void Basket(string model,string title,string detail,int price,int balance,Action accept,Action cancel)
        {
            Reset();
            var bill=Box(menu,"","bill");
            var heading=Box(bill,"row");
            Mark(heading,"cart",26,Orange).style.marginRight=10;
            Write(heading,T("Корзина","Cart"),28,"",display);
            Spacer(heading);
            Write(heading,T("1 позиция","1 item"),16,"muted");
            var line=Box(bill,"row between");
            line.style.marginTop=24;
            line.style.marginBottom=8;
            Write(line,model+"   /   "+title,23,"",bold);
            Write(line,"$"+price,22,"",display);
            Write(bill,detail,18,"sub");
            var after=Box(bill,"row between");
            Write(after,T("Останется на счёте","Remaining funds"),18,"muted");
            Write(after,"$"+(balance-price),20,"total",display).name="projected";
            var actions=Box(bill,"row between");
            actions.style.marginTop=28;
            AddButton(actions,"edit",T("Назад","Back"),cancel,true);
            AddButton(actions,"pay",T("Оплатить   $","Pay   $")+price,accept,true,true);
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

        public void Status(string balance,string capacity,string task,string hint)
        {
            cash.text=balance;
            occupancy.text=capacity;
            objective.text=task;
            goal.text=task.StartsWith(T("Место ","Rig "),StringComparison.Ordinal)?T("СЕАНС","SESSION"):T("ЗАДАЧА","OBJECTIVE");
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
