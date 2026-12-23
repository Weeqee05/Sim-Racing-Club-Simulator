using UnityEngine;
using UnityEngine.UIElements;

namespace Club
{
    public sealed partial class ClubRoom
    {
        UIDocument terminal;
        RenderTexture screen;
        PanelSettings panel;
        Label category, contents, prompt;

        void BuildTerminal()
        {
            // Separate panel: the real HUD and its navigation stay on the player.
            screen = new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32)
            {
                name="Reception catalogue", useMipMap=true, autoGenerateMips=true,
                filterMode=FilterMode.Trilinear, anisoLevel=4, mipMapBias=-.32f
            };
            screen.Create();
            panel=ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet=Resources.Load<ThemeStyleSheet>("ClubTheme");
            panel.targetTexture=screen;
            panel.scaleMode=PanelScaleMode.ConstantPixelSize;
            panel.clearColor=true;
            terminal=Group(root,"Reception screen",Vector3.zero).gameObject.AddComponent<UIDocument>();
            terminal.panelSettings=panel;
            var view=terminal.rootVisualElement;
            view.pickingMode=PickingMode.Ignore;
            view.style.width=screen.width;
            view.style.height=screen.height;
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
            Text("S1",113,50,201,502,"F6FAFF",true);
            contents=Text("",49,54,326,561,"C6D8E6");
            Text("$"+ClubState.Price,72,52,413,515,"FFFFFF");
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
            finish.SetTexture("_EmissionMap",screen);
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

        internal void LocalizeDesk(bool english)
        {
            category.text=english ? "Equipment catalogue" : "Каталог оборудования";
            contents.text=english ? "Complete kit" : "Полный комплект";
            prompt.text=english ? "E    Open catalogue" : "E    Открыть каталог";
        }

        void DisposeTerminal()
        {
            if (terminal) terminal.enabled=false;
            if (panel) Object.Destroy(panel);
            if (screen) Object.Destroy(screen);
        }
    }
}
