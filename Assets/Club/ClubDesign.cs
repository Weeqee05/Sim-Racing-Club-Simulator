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
            bool metal = hex == Alloy || hex == Frame;
            material.SetFloat("_Metallic",hex == Alloy ? .7f : metal ? .38f : .02f);
            material.SetFloat("_Smoothness",metal ? .58f : hex == Leather ? .39f :
                hex == Felt || hex == Cloth ? .09f : hex == Tile ? .34f : .25f);
            if (hex == Oak || hex == Felt || hex == Cloth || hex == Tile || hex == Leather)
            {
                bool wood = hex == Oak;
                bool woven = hex == Felt || hex == Cloth;
                var tex = new Texture2D(256,256,TextureFormat.RGBA32,true);
                var pixels = new Color32[256*256];
                var rng = new System.Random(571);
                for (int i=0;i<pixels.Length;i++)
                {
                    int x=i%256,y=i/256;
                    float v = Mathf.PerlinNoise(x*.032f,y*.032f);
                    float grain=(float)rng.NextDouble();
                    float value = wood ? .66f + .24f*Mathf.PerlinNoise(x*.28f+v,y*.012f)
                        + .055f*Mathf.Sin(x*1.7f+v*8)+.08f*grain :
                        woven ? .61f + grain*.28f + .08f*((x+y)%2) :
                        .74f + .16f*v + .1f*grain;
                    pixels[i]=new Color(value,value,value);
                }
                tex.SetPixels32(pixels);
                tex.Apply(true,true);
                maps.Add(tex);
                material.SetTexture("_BaseMap",tex);
            }
            if (hex == Warm || hex == Accent || hex == Ice || hex == Porcelain)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",color.linear * (hex==Warm ? 2.6f : 1.35f));
            }
            palette.Add(hex,material);
            return material;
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
                hoop.RecalculateNormals();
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
            var sky=Tint("233251");
            var glow=Tint("FF8355");
            var white=Tint("FFEDD6");
            for (int j=0;j<256;j++)
            for (int i=0;i<512;i++)
            {
                float x=i/512f,y=j/256f;
                var col=Color.Lerp(glow,sky,Mathf.Clamp01((y-.48f)*2));
                float dx=x-.68f,dy=y-.65f;
                if (dx*dx*4+dy*dy<.012f) col=white;
                if (y<.44f+.24f*Mathf.PerlinNoise(x*9,21)) col=sky*.92f;
                if (y<.42f+.20f*Mathf.PerlinNoise(x*14,37)) col=sky*.64f;
                if (y<.48f)
                {
                    float depth=.48f-y;
                    float lane=Mathf.Abs(x-.5f-.068f*Mathf.Sin(13*depth));
                    col=lane<depth*.86f ? sky : sky*.38f;
                    if (Mathf.Abs(lane-.81f*depth)<depth*.018f) col=white;
                    if (lane>.86f*depth && lane<1.05f*depth) col=Mathf.Sin(10/(depth+.018f))>0 ? white : glow;
                    if (lane<.013f*depth && Mathf.Cos(3/(depth+.01f))>0) col=white;
                }
                if (desk)
                {
                    col=sky*.42f;
                    if (i>28 && i<480 && j>198 && j<202) col=glow;
                    if (i>30 && i<144 && j>216 && j<231) col=white;
                    if (i>28 && i<478 && j>48 && j<175 && (i-28)%114<102) col=sky;
                    if (i>=30 && i<480 && j>=22 && j<29 && (i-30)%30<23) col=sky;
                    for (int a=0;a<4;a++)
                        if (i>42+114*a && i<116+114*a && j>72 && j<82+23*a) col=a==3 ? glow : Tint("68BEC8");
                }
                // Unity's cube front face is flipped on both texture axes.
                pixels[(255-j)*512+(511-i)]=col;
            }
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            maps.Add(tex);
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
                Detail(t,"Thigh support",side*.24f,.45f,-.435f,.115f,.19f,.57f,Leather,.055f,9);
                Detail(t,"Piping",side*.245f,.54f,-.435f,.028f,.018f,.48f,Trim,.008f,9);
                Detail(t,"Side bolster",side*.242f,.815f,-.625f,.122f,.63f,.25f,Leather,.058f,-14,side*-5,side*-16);
                Detail(t,"Harness",side*.122f,.81f,-.586f,.054f,.62f,.025f,Trim,.009f,-14);
                Detail(t,"Shoulder",side*.219f,1.08f,-.719f,.174f,.16f,.24f,Leather,.068f,-14,side*-18,-side*21);
                Detail(t,"Shell seam",side*.188f,.789f,-.76f,.012f,.464f,.015f,Trim,.005f,-14);
                Detail(t,"Shoulder strap",side*.117f,.792f,-.783f,.046f,.522f,.019f,"A83E26",.007f,-14);
                Detail(t,"Adjuster",side*.117f,.897f,-.82f,.059f,.062f,.021f,Frame,.006f,-14);
                Detail(t,"Adjuster latch",side*.117f,.894f,-.83f,.032f,.037f,.011f,Alloy,.004f,-14);
                Detail(t,"Rail cap",x,.115f,-.913f,.081f,.122f,.022f,Rubber,.006f);
                Detail(t,"Rail badge",x,.115f,-.925f,.048f,.012f,.003f,Trim);
                Detail(t,"Deck stripe",x+side*.035f,.525f,.277f,.003f,.47f,.018f,Rubber,0,-9);
                Detail(t,"Harness port",side*.118f,1.059f,-.825f,.122f,.069f,.042f,Alloy,.02f,-14);
                Detail(t,"Slot",side*.118f,1.059f,-.846f,.093f,.043f,.022f,Rubber,.01f,-14);
            }
            foreach (float z in new[]{-.78f,-.26f,.75f})
                Detail(t,"Brace",0,.131f,z,.54f,.08f,.08f,Frame,.008f);
            Detail(t,"Seat cushion",0,.355f,-.43f,.47f,.169f,.59f,Cloth,.072f,9);
            Detail(t,"Composite shell",0,.812f,-.69f,.49f,.96f,.155f,Rubber,.074f,-14);
            for (int j=0;j<4;j++)
                Detail(t,"Vent",0,.693f+j*.032f,-.745f-j*.008f,.126f,.014f,.014f,Frame,.006f,-14);
            Detail(t,"Alcantara",0,.771f,-.604f,.394f,.618f,.14f,Cloth,.065f,-14);
            Detail(t,"Head pad",0,1.232f,-.793f,.356f,.26f,.188f,Leather,.079f,-14);
            for (int i=-1;i<=1;i++)
                Detail(t,"Club insignia",i*.051f,1.242f,-.888f,.031f,.078f,.008f,i==1 ? Trim : Porcelain,0,-14,-22);
            Detail(t,"Pedal tray",0,.226f,.651f,.48f,.044f,.431f,Alloy,.014f,-12);
            for (int i=-1;i<=1;i++)
            {
                Detail(t,"Pedal arm",i*.15f,.339f,.68f,.045f,.209f,.04f,Frame,.01f,-22);
                Detail(t,"Pedal plate",i*.15f,.429f,.681f,.102f,.15f,.032f,Alloy,.014f,-19);
                for (int j=-1;j<=1;j++)
                    Detail(t,"Tread",i*.15f,.423f+.033f*j,.661f-.011f*j,.075f,.012f,.009f,Rubber,0,-19);
            }
            Detail(t,"Steering deck",0,.81f,.236f,.631f,.055f,.201f,Frame,.013f);
            Detail(t,"Motor",0,.904f,.215f,.226f,.15f,.303f,Leather,.031f);
            for (int i=0;i<6;i++)
                Detail(t,"Cooling fin",0,.915f,.109f+.036f*i,.236f,.159f,.016f,Frame,.006f);
            Round(t,"Quick release",0,.912f,.013f,.09f,.15f,Alloy);
            Ring(t,0,.912f,-.061f,.161f,Rubber);
            Detail(t,"Centre index",0,1.073f,-.061f,.026f,.041f,.041f,Accent,.01f);
            Detail(t,"Spokes",0,.912f,-.062f,.3f,.048f,.026f,Frame,.011f);
            Detail(t,"Spoke",0,.842f,-.062f,.047f,.143f,.024f,Frame,.01f);
            Round(t,"Hub",0,.912f,-.082f,.105f,.03f,Rubber);
            Round(t,"Dial",0,.912f,-.099f,.039f,.01f,Trim);
            for (int i=-1;i<=1;i+=2)
            {
                Round(t,"Button",i*.093f,.912f,-.081f,.023f,.01f,i==1 ? Accent : Ice);
                Detail(t,"Shifter",i*.109f,.963f,-.015f,.05f,.113f,.013f,Alloy,.005f);
            }
            Detail(t,"Screen support",0,.722f,.604f,.072f,1.154f,.062f,Frame,.012f);
            Detail(t,"Ultrawide",0,1.217f,.513f,.969f,.422f,.065f,Rubber,.024f);
            Detail(t,"Display",0,1.221f,.478f,.936f,.385f,.006f,Dark)
                .GetComponent<Renderer>().sharedMaterial=Panel(false);
            Detail(t,"Tower",.315f,.449f,.739f,.19f,.501f,.369f,Leather,.02f);
            for (int i=0;i<6;i++)
                Detail(t,"Case vent",.411f,.446f,.632f+i*.041f,.003f,.321f,.014f,Rubber);
            foreach (float y in new[]{.348f,.558f})
            {
                Round(t,"Intake",.315f,y,.55f,.149f,.022f,Rubber);
                Ring(t,.315f,y,.536f,.061f,Ice);
                Round(t,"Fan",.315f,y,.533f,.044f,.013f,Frame);
            }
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
            lamp.shadowStrength=.68f;
            lamp.shadowNormalBias=.15f;
        }

        void FinishRoom()
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Tint("919CB7");
            RenderSettings.ambientEquatorColor=Tint("787786");
            RenderSettings.ambientGroundColor=Tint("665C58");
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
                Detail(root,"Key",-2.889f+i*.0315f,.924f,-.951f+.037f*row,.029f,.014f,.031f,
                    i==0 && row==3 ? Trim : Rubber);
            Round(root,"Cup",-3.352f,.96f,-.759f,.102f,.16f,"E4CEAE",0);
            Round(root,"Coffee",-3.352f,1.041f,-.759f,.09f,.003f,"482B21",0);
            Detail(root,"Monitor LED",-2.359f,1.063f,-.689f,.034f,.006f,.005f,Ice);
            Detail(root,"Shelf",-2.78f,1.874f,-.114f,2.25f,.044f,.278f,Frame,.012f);
            Detail(root,"Diffuser",-2.78f,1.849f,-.219f,2.18f,.015f,.024f,Warm);
            for (int i=0;i<6;i++)
                Detail(root,"Manual",-3.662f+i*.068f,2.02f,-.108f,.06f,.248f,.167f,i%2==0 ? Leather : Trim,.006f);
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
            Wordmark();
            Circuit();
            Spot("Circuit grazer",new Vector3(3.22f,2.677f,-1.511f),new Vector3(4,1.707f,-1.511f),"FFCCA4",3,104,false);
            Spot("Reception",new Vector3(-2.9f,2.73f,-1.32f),new Vector3(-2.72f,.75f,-.45f),"FFE1BC",9,104,true);
            Spot("Storage",new Vector3(-2.75f,2.76f,1.44f),new Vector3(-2.69f,0,1.36f),"FFF1DF",7,94,false);
            Spot("Key",new Vector3(.05f,2.755f,-1.44f),new Vector3(1.47f,.38f,.15f),"FFE1C1",14,107,true);
            Spot("Rim",new Vector3(3.53f,2.756f,1.67f),new Vector3(1.66f,.635f,-.22f),"A8D4FF",13,104,true);
            Spot("Wall wash",new Vector3(1.77f,2.76f,1.631f),new Vector3(1.77f,1.475f,2.48f),"FFD2A1",5,123,false);
            Spot("Lounge",new Vector3(3.11f,2.68f,-1.59f),new Vector3(2.47f,.22f,-2.2f),"FFB982",7,106,false);
        }

        void Plant(float x,float y,float z,float h)
        {
            var pot=new GameObject("Planter").transform;
            pot.SetParent(root,false);
            pot.localPosition=new Vector3(x,y,z);
            pot.localScale=Vector3.one*h;
            Round(pot,"Stoneware",0,.168f,0,.389f,.336f,Cloth,0);
            Round(pot,"Soil",0,.338f,0,.363f,.012f,Rubber,0);
            for (int i=0;i<14;i++)
            {
                float a=i*137f;
                float r=.045f+i*.01f;
                Detail(pot,"Leaf",r*Mathf.Sin(a*Mathf.Deg2Rad),.635f-i*.011f,r*Mathf.Cos(a*Mathf.Deg2Rad),
                    .093f,.643f-i*.018f,.036f,i%2==0 ? "547952" : "366457",.017f,9+3*i,0,a);
            }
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
