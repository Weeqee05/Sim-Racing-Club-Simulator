using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Club
{
    public sealed partial class ClubRoom
    {
        const string Oak="B88054", Cloth="39404B", Alloy="A2AFBC", Rubber="161A20",
            Leather="242831", Tile="55545A", Felt="343943", Trim="E96038",
            Ice="7DD6EC", Warm="FFD9AC", Porcelain="EFEAE0";
        readonly Dictionary<Vector4,Mesh> forms = new Dictionary<Vector4,Mesh>();
        readonly List<Texture2D> maps = new List<Texture2D>();
        readonly GameObject display;
        Mesh hoop;
        Renderer[] previewParts;
        bool? previewColor;

        static Color Tint(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out var value);
            return value;
        }

        Material Paint(string hex)
        {
            if (palette.TryGetValue(hex, out var material)) return material;
            var color = Tint(hex);
            material = new Material(shader) { color = color, name = hex };
            bool metal=hex==Alloy || hex==Frame;
            material.enableInstancing=true;
            material.SetFloat("_Metallic",hex==Alloy ? .79f : metal ? .58f : hex==Shell ? .36f : 0);
            material.SetFloat("_Smoothness",metal ? .64f : hex==Shell ? .47f : hex==Leather ? .31f :
                hex==Felt || hex==Cloth || hex==Jeans || hex==Suede || hex==Jacket ? .08f :
                hex==Tile ? .35f : hex==Rubber ? .13f : .23f);
            if (hex==Brass || hex==Glaze || hex==Enamel)
            {
                material.SetFloat("_Metallic",hex==Brass?.81f:.16f);
                material.SetFloat("_Smoothness",hex==Glaze?.84f:.59f);
            }
            if (hex==Tile) Surface(material,"brushed_concrete_03","C2D0FB",new Vector2(.84f,.84f),.38f);
            if (hex==Wall) Surface(material,"brushed_concrete_03","7D8BAB",new Vector2(2.4f,1.5f),.44f);
            if (hex==Frame) Surface(material,"metal_plate_02","D8EBFF",new Vector2(.45f,.78f),.09f);
            if (hex==Suede) Surface(material,"scuba_suede","9A8495",new Vector2(1.2f,.88f),.65f);
            if (hex==Oak) Surface(material,"wood_table_001","F6D5BA",new Vector2(.09f,1),.52f);
            if (hex==Leather || hex=="9E6147" || hex=="B06D51")
                Surface(material,"leather_white",hex==Leather?"464950":hex,new Vector2(1.5f,1),.65f);
            if (hex==Jeans) Surface(material,"denim_fabric","A4AEBF",Vector2.one,.39f);
            if (hex==Shell) Surface(material,"denim_fabric","283240",new Vector2(2.7f,1.3f),.23f,false);
            if (hex==Jacket || hex=="88393B" || hex=="526740" || hex==Cloth || hex==Webbing)
                Surface(material,"denim_fabric",hex,hex==Cloth?new Vector2(1,4):new Vector2(1.5f,1.4f),.68f,false);
            if (hex==Felt || hex==Rubber)
                Surface(material,"rubber_tiles",hex==Felt?"FAFBFF":hex,new Vector2(.38f,.38f),.81f,hex==Felt);
            if (hex == Warm || hex == Accent || hex == Ice || hex == Porcelain)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",color.linear * (hex==Warm ? 2.6f : 1.35f));
            }
            palette.Add(hex,material);
            return material;
        }

        void Surface(Material mat,string name,string tint,Vector2 tiling,float relief,bool albedo=true)
        {
            string path="Surfaces/"+name;
            var normal=Resources.Load<Texture2D>(path+"_nor_gl_1k");
            if (albedo) mat.SetTexture("_BaseMap",Resources.Load<Texture2D>(path+"_diff_1k"));
            mat.color=Tint(tint);
            mat.SetTextureScale("_BaseMap",tiling);
            mat.SetTexture("_BumpMap",normal);
            mat.SetFloat("_BumpScale",relief);
            mat.EnableKeyword("_NORMALMAP");
        }

        // Rounded cuboid. Sample the edge arcs densely and leave the flat centre as one quad.
        Mesh Bevel(Vector3 size,float r)
        {
            var key = new Vector4(size.x,size.y,size.z,r);
            if (forms.TryGetValue(key,out var mesh)) return mesh;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            Vector3 half = size*.5f;
            Vector3 inside = half - Vector3.one*r;
            float Step(int i,float h) => i<3 ? -h+i*r*.5f : h-(5-i)*r*.5f;
            for (int face=0;face<6;face++)
            {
                int axis=face%3, u=(axis+1)%3, v=(axis+2)%3;
                float sign=face<3 ? 1 : -1;
                for (int j=0;j<6;j++)
                for (int i=0;i<6;i++)
                {
                    Vector3 p=Vector3.zero;
                    p[axis]=half[axis]*sign;
                    p[u]=Step(i,half[u])*sign;
                    p[v]=Step(j,half[v]);
                    var centre=Vector3.Max(-inside,Vector3.Min(inside,p));
                    var n=(p-centre).normalized;
                    int a=verts.Count;
                    verts.Add(centre+n*r);
                    normals.Add(n);
                    uv.Add(new Vector2(p[u]/size[u]+.5f,p[v]/size[v]+.5f));
                    if (i>0 && j>0) tris.AddRange(new[]{a-7,a-6,a,a-7,a,a-1});
                }
            }
            mesh=new Mesh { name="Radius edge" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(tris,0);
            mesh.RecalculateTangents();
            forms.Add(key,mesh);
            return mesh;
        }

        Transform Detail(Transform parent,string name,float x,float y,float z,
            float w,float h,float d,string finish,float radius=0,float pitch=0,float roll=0,float yaw=0)
        {
            Transform t;
            if (radius<=0)
                t=Box(parent,name,x,y,z,w,h,d,finish,false).transform;
            else
            {
                t=new GameObject(name).transform;
                t.SetParent(parent,false);
                t.localPosition=new Vector3(x,y,z);
                var size=new Vector3(w,h,d);
                var filter=t.gameObject.AddComponent<MeshFilter>();
                filter.sharedMesh=Bevel(size,Mathf.Min(radius,Mathf.Min(w,Mathf.Min(h,d))*.49f));
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(finish);
            }
            t.localRotation=Quaternion.Euler(pitch,yaw,roll);
            return t;
        }

        void Round(Transform t,string name,float x,float y,float z,float diameter,float length,
            string finish,float pitch=90,float roll=0)
        {
            var piece=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            piece.name=name;
            piece.GetComponent<Collider>().enabled=false;
            piece.transform.SetParent(t,false);
            piece.transform.localPosition=new Vector3(x,y,z);
            piece.transform.localScale=new Vector3(diameter,length*.5f,diameter);
            piece.transform.localRotation=Quaternion.Euler(pitch,0,roll);
            piece.GetComponent<Renderer>().sharedMaterial=Paint(finish);
        }

        void Ring(Transform t,float x,float y,float z,float radius,string finish)
        {
            if (!hoop)
            {
                var verts=new List<Vector3>();
                var tris=new List<int>();
                for (int i=0;i<48;i++)
                for (int j=0;j<10;j++)
                {
                    float a=i*Mathf.PI/24,b=j*Mathf.PI/5;
                    float r=1+.115f*Mathf.Cos(b);
                    verts.Add(new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),.115f*Mathf.Sin(b)));
                    int u=10*i,v=10*((i+1)%48),k=(j+1)%10;
                    tris.AddRange(new[]{u+j,v+j,v+k,u+j,v+k,u+k});
                }
                hoop=new Mesh { name="Wheel rim" };
                hoop.SetVertices(verts);
                hoop.SetTriangles(tris,0);
                var uv=new Vector2[verts.Count];
                for(int i=0;i<uv.Length;i++) uv[i]=new Vector2(i/10/48f,i%10/10f);
                hoop.uv=uv;
                hoop.RecalculateNormals();
                hoop.RecalculateTangents();
            }
            var ring=new GameObject("Ring");
            ring.transform.SetParent(t,false);
            ring.transform.localPosition=new Vector3(x,y,z);
            ring.transform.localScale=Vector3.one*radius;
            ring.AddComponent<MeshFilter>().sharedMesh=hoop;
            ring.AddComponent<MeshRenderer>().sharedMaterial=Paint(finish);
        }

        // Original graphics for the ultrawide displays and the reception terminal.
        Material Panel(bool desk)
        {
            string key=desk ? "Terminal" : "Dusk";
            if (palette.TryGetValue(key,out var ready)) return ready;
            var tex=new Texture2D(512,256,TextureFormat.RGBA32,true);
            var pixels=new Color32[512*256];
            var sky=Tint("294B79");
            var glow=Tint("FF8149");
            var white=Tint("FFF1DC");
            var cyan=Tint("63E0E6");
            var ink=Tint("101827");
            var slate=Tint("28374D");
            var haze=Tint("FFBD82");
            var moss=Tint("67754C");
            var rock=Tint("686782");
            var asphalt=Tint("494657");

            // Front face of Unity's cube is inverted on both axes.
            void Pixel(int x,int y,Color color) => pixels[(255-y)*512+511-x]=color;
            void Rect(int x,int y,int w,int h,Color color)
            {
                for (int j=y;j<y+h;j++)
                for (int i=x;i<x+w;i++) Pixel(i,j,color);
            }
            void Label(int x,int y,string text,int unit,Color color)
            {
                const string chars="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789/";
                string[] glyphs={"699F9","E9E9E","78887","E999E","F8E8F","F8E88","78B97",
                    "99F99","E444E","71196","9ACA9","8888F","9FF99","9DB99","69996",
                    "E9E88","699B7","E9EA9","78E1E","F4444","99996","999A4","99FF9","99699",
                    "99644","F124F","69996","4C44E","E168F","E161E","99F11","F8E1E","68E96",
                    "F1244","69696","69716","12248"};
                foreach (char c in text)
                {
                    int g=chars.IndexOf(c);
                    if (g>=0)
                        for(int j=0;j<5;j++)
                        {
                            int row=System.Convert.ToInt32(glyphs[g].Substring(j,1),16);
                            for(int i=0;i<4;i++)
                                if((row & (8>>i))!=0) Rect(x+unit*i,y+(4-j)*unit,unit,unit,color);
                        }
                    x+=unit*5;
                }
            }
            if (desk)
            {
                Rect(0,0,512,256,ink);
                Rect(0,212,512,44,slate);
                for(int i=0;i<3;i++)
                for(int j=0;j<21;j++) Rect(19+i*11+j/3,223+j,7,1,i==2?glow:white);
                Label(68,225,"SIM CLUB",4,white);
                Rect(407,230,7,7,cyan);
                Label(428,229,"ONLINE",2,cyan);
                Rect(18,24,141,169,slate*.65f);
                Rect(18,155,141,38,sky);
                Rect(18,155,5,38,glow);
                Label(37,167,"CATALOG",3,white);
                Label(37,127,"ORDERS",2,cyan);
                Label(37,92,"RIGS",2,cyan);
                Label(37,57,"STORAGE",2,cyan);
                Rect(174,24,318,169,slate);
                for (int y=25;y<193;y++)
                for (int x=175;x<492;x++)
                {
                    float dx=x-253,dy=y-110;
                    float r=Mathf.Sqrt(dx*dx+dy*dy);
                    if (r<70) Pixel(x,y,ink);
                    if ((r>47 && r<55) || (r<50 && (Mathf.Abs(dy+Mathf.Abs(dx)*.21f)<4
                        || (dy<0 && Mathf.Abs(dx)<5)))) Pixel(x,y,dy>44 && Mathf.Abs(dx)<4 ? glow : white);
                    if (r<18) Pixel(x,y,slate);
                    if (r<8) Pixel(x,y,glow);
                }
                Label(339,154,"SERIES 01",2,cyan);
                Label(339,108,"GT KIT",5,white);
                Rect(339,53,127,32,glow);
                Label(361,63,"OPEN /",3,ink);
            }
            else
            {
                // Sunset above a mountain pass. Project track markings and rails by inverse depth.
                for(int i=0;i<512;i++)
                {
                    float x=i/512f;
                    float ridge=.52f+.21f*Mathf.PerlinNoise(x*8,17)+.055f*Mathf.PerlinNoise(x*38,31);
                    float ridge2=.48f+.15f*Mathf.PerlinNoise(x*13,23)+.043f*Mathf.PerlinNoise(x*52,6);
                    float pine=.461f+Mathf.Abs(x-.5f)*(.24f+.14f*Mathf.PerlinNoise(x*17,34)
                        +.16f*Mathf.Abs(Mathf.Sin(i*1.74f)));
                    float dx=(x-.667f)*2.32f;
                    for(int j=0;j<256;j++)
                    {
                        float y=j/256f;
                        float d=.452f-y;
                        float noise=Mathf.Repeat(i*.7167f+j*.329f+i*j*.0034f,1);
                        float sun=dx*dx+(y-.696f)*(y-.696f);
                        float bloom=.015f/(.016f+sun);
                        var col=Color.Lerp(glow,sky,(y-.545f)*2.2f);
                        if(y>.62f && Mathf.PerlinNoise(x*7,y*55)>.64f) col=Color.Lerp(col,haze,.28f);
                        if (sun<.0043f) col=white;
                        if (y<ridge) col=Color.Lerp(rock,haze,.22f);
                        if (y<ridge2) col=Color.Lerp(slate,rock,.4f);
                        if (y<pine) col=ink*(1+noise*.35f);
                        if (d>0)
                        {
                            float bend=.21f*Mathf.Exp(-d*15)*Mathf.Sin(2.8f+d*41);
                            float lane=Mathf.Abs(x-.5f-bend)/d;
                            float stripe=Mathf.Repeat(2.6f/(d+.001f),1);
                            col=lane<.94f ? asphalt*(.92f+noise*.15f) : moss*(.77f+.3f*noise);
                            if (lane>.49f && lane<.67f) col*=.87f;
                            if (lane>.88f && lane<.904f) col=white;
                            if (lane>.94f && lane<1.092f) col=stripe<.5f ? glow : white;
                            if (lane>1.42f) col=stripe<.45f ? rock : slate;
                            if (lane>1.52f) col=ink;
                            if (lane>1.57f) col=rock;
                            if (lane>1.61f) col=ink;
                            if (lane>1.88f) col=slate;
                            col=Color.Lerp(col,haze,.33f*Mathf.Exp(-d*22));
                        }
                        Pixel(i,j,Color.Lerp(col,haze,bloom*.52f));
                    }
                }
                Rect(12,217,98,26,ink);
                Label(22,225,"LAP 2/3",2,white);
                Rect(12,215,51,2,glow);
                Rect(358,10,143,42,ink);
                Rect(366,16,30,29,glow);
                Label(373,20,"4",4,ink);
                Label(405,20,"146",4,white);
                Label(467,20,"KM",2,cyan);
                for (int i=0;i<16;i++) Rect(358+i*9,53,7,5,i<9?cyan:i<12?glow:slate);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            maps.Add(tex);
            if (!desk)
            {
                var replay=Resources.Load<Shader>("ClubPass");
                if (replay && replay.isSupported)
                {
                    var monitor=new Material(replay) {name=key};
                    monitor.SetTexture("_Sky",tex);
                    palette.Add(key,monitor);
                    return monitor;
                }
            }
            var panel=new Material(shader) { name=key, color=Color.black };
            panel.SetFloat("_Smoothness",.3f);
            panel.EnableKeyword("_EMISSION");
            panel.SetTexture("_EmissionMap",tex);
            panel.SetColor("_EmissionColor",Color.white*1.35f);
            palette.Add(key,panel);
            return panel;
        }

        void BuildRig(Transform t)
        {
            Detail(t,"Isolation mat",0,.012f,0,.98f,.015f,1.97f,Rubber,.006f);
            for (int side=-1;side<=1;side+=2)
            {
                float x=.305f*side;
                Detail(t,"Extrusion",x,.115f,0,.079f,.12f,1.81f,Frame,.008f);
                for (int i=-1;i<=1;i++)
                    Detail(t,"T slot",x+side*.04f,.115f+i*.036f,0,.004f,.011f,1.79f,Rubber);
                foreach (float z in new[]{-.78f,.78f})
                    Round(t,"Foot",x,.04f,z,.095f,.04f,Rubber,0);
                Detail(t,"Deck post",x,.505f,.28f,.068f,.77f,.094f,Frame,.009f,-9);
                Detail(t,"Side bracket",x+side*.044f,.23f,.32f,.02f,.25f,.15f,Alloy,.008f);
                foreach (float z in new[]{.28f,.36f})
                    Round(t,"Bolt",x+side*.056f,.15f,z,.033f,.01f,Rubber,0,90);
                Detail(t,"Seat slider",side*.194f,.225f,-.47f,.05f,.072f,.58f,Alloy,.01f);
                Detail(t,"Rail cap",x,.115f,-.913f,.081f,.122f,.022f,Rubber,.006f);
                Detail(t,"Rail badge",x,.115f,-.925f,.048f,.012f,.003f,Trim);
                Detail(t,"Deck stripe",x+side*.035f,.525f,.277f,.003f,.47f,.018f,Rubber,0,-9);
                foreach (float z in new[]{-.78f,-.26f,.75f})
                    Round(t,"Locking nut",x,.181f,z,.029f,.017f,Alloy,0);
                Detail(t,"Profile cap",x,.897f,.22f,.073f,.021f,.103f,Rubber,.008f,-9);
                Detail(t,"Deck insert",x,.518f,.228f,.016f,.699f,.013f,Rubber,0,-9);
            }
            foreach (float z in new[]{-.78f,-.26f,.75f})
                Detail(t,"Brace",0,.131f,z,.54f,.08f,.08f,Frame,.008f);
            Bucket(t);
            Detail(t,"Pedal tray",0,.226f,.651f,.48f,.044f,.431f,Alloy,.014f,-12);
            for (int i=-1;i<=1;i++)
            {
                Detail(t,"Pedal arm",i*.15f,.339f,.68f,.045f,.209f,.04f,Frame,.01f,-22);
                Round(t,"Pivot",i*.15f,.271f,.671f,.042f,.081f,Frame,0,90);
                Detail(t,"Load cell",i*.15f,.334f,.763f,.037f,.042f,.169f,Trim,.016f,21);
                Detail(t,"Pedal plate",i*.15f,.429f,.681f,.102f,.15f,.032f,Alloy,.014f,-19);
                for (int j=-1;j<=1;j++)
                    Detail(t,"Tread",i*.15f,.423f+.033f*j,.661f-.011f*j,.075f,.012f,.009f,Rubber,0,-19);
            }
            Detail(t,"Steering deck",0,.81f,.236f,.631f,.055f,.201f,Frame,.013f);
            Detail(t,"Motor",0,.904f,.215f,.226f,.15f,.303f,Shell,.031f);
            Round(t,"Drive shaft",0,.912f,.061f,.135f,.036f,Rubber);
            Round(t,"Clamp",0,.912f,.027f,.106f,.018f,Trim);
            for (int k=0;k<11;k++)
                Detail(t,"Rev light",(k-5)*.013f,.988f,.076f,.009f,.006f,.009f,k<5?Ice:k<8?Warm:Accent);
            for (int i=0;i<6;i++)
                Detail(t,"Cooling fin",0,.915f,.109f+.036f*i,.236f,.159f,.016f,Frame,.006f);
            Round(t,"Quick release",0,.912f,.013f,.09f,.15f,Alloy);
            Wheel(t);
            Cord(t,"USB harness",Rubber,.009f,new(.097f,.912f,.373f),new(.193f,.863f,.426f),
                new(.217f,.709f,.48f),new(.224f,.684f,.634f),new(.271f,.661f,.918f));
            Cord(t,"DisplayPort",Rubber,.008f,new(0,1.166f,.545f),new(.066f,1.028f,.638f),
                new(.078f,.806f,.692f),new(.149f,.654f,.85f),new(.263f,.603f,.93f));
            Detail(t,"Screen support",0,.722f,.604f,.072f,1.154f,.062f,Frame,.012f);
            Ultrawide(t);
            Detail(t,"Tower",.315f,.449f,.739f,.19f,.501f,.369f,Leather,.02f);
            for (int i=0;i<6;i++)
                Detail(t,"Case vent",.411f,.446f,.632f+i*.041f,.003f,.321f,.014f,Rubber);
            foreach (float y in new[]{.348f,.558f})
            {
                Round(t,"Intake",.315f,y,.55f,.149f,.022f,Rubber);
                Ring(t,.315f,y,.536f,.061f,Ice);
                Round(t,"Fan",.315f,y,.533f,.044f,.013f,Frame);
            }
            Batch(t,"Chassis");
        }

        void Spot(string name,Vector3 origin,Vector3 aim,string hue,float power,float cone,bool shadow)
        {
            var lamp=new GameObject(name).AddComponent<Light>();
            lamp.transform.SetParent(root,false);
            lamp.transform.position=origin;
            lamp.transform.LookAt(aim);
            lamp.type=LightType.Spot;
            lamp.color=Tint(hue);
            lamp.intensity=power;
            lamp.range=6;
            lamp.spotAngle=cone;
            lamp.innerSpotAngle=cone*.46f;
            if (!shadow) return;
            lamp.shadows=LightShadows.Soft;
            lamp.shadowStrength=.82f;
            lamp.shadowBias=.035f;
            lamp.shadowNormalBias=.08f;
        }

        void FinishRoom()
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Tint("828BA4");
            RenderSettings.ambientEquatorColor=Tint("6B7084");
            RenderSettings.ambientGroundColor=Tint("665866");
            foreach (var lamp in Object.FindObjectsByType<Light>())
                if (lamp.type==LightType.Directional) lamp.enabled=false;
            Detail(root,"Underlay",1.5f,.002f,.25f,4.5f,.001f,3.5f,"282D35");
            for (int i=0;i<8;i++)
            for (int j=0;j<5;j++)
                Detail(root,"Porcelain tile",i-3.5f,-.004f,j-2,.995f,.01f,.995f,Tile);
            for (int i=0;i<6;i++)
            for (int j=0;j<5;j++)
                Detail(root,"Acoustic floor",i*.75f-.375f,.003f,-1.15f+j*.7f,.747f,.006f,.697f,Felt,0,0,0,(i+j)%2*180);
            foreach (float z in new[]{-1.5f,2})
                Detail(root,"Pit line",1.5f,.007f,z,4.5f,.002f,.023f,Trim);
            foreach (float x in new[]{-.75f,3.75f})
                Detail(root,"Pit line",x,.007f,.25f,.023f,.002f,3.5f,Trim);
            for (int j=0;j<12;j++)
                Detail(root,"Marker",-.66f+.068f*j,.007f,-1.433f,.034f,.002f,.09f,Porcelain,0,0,0,28);
            for (int i=0;i<10;i++)
                Detail(root,"Sound panel",-1.073f+.528f*i,1.48f,2.469f,.518f,2.83f,.058f,Cloth,.016f);
            for (int i=0;i<16;i++)
                Detail(root,"Oak baffle",3.958f,1.5f,1.36f+i*.071f,.083f,2.98f,.038f,Oak,.005f);
            for (int i=0;i<14;i++)
                Detail(root,"Oak baffle",-.99f+i*.071f,1.5f,2.401f,.038f,2.98f,.075f,Oak,.005f);
            for (int i=0;i<32;i++)
                Detail(root,"Counter wall",-3.95f+i*.078f,1.5f,.023f,.052f,3,.05f,Oak,.005f);
            for (int i=0;i<24;i++)
                Detail(root,"Counter fluting",-3.735f+i*.083f,.431f,-1.006f,.059f,.68f,.041f,Oak,.006f);
            Detail(root,"Worktop edge",-2.78f,.791f,-1.013f,2.075f,.016f,.024f,Warm);
            Detail(root,"Toe kick",-2.78f,.05f,-.99f,2.066f,.092f,.072f,Rubber);
            Detail(root,"Desk mat",-2.61f,.883f,-.789f,.825f,.006f,.38f,Felt);
            Detail(root,"Stand base",-2.7f,.899f,-.61f,.29f,.029f,.188f,Dark,.012f);
            Detail(root,"Mouse",-2.349f,.913f,-.86f,.069f,.048f,.118f,Leather,.021f);
            for (int row=0;row<4;row++)
            for (int i=0;i<13;i++)
                if (row!=0 || i<3 || i>8) Detail(root,"Key",-2.889f+i*.0315f,.924f,-.951f+.037f*row,.029f,.014f,.031f,
                    i==0 && row==3 ? Trim : Rubber);
            Detail(root,"Spacebar",-2.716f,.924f,-.951f,.187f,.014f,.031f,Leather,.003f);
            Detail(root,"Scroll wheel",-2.349f,.937f,-.834f,.009f,.008f,.029f,Trim,.003f);
            Round(root,"Coaster",-3.352f,.886f,-.759f,.161f,.01f,Leather,0);
            var cup=Group(root,"Espresso",new Vector3(-3.352f,.889f,-.759f));
            Loft(cup,"Stoneware mug","E4CEAE",1,S(0,.078f,.078f),S(.008f,.093f,.093f),
                S(.029f,.103f,.103f),S(.119f,.113f,.113f),S(.121f,.105f,.105f));
            Cord(cup,"Handle","E4CEAE",.009f,new(-.05f,.097f,0),new(-.078f,.096f,0),
                new(-.09f,.088f,0),new(-.093f,.072f,0),new(-.089f,.054f,0),
                new(-.078f,.042f,0),new(-.05f,.034f,0));
            Round(root,"Coffee",-3.352f,1.011f,-.759f,.098f,.003f,"482B21",0);
            Detail(root,"Monitor LED",-2.359f,1.063f,-.689f,.034f,.006f,.005f,Ice);
            Detail(root,"Shelf",-2.78f,1.874f,-.114f,2.25f,.044f,.278f,Frame,.012f);
            Detail(root,"Diffuser",-2.78f,1.849f,-.219f,2.18f,.015f,.024f,Warm);
            for (int i=0;i<6;i++)
                Detail(root,"Manual",-3.662f+i*.068f,2.02f,-.108f,.06f,.248f,.167f,i%2==0 ? Leather : Trim,.006f);
            for(int i=0;i<6;i++)
            {
                float x=-3.662f+i*.068f;
                Detail(root,"Spine band",x,1.943f,-.192f,.052f,.007f,.003f,"E4CEAE");
                Detail(root,"Spine label",x,2.098f,-.192f,.038f,.018f,.003f,"E4CEAE");
            }
            Plant(-1.984f,.886f,-.701f,.35f);
            Plant(-2.077f,1.899f,-.117f,.3f);
            Plant(3.62f,0,-2.137f,.91f);
            // Upholstered bench stays outside the buildable area.
            Box(root,"Bench",1.994f,.211f,-2.259f,1.96f,.422f,.451f,Rubber);
            for (int i=0;i<3;i++)
            {
                float x=1.35f+i*.644f;
                Detail(root,"Suede pad",x,.448f,-2.25f,.638f,.149f,.472f,"9E6147",.061f);
                Detail(root,"Suede back",x,.694f,-2.39f,.638f,.546f,.185f,"B06D51",.074f,8);
            }
            for (int i=0;i<5;i++)
            {
                float x=-3.18f+i*1.59f;
                Detail(root,"Suspended rail",x,2.91f,0,.121f,.106f,4.84f,Dark,.012f);
                Detail(root,"Light blade",x,2.854f,0,.042f,.013f,4.45f,i%2==0 ? Warm : Porcelain);
            }
            foreach (float y in new[]{.153f,2.754f})
            {
                Detail(root,"Wall rail",1.31f,y,2.356f,5.31f,.078f,.093f,Frame,.009f);
                Detail(root,"Cove",1.31f,y-.041f,2.33f,5.31f,.013f,.033f,y>1 ? Warm : Accent);
                Detail(root,"Return",3.912f,y,0,.084f,.078f,4.974f,Frame,.008f);
                Detail(root,"Return cove",3.867f,y,0,.009f,.016f,4.974f,y>1 ? Warm : Accent);
            }
            Detail(root,"Entrance",-1.1f,1.1f,-2.475f,1.152f,2.2f,.043f,Frame);
            Detail(root,"Door glass",-1.1f,1.31f,-2.447f,1.04f,1.632f,.019f,"1B2739");
            Detail(root,"Pull",-1.506f,1.13f,-2.411f,.028f,.61f,.048f,Alloy,.011f);
            Detail(root,"Exit light",-1.1f,2.331f,-2.455f,.39f,.067f,.062f,Ice);
            for (int i=0;i<3;i++)
            {
                Detail(root,"Stripe",3.935f,1.5f,-.035f+i*.404f,.058f,3.55f,.236f,i==2 ? Trim : Cloth,0,-23);
                Detail(root,"Badge",.44f+i*.139f,2.064f,2.386f,.091f,.365f,.034f,i==2 ? Accent : Porcelain,.007f,0,-21);
            }
            Studio();
            Wordmark();
            Circuit();
            Batch(root,"Hall");
            Spot("Oak grazer",new Vector3(.172f,2.67f,1.91f),new Vector3(-.63f,1.27f,2.41f),"FF9958",5,81,false);
            Spot("Indirect warm wash",new Vector3(-1.997f,1.82f,-.36f),new Vector3(-2.68f,1.27f,.03f),"FFBE7F",1.62f,107,false);
            Spot("Circuit grazer",new Vector3(3.22f,2.677f,-1.511f),new Vector3(4,1.707f,-1.511f),"FFCCA4",3,104,false);
            Spot("Reception",new Vector3(-2.9f,2.73f,-1.32f),new Vector3(-2.72f,.75f,-.45f),"FFE1BC",9,104,true);
            Spot("Storage",new Vector3(-2.75f,2.76f,1.44f),new Vector3(-2.69f,0,1.36f),"FFF1DF",7,94,false);
            Spot("Key",new Vector3(.05f,2.755f,-1.44f),new Vector3(1.47f,.38f,.15f),"FFD4AF",13,90,true);
            Spot("Soft side",new Vector3(-.42f,2.58f,1.524f),new Vector3(1.025f,.725f,-.971f),"BDD9FF",6.7f,79,false);
            Spot("Rim",new Vector3(3.53f,2.756f,1.67f),new Vector3(1.66f,.635f,-.22f),"759DFF",24,93,true);
            Spot("Wall wash",new Vector3(1.77f,2.76f,1.631f),new Vector3(1.77f,1.475f,2.48f),"719BFF",6,125,false);
            Spot("Screen fill",new Vector3(1.02f,1.96f,2.26f),new Vector3(1.06f,.94f,-.116f),"7EDAFF",5.3f,82,false);
            Spot("Side cove",new Vector3(3.12f,2.73f,.35f),new Vector3(4,.91f,.49f),"577EFF",7.6f,91,false);
            Spot("Lounge",new Vector3(2.11f,2.68f,-1.59f),new Vector3(2.47f,.22f,-2.2f),"FFB982",10,106,false);
        }

        void Plant(float x,float y,float z,float h)
        {
            var pot=new GameObject("Planter").transform;
            pot.SetParent(root,false);
            pot.localPosition=new Vector3(x,y,z);
            pot.localScale=Vector3.one*h;
            Loft(pot,"Clay planter",Cloth,1,S(0,.28f,.28f),S(.022f,.325f,.325f),
                S(.278f,.386f,.386f),S(.334f,.385f,.385f),S(.339f,.36f,.36f));
            Round(pot,"Soil",0,.339f,0,.358f,.01f,Rubber,0);
            for (int i=0;i<24;i++)
            {
                // Folded, tapered leaves with progressively more droop on the outer whorl.
                var blade=Loft(pot,"Lance",i%3==0?"6F994C":i%3==1?"357054":"488049",.78f,
                    S(0,.012f,.012f),S(.168f,.019f,.014f,.012f),S(.252f,.072f,.018f,.041f,-.012f),
                    S(.364f,.096f,.021f,.105f,-.024f),S(.46f,.082f,.017f,.194f,-.019f),
                    S(.526f,.048f,.009f,.295f,-.012f),S(.543f,.004f,.004f,.393f));
                float a=i*137.508f, pitch=3*i-22;
                blade.localRotation=Quaternion.Euler(pitch,a,7*Mathf.Sin(i));
                blade.localPosition=Vector3.up*.327f+Quaternion.Euler(0,a,0)*Vector3.forward*(i*.004f);
                blade.localScale=new Vector3(1,1-i*.017f,1-i*.022f);
            }
            Batch(pot,"Fern");
        }

        void Circuit()
        {
            // The club's fictional circuit, drawn as a continuous raised light strip.
            var route=new [] {
                new Vector2(-2.16f,1.42f),new Vector2(-1.24f,1.42f),new Vector2(-.946f,1.579f),
                new Vector2(-.93f,1.71f),new Vector2(-1.024f,1.759f),new Vector2(-1.341f,1.692f),
                new Vector2(-1.508f,1.743f),new Vector2(-1.573f,1.877f),new Vector2(-1.474f,2.059f),
                new Vector2(-1.527f,2.178f),new Vector2(-1.726f,2.219f),new Vector2(-2.134f,2.033f),
                new Vector2(-2.156f,1.927f),new Vector2(-1.956f,1.77f),new Vector2(-1.973f,1.695f),
                new Vector2(-2.19f,1.568f),new Vector2(-2.209f,1.484f)
            };
            Detail(root,"Circuit plaque",3.938f,1.815f,-1.56f,.058f,1.172f,1.583f,Dark,.024f);
            for (int i=0;i<route.Length;i++)
            {
                var a=route[i];
                var b=route[(i+1)%route.Length];
                var centre=(a+b)*.5f;
                float angle=-Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;
                var finish=i<3 ? Accent : Porcelain;
                Detail(root,"Sector",3.899f,centre.y,centre.x,.021f,.024f,(b-a).magnitude+.004f,finish,0,angle);
                Round(root,"Bend",3.899f,a.y,a.x,.024f,.021f,finish,0,90);
            }
            for (int i=0;i<6;i++)
                Detail(root,"Finish line",3.884f,1.384f+i*.014f,-1.94f+(i%2)*.015f,.006f,.014f,.016f,Porcelain);
        }

        void Wordmark()
        {
            // A small modular sign in extruded, backlit strokes.
            string[] shapes={"F8F1F","F444F","9FF99","00000","F888F","8888F","9999F","E9E9E"};
            float unit=.062f;
            for (int i=0;i<shapes.Length;i++)
            for (int y=0;y<5;y++)
            {
                int row=System.Convert.ToInt32(shapes[i].Substring(y,1),16);
                for (int x=0;x<4;x++)
                {
                    if ((row & (8>>x))==0) continue;
                    int first=x;
                    while (x<3 && (row & (4>>x))!=0) x++;
                    Detail(root,"Letter",.897f+unit*(i*5+(first+x)*.5f-y*.19f),
                        2.19f-y*unit,2.386f,unit*(x-first+1),unit,.041f,Porcelain,.003f);
                }
            }
        }
    }
}
