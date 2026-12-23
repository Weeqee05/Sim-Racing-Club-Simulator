using UnityEngine;
using UnityEngine.UIElements;

namespace Club
{
    public sealed partial class ClubRoom
    {
        UIDocument legends;
        PanelSettings keySettings;

        // Full TKL layout. The printed tops share one orthographic UV projection,
        // so the whole keyboard needs just one keycap mesh and one set of legends.
        void Keyboard()
        {
            const float pitch=.01905f;
            const int unit=56;
            const string plastic="303842";
            var board=Group(root,"Keyboard",new Vector3(-2.71f,.886f,-.893f));
            Detail(board,"Lower tray",0,.006f,0,.366f,.012f,.135f,Dark,.005f);
            Detail(board,"Upper plate",0,.013f,0,.364f,.008f,.133f,Frame,.003f);
            Detail(board,"Key bed",0,.017f,0,.358f,.003f,.126f,Rubber,.001f);

            legends=DisplayPanel("Key legends",20*unit,7*unit);
            keySettings=legends.panelSettings;
            var canvas=legends.rootVisualElement;
            canvas.style.backgroundColor=Tint("343D47");
            void Key(int row,float left,float width,string value)
            {
                float u=left+width*.5f-9.25f;
                float v=2.35f-row+(row==0?.45f:0);
                float w=pitch*width-.0011f;
                var cap=Loft(board,"PBT "+width,plastic,.21f,
                    S(0,w,.018f),S(.002f,w,.018f),S(.009f,w-.003f,.015f),
                    S(.0099f,w-.0047f,.0134f));
                cap.localPosition=new Vector3(u*pitch,.018f,v*pitch);
                var label=new Label(value){pickingMode=PickingMode.Ignore};
                var style=label.style;
                style.position=Position.Absolute;
                style.left=(10+u-width*.5f)*unit;
                style.top=(3-v)*unit;
                style.width=width*unit;
                style.height=unit;
                style.marginTop=style.marginBottom=style.marginLeft=style.marginRight=0;
                style.unityTextAlign=TextAnchor.MiddleCenter;
                style.unityFontStyleAndWeight=FontStyle.Bold;
                style.fontSize=value.Length<=1 ? 19 : value.Length<=3 ? 13 : 11;
                style.whiteSpace=WhiteSpace.NoWrap;
                style.color=Tint("F0EEE6");
                if (value=="Esc" || value=="Enter") style.backgroundColor=Tint("C35D38");
                else if (width>1 && value!="") style.backgroundColor=Tint("596474");
                canvas.Add(label);
            }
            void Row(int row,float left,string names)
            {
                foreach(var word in names.Split(' ')) Key(row,left++,1,word);
            }
            Key(0,0,1,"Esc");
            Row(0,2,"F1 F2 F3 F4");
            Row(0,6.5f,"F5 F6 F7 F8");
            Row(0,11,"F9 F10 F11 F12");
            Row(1,0,"` 1 2 3 4 5 6 7 8 9 0 - =");
            Key(1,13,2,"Back");
            Key(2,0,1.5f,"Tab");
            Row(2,1.5f,"Q W E R T Y U I O P [ ]");
            Key(2,13.5f,1.5f,"\\");
            Key(3,0,1.75f,"Caps");
            Row(3,1.75f,"A S D F G H J K L ; '");
            Key(3,12.75f,2.25f,"Enter");
            Key(4,0,2.25f,"Shift");
            Row(4,2.25f,"Z X C V B N M , . /");
            Key(4,12.25f,2.75f,"Shift");
            Key(5,0,1.25f,"Ctrl");
            Key(5,1.25f,1.25f,"Win");
            Key(5,2.5f,1.25f,"Alt");
            Key(5,3.75f,6.25f,"");
            Key(5,10,1.25f,"Alt");
            Key(5,11.25f,1.25f,"Fn");
            Key(5,12.5f,1.25f,"Menu");
            Key(5,13.75f,1.25f,"Ctrl");
            Row(0,15.5f,"Prt Scr Brk");
            Row(1,15.5f,"Ins Hom PgU");
            Row(2,15.5f,"Del End PgD");
            Key(4,16.5f,1,"↑");
            Row(5,15.5f,"← ↓ →");
            Batch(board,"Keyboard");
            var keys=board.Find("Keyboard "+plastic);
            var mesh=keys.GetComponent<MeshFilter>().sharedMesh;
            var vertices=mesh.vertices;
            var uv=new Vector2[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
                uv[i]=new Vector2(.5f+vertices[i].x/(20*pitch),.5f+vertices[i].z/(7*pitch));
            mesh.uv=uv;
            var finish=keys.GetComponent<Renderer>().sharedMaterial;
            finish.color=Color.white;
            finish.SetTexture("_BaseMap",keySettings.targetTexture);
            finish.SetFloat("_Smoothness",.21f);
            Cord(root,"Keyboard USB",Rubber,.0024f,new(-2.813f,.901f,-.828f),
                new(-2.813f,.901f,-.798f),new(-2.804f,.894f,-.765f),new(-2.786f,.893f,-.748f),
                new(-2.753f,.897f,-.738f),new(-2.661f,.899f,-.731f),new(-2.589f,.897f,-.716f),
                new(-2.55f,.892f,-.689f),new(-2.533f,.891f,-.632f),new(-2.516f,.882f,-.481f));
            Detail(root,"USB plug",-2.813f,.901f,-.818f,.011f,.007f,.019f,Dark,.002f);
        }

        void DeskHardware()
        {
            Detail(root,"Monitor shell",-2.7f,1.283f,-.666f,.789f,.464f,.039f,Dark,.01f);
            Detail(root,"Panel inset",-2.7f,1.29f,-.685f,.768f,.435f,.003f,Rubber,.001f);
            Detail(root,"Monitor chin",-2.7f,1.063f,-.685f,.779f,.018f,.005f,Frame,.002f);
            Detail(root,"Mount",-2.7f,1.237f,-.626f,.263f,.228f,.052f,Dark,.021f);
            Detail(root,"Tilt joint",-2.7f,1.174f,-.598f,.128f,.11f,.047f,Frame,.014f);
            Detail(root,"Height slide",-2.7f,1.004f,-.661f,.049f,.163f,.006f,Dark,.002f);
            for(int i=0;i<5;i++)
                Detail(root,"OSD button",-2.44f+i*.021f,1.051f,-.673f,.013f,.004f,.008f,Rubber,.001f);
            for(int i=0;i<24;i++)
                Detail(root,"Display cooling",-2.837f+.012f*i,1.306f,-.598f,.005f,.043f,.004f,Rubber);
            Keyboard();
            var mouse=Group(root,"Mouse",new(-2.39f,.886f,-.863f));
            mouse.localRotation=Quaternion.Euler(0,-8,0);
            Loft(mouse,"Mouse skirt",Rubber,.72f,S(0,.059f,.112f),S(.008f,.065f,.118f),
                S(.014f,.061f,.116f),S(.021f,.058f,.11f));
            Loft(mouse,"Palm rest",Dark,.78f,S(.014f,.063f,.116f),S(.024f,.062f,.102f,-.004f),
                S(.034f,.051f,.071f,-.014f),S(.04f,.029f,.046f,-.019f),S(.042f,.012f,.021f,-.02f));
            foreach(float side in new[]{-1f,1f})
                Detail(mouse,"Switch",.015f*side,.025f,.033f,.028f,.008f,.046f,"444A53",.003f,15);
            Round(mouse,"Wheel",0,.031f,.03f,.016f,.01f,Rubber,0,90);
            Round(mouse,"Wheel band",0,.031f,.03f,.0165f,.003f,Trim,0,90);
            Batch(mouse,"Mouse");
        }
    }
}
