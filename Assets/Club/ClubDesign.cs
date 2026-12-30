using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Club
{
    public sealed partial class ClubRoom
    {
        const string Brick="676362", Counter="746A60";
        const string Oak="B88054", Cloth="39404B", Alloy="A2AFBC", Rubber="161A20",
            Leather="242831", Tile="55545A", Felt="343943", Trim="E96038",
            Ice="7DD6EC", Warm="FFD9AC", Porcelain="EFEAE0";
        readonly Dictionary<Vector4,Mesh> forms = new Dictionary<Vector4,Mesh>();
        readonly GameObject display;
        Mesh hoop;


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
            material.SetFloat("_Metallic",hex==Alloy ? .79f : metal ? .58f : hex==Shell ? .085f : 0);
            material.SetFloat("_Smoothness",metal ? .48f : hex==Shell ? .32f : hex==Leather ? .31f :
                hex==Felt || hex==Cloth || hex==Jeans || hex==Suede || hex==Jacket ? .08f :
                hex==Tile ? .35f : hex==Rubber ? .13f : .23f);
            if (hex==Brass || hex==Glaze || hex==Enamel)
            {
                material.SetFloat("_Metallic",hex==Brass?.74f:.16f);
                material.SetFloat("_Smoothness",hex==Glaze?.84f:.59f);
            }
            if (hex==Tile) Surface(material,"brushed_concrete_03","C9CBCF",Vector2.one*.5f,.29f);
            if (hex==Wall) Surface(material,"brushed_concrete_03","92989F",new Vector2(2.4f,1.5f),.44f);
            if (hex==Frame) Surface(material,"metal_plate_02","627180",new Vector2(.18f,.28f),.09f,false);
            if (hex==Anodized)
            {
                Surface(material,"metal_plate_02","D0E3FF",new Vector2(1.4f,1.4f),.055f);
                material.SetFloat("_Metallic",.67f);
                material.SetFloat("_Smoothness",.41f);
            }
            if (hex==SeatWeave)
            {
                Surface(material,"denim_fabric","E8B09A",new Vector2(2.7f,1.45f),.32f);
                material.SetFloat("_Smoothness",.09f);
            }
            if (hex==Suede)
            {
                // Keep the suede nap, but use an undyed grain map so the dark bolsters
                // reflect the room lights instead of the turquoise source dye.
                Surface(material,"scuba_suede","515862",new Vector2(2.7f,1.52f),.56f,false);
                material.SetTexture("_BaseMap",Resources.Load<Texture2D>("Surfaces/leather_white_diff_1k"));
            }
            // FitSurface supplies metric coordinates. Scans span 1.05, 1.5 and 2 metres.
            if (hex==Brick) Surface(material,"dark_brick_wall","999899",Vector2.one/1.05f,.48f);
            if (hex==Oak) Surface(material,"wood_table_001","D8DFDB",Vector2.one/1.5f,.24f);
            if (hex==Counter)
            {
                Surface(material,"wood_table_001","AEB9B8",Vector2.one/1.5f,.19f);
                material.SetFloat("_Smoothness",.32f);
            }
            if (hex==Leather || hex=="9E6147" || hex=="B06D51")
                Surface(material,"leather_white",hex==Leather?"464950":hex,new Vector2(1.5f,1),.65f);
            if (hex==Jeans) Surface(material,"denim_fabric","A4AEBF",Vector2.one,.39f);
            if (hex==Shell) Surface(material,"denim_fabric","283240",new Vector2(2.7f,1.3f),.23f,false);
            if (hex==Jacket || hex=="88393B" || hex=="526740" || hex==Cloth || hex==Webbing)
                Surface(material,"denim_fabric",hex,hex==Cloth?new Vector2(2.55f,2.55f):new Vector2(1.5f,1.4f),hex==Cloth?.16f:.68f,false);
            if (hex==Felt || hex==Rubber)
                Surface(material,"rubber_tiles",hex==Felt?"EAF2F9":hex,Vector2.one*(hex==Felt?.5f:.38f),.33f,hex==Felt);
            if (hex==Opal)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",color.linear*.89f);
                material.SetFloat("_Smoothness",.29f);
            }
            if (hex == Warm || hex == Accent || hex == Ice || hex == Porcelain)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",color.linear * (hex==Warm ? 1.57f : .93f));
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
        Material RacePanel()
        {
            const string key="Dusk";
            if (palette.TryGetValue(key,out var ready)) return ready;
            var replay=Resources.Load<Shader>("ClubPass");
            var panorama=Resources.Load<Texture2D>("Surfaces/kiara_1_dawn_2k");
            Material monitor;
            if (replay && replay.isSupported)
            {
                monitor=new Material(replay) {name=key};
                monitor.SetTexture("_Instruments",InstrumentAtlas());
                monitor.SetTexture("_Dawn",panorama);
                monitor.SetTexture("_Traffic",Resources.Load<Texture2D>("SpectralGT"));
            }
            else
            {
                // Still display for renderers without the playback shader.
                monitor=new Material(shader) { name=key, color=Color.black };
                monitor.EnableKeyword("_EMISSION");
                monitor.SetTexture("_EmissionMap",panorama);
                monitor.SetColor("_EmissionColor",Color.white*.4f);
            }
            palette.Add(key,monitor);
            return monitor;
        }

        // B1 keeps the existing seat, rim and pedal contact coordinates so a guest
        // can use either rig. Build this once, only when a desk is actually needed.
        void BuildDeskRig(Transform t)
        {
            var kit=Group(t,"S1",Vector3.zero);
            Group(t,"D1",Vector3.zero);
            Object.Instantiate(prototype.Find("Steering"),t,false).name="Steering";
            StarterKit(kit,true,true);
            PedalSet(kit,false);
            Batch(kit,"B1");
            Equip(t,false);
            Computer(t);
            t.Find("PC cradle").localPosition=new Vector3(.35f,.017f,.67f);

            var c=new Contacts();
            Detail(t,"Laminate",0,.815f,.477f,.978f,.044f,.754f,Oak,.009f);
            Detail(t,"Cable tray",0,.745f,.796f,.788f,.087f,.105f,Frame,.009f);
            Detail(t,"Screen base",0,.85f,.592f,.327f,.025f,.212f,Dark,.009f);
            Detail(t,"Screen post",0,1.046f,.591f,.056f,.39f,.045f,Frame,.006f);
            Detail(t,"Pedal board",0,.226f,.651f,.462f,.044f,.431f,Rubber,.011f,-12);
            foreach(int s in new[]{-1,1})
            {
                float x=.44f*s;
                foreach(float z in new[]{.209f,.899f})
                {
                    Detail(t,"Leg",x,.403f,z,.043f,.782f,.046f,Frame,.005f);
                    Detail(t,"Floor glide",x,.009f,z,.053f,.018f,.055f,Rubber,.004f);
                    c.Patch(x,.006f,z,.053f,.055f,.019f,.048f,.75f);
                }
                Detail(t,"Clamp",s*.091f,.794f,.09f,.034f,.102f,.018f,Dark,.004f);
                Detail(t,"Clamp jaw",s*.091f,.753f,.125f,.034f,.018f,.085f,Dark,.003f);
                Round(t,"Clamp screw",s*.091f,.754f,.153f,.014f,.077f,Alloy,0);
                Round(t,"Thumb grip",s*.091f,.714f,.153f,.04f,.02f,Rubber,0);
                Detail(t,"Footrest",s*.174f,.089f,.527f,.054f,.177f,.072f,Dark,.005f);
                Detail(t,"Pedal stop",s*.174f,.117f,.784f,.054f,.234f,.072f,Dark,.005f);
                foreach(float z in new[]{-.717f,-.288f})
                {
                    Round(t,"Chair tube",s*.207f,.188f,z,.029f,.364f,Frame,0);
                    Round(t,"Glide",s*.207f,.009f,z,.039f,.018f,Rubber,0);
                    c.Patch(s*.207f,.006f,z,.045f,.045f,.021f,.036f,.76f);
                }
                Detail(t,"Back stay",s*.184f,.58f,-.759f,.025f,.50f,.033f,Frame,.005f,-8);
            }
            Detail(t,"Chair pan",0,.354f,-.494f,.46f,.039f,.485f,Dark,.018f);
            Detail(t,"Cloth pad",0,.402f,-.494f,.477f,.074f,.491f,SeatWeave,.035f);
            Detail(t,"Chair back",0,.765f,-.768f,.47f,.343f,.067f,Cloth,.031f,-8);
            Detail(t,"Back cushion",0,.765f,-.729f,.45f,.315f,.045f,SeatWeave,.021f,-8);
            Cord(t,"Display lead",Rubber,.005f,new(.09f,1.15f,.53f),new(.08f,.934f,.692f),
                new(.168f,.852f,.851f),new(.241f,.833f,.879f),new(.271f,.643f,.903f),new(.304f,.392f,.867f));
            c.Patch(0,.005f,-.51f,.452f,.464f,.17f,.199f,.42f);
            c.Patch(.35f,.005f,.67f,.194f,.392f,.055f,.071f,.62f);
            c.Patch(0,.005f,.65f,.453f,.39f,.068f,.104f,.48f);
            PlaceContacts(t,"Desk contacts",c);
            Batch(t,"Desk base");
        }

        void BuildRig(Transform t, ComponentPack fitted=ComponentPack.None)
        {
            var premium=Group(t,"D1",Vector3.zero);
            var standard=Group(t,"S1",Vector3.zero);
            Detail(t,"Isolation mat",0,.012f,0,.98f,.015f,1.97f,Rubber,.006f);
            for (int side=-1;side<=1;side+=2)
            {
                float x=.305f*side;
                Rails(premium,x,side);
                // Lighter painted box section for the belt-driven starter rig.
                Detail(standard,"Steel sill",x,.136f,0,.058f,.078f,1.81f,Frame,.009f);
                Detail(standard,"Steel post",x,.498f,.282f,.054f,.765f,.059f,Frame,.008f,-9);
                Detail(standard,"Foot pad",x,.088f,.78f,.06f,.026f,.091f,Rubber,.006f);
                Detail(standard,"Foot pad",x,.088f,-.78f,.06f,.026f,.091f,Rubber,.006f);
                Detail(standard,"Post cap",x,.877f,.222f,.056f,.016f,.063f,Rubber,.004f,-9);
                Detail(standard,"End plate",x,.136f,-.911f,.06f,.079f,.015f,Rubber,.005f);
                foreach (float z in new[]{-.78f,.78f})
                {
                    Round(t,"Foot",x,.04f,z,.095f,.04f,Rubber,0);
                    Round(standard,"Leveller",x,.068f,z,.038f,.02f,Alloy,0);
                    Detail(standard,"Lock plate",x,.08f,z,.076f,.01f,.078f,Frame,.004f);
                }
                Detail(standard,"Backing plate",x+side*.031f,.191f,.32f,.013f,.183f,.128f,Frame,.004f);
                foreach(float z in new[]{-.78f,-.26f})
                {
                    Detail(t,"Slider mount",side*.194f,.185f,z,.074f,.035f,.078f,Frame,.006f);
                    Detail(t,"Runner",side*.194f,.266f,z+.045f,.059f,.023f,.22f,Rubber,.003f);
                }
                Detail(t,"Side bracket",x+side*.044f,.23f,.32f,.02f,.25f,.15f,Alloy,.008f);
                Detail(t,"Seat slider",side*.194f,.225f,-.47f,.05f,.072f,.58f,Alloy,.01f);
                Detail(premium,"Rail cap",x,.115f,-.913f,.081f,.122f,.022f,Rubber,.006f);
                Detail(premium,"Rail badge",x,.115f,-.925f,.048f,.012f,.003f,Trim);
                foreach (float z in new[]{-.78f,-.26f,.75f})
                    Round(t,"Locking nut",x,.181f,z,.029f,.017f,Alloy,0);
            }
            foreach (float z in new[]{-.78f,-.26f,.75f})
                Detail(t,"Brace",0,.131f,z,.54f,.08f,.08f,Frame,.008f);
            Cord(t,"Release bail",Frame,.008f,new(-.19f,.228f,-.257f),new(-.131f,.228f,-.183f),
                new(-.125f,.228f,-.126f),new(-.099f,.228f,-.104f),new(.099f,.228f,-.104f),
                new(.125f,.228f,-.126f),new(.131f,.228f,-.183f),new(.19f,.228f,-.257f));
            Detail(t,"Seat release",0,.228f,-.104f,.167f,.025f,.029f,Rubber,.011f);
            Recliner(standard);
            Bucket(premium);
            Detail(t,"Pedal tray",0,.226f,.651f,.48f,.044f,.431f,Alloy,.014f,-12);
            Detail(t,"Heel pad",0,.223f,.532f,.441f,.009f,.165f,Rubber,.004f,-12);
            for(int side=-1;side<=1;side+=2)
            {
                Detail(t,"Tray flange",side*.234f,.256f,.651f,.012f,.057f,.423f,Frame,.004f,-12);
                foreach(float z in new[]{.48f,.8f})
                    Round(t,"Tray bolt",side*.218f,.252f+(z-.651f)*.213f,z,.014f,.007f,Dark,-12);
            }
            Detail(t,"Steering deck",0,.81f,.236f,.631f,.055f,.201f,Frame,.013f);
            if (fitted!=ComponentPack.Steel && fitted!=ComponentPack.Profile)
                FitControls(t,standard,premium,fitted==ComponentPack.None);
            if (fitted!=ComponentPack.None)
            {
                string stage="Assembly "+fitted;
                Batch(standard,stage+" S1");
                Batch(premium,stage+" D1");
                Batch(t,stage);
                Equip(t,fitted==ComponentPack.Profile || fitted==ComponentPack.Direct);
                return;
            }
            CompleteRig(t,standard,premium);
        }

        void FitControls(Transform t,Transform standard,Transform premium,bool complete)
        {
            PedalSet(standard,false);
            PedalSet(premium,true);
            Motor(premium);
            StarterKit(standard,complete);
            Wheel(t);
        }

        void CompleteRig(Transform t,Transform standard,Transform premium)
        {
            RigHarness(t);
            // A cantilever from behind the pedal deck clears the centre pedal and foot space.
            Detail(t,"Front crossmember",0,.13f,.895f,.567f,.081f,.06f,Frame,.004f);
            Detail(t,"Monitor foot",0,.187f,.895f,.154f,.036f,.092f,Dark,.004f);
            Detail(t,"Screen support",0,.709f,.895f,.072f,1.03f,.062f,Frame,.006f);
            Detail(t,"VESA arm",0,1.217f,.747f,.063f,.062f,.296f,Frame,.006f);
            Detail(t,"VESA head",0,1.217f,.608f,.105f,.092f,.037f,Dark,.007f);
            Detail(t,"Tilt plate",0,1.217f,.587f,.138f,.136f,.018f,Frame,.006f);
            Detail(t,"Display spacer",0,1.217f,.552f,.111f,.117f,.061f,Dark,.007f);
            Round(t,"Tilt pin",0,1.217f,.618f,.043f,.131f,Frame,0,90);
            Cord(t,"Power lead",Rubber,.0048f,new(-.118f,1.115f,.496f),new(-.118f,1.115f,.578f),
                new(-.112f,1.086f,.62f),new(-.064f,1.014f,.793f),new(-.022f,.925f,.852f),
                new(-.019f,.759f,.856f),new(-.021f,.278f,.858f),new(-.052f,.224f,.862f),
                new(-.221f,.171f,.864f),new(-.294f,.162f,.83f));
            Round(t,"Pivot cover",0,1.217f,.895f,.079f,.093f,Dark,0,90);
            foreach(int side in new[]{-1,1})
            {
                Round(t,"Tilt nut",side*.069f,1.217f,.618f,.025f,.009f,Alloy,0,90);
                foreach(float y in new[]{1.167f,1.267f})
                    Round(t,"VESA fastener",side*.05f,y,.598f,.015f,.007f,Alloy);
                Round(t,"Pivot screw",side*.048f,1.217f,.895f,.032f,.006f,Alloy,0,90);
                Round(t,"Anchor nut",side*.058f,.207f,.895f,.02f,.009f,Alloy,0);
            }
            Ultrawide(premium);
            Batch(standard,"S1");
            Batch(premium,"D1");
            Computer(t);
            Batch(t,"Chassis");
        }

        void Spot(string name,Vector3 origin,Vector3 aim,string hue,float power,float cone,bool shadow,
            Transform parent=null)
        {
            var lamp=new GameObject(name).AddComponent<Light>();
            lamp.transform.SetParent(parent ? parent : root,false);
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
            RenderSettings.ambientSkyColor=Tint("9BA7BB");
            RenderSettings.ambientEquatorColor=Tint("878787");
            RenderSettings.ambientGroundColor=Tint("785F53");
            foreach (var lamp in Object.FindObjectsByType<Light>())
                if (lamp.type==LightType.Directional) lamp.enabled=false;
            // Leave the solid perimeter walls in place for collisions.
            Detail(root,"West masonry",-3.992f,1.5f,-1.229f,.024f,3,2.54f,Brick);
            eastFinish=Group(root,"East finishes",Vector3.zero);
            Detail(eastFinish,"East masonry",3.992f,1.5f,0,.024f,3,5,Brick);
            Detail(root,"Skirting",-3.968f,.047f,-1.229f,.026f,.094f,2.54f,Dark,.004f);
            for (int i=0;i<8;i++)
            for (int j=0;j<5;j++)
                Detail(root,"Porcelain tile",i-3.5f,-.004f,j-2,.995f,.01f,.995f,Tile);
            Detail(root,"Acoustic floor",1.5f,.003f,.25f,4.5f,.006f,3.5f,Felt);
            foreach (float z in new[]{-1.5f,2})
                Detail(root,"Pit line",1.5f,.007f,z,4.5f,.002f,.023f,Trim);
            foreach (float x in new[]{-.75f,3.75f})
                Detail(root,"Pit line",x,.007f,.25f,.023f,.002f,3.5f,Trim);
            for (int j=0;j<12;j++)
                Detail(root,"Marker",-.66f+.068f*j,.007f,-1.433f,.034f,.002f,.09f,Porcelain,0,0,0,28);
            for (int i=0;i<10;i++)
                Detail(root,"Sound panel",-1.073f+.528f*i,1.48f,2.469f,.518f,2.83f,.058f,Cloth,.016f);
            for (int i=0;i<16;i++)
                Detail(eastFinish,"Oak baffle",3.958f,1.5f,1.36f+i*.071f,.083f,2.98f,.038f,Oak,.005f);
            for (int i=0;i<14;i++)
                Detail(root,"Oak baffle",-.99f+i*.071f,1.5f,2.401f,.038f,2.98f,.075f,Oak,.005f);
            for (int i=0;i<32;i++)
                Detail(root,"Counter wall",-3.95f+i*.078f,1.5f,.023f,.052f,3,.05f,Oak,.005f);
            for (int i=0;i<24;i++)
                Detail(root,"Counter fluting",-3.735f+i*.083f,.431f,-1.006f,.059f,.68f,.041f,Oak,.006f);
            Detail(root,"Counter slab",-2.78f,.855f,-.65f,2.12f,.05f,.74f,Counter,.009f);
            Detail(root,"Counter return",-2.78f,.814f,-.65f,2.092f,.032f,.723f,Dark,.005f);
            Detail(root,"Worktop edge",-2.78f,.791f,-1.013f,2.075f,.008f,.024f,Warm);
            Detail(root,"Toe kick",-2.78f,.05f,-.99f,2.066f,.092f,.072f,Rubber);
            // Return panels finish the exposed end of the counter toward the hall.
            for(int side=-1;side<=1;side+=2)
            {
                float end=-2.78f+side*1.031f;
                Detail(root,"Walnut return",end,.43f,-.65f,.022f,.683f,.709f,Counter,.005f);
                Detail(root,"Edge inlay",end+side*.012f,.43f,-.978f,.005f,.68f,.008f,Brass,.002f);
                Detail(root,"Kick return",end,.05f,-.66f,.019f,.086f,.655f,Rubber,.004f);
            }
            Detail(root,"Desk mat",-2.61f,.883f,-.789f,.825f,.006f,.38f,Leather,.002f);
            Detail(root,"Stand base",-2.7f,.899f,-.61f,.29f,.029f,.188f,Dark,.012f);
            Round(root,"Cable port",-2.516f,.881f,-.481f,.063f,.004f,Dark,0);
            Cord(root,"Power lead",Rubber,.0048f,new(-2.69f,1.097f,-.579f),new(-2.672f,.938f,-.55f),
                new(-2.651f,.897f,-.536f),new(-2.617f,.889f,-.511f),new(-2.531f,.891f,-.489f),new(-2.516f,.881f,-.481f));
            counterMug=Group(root,"Counter coffee",Vector3.zero);
            Round(counterMug,"Coaster",-3.352f,.886f,-.759f,.161f,.01f,Leather,0);
            var cup=Group(counterMug,"Espresso",new Vector3(-3.352f,.889f,-.759f));
            Loft(cup,"Stoneware mug","E4CEAE",1,S(0,.078f,.078f),S(.008f,.093f,.093f),
                S(.029f,.103f,.103f),S(.119f,.113f,.113f),S(.121f,.105f,.105f));
            Cord(cup,"Handle","E4CEAE",.009f,new(-.05f,.097f,0),new(-.078f,.096f,0),
                new(-.09f,.088f,0),new(-.093f,.072f,0),new(-.089f,.054f,0),
                new(-.078f,.042f,0),new(-.05f,.034f,0));
            Round(counterMug,"Coffee",-3.352f,1.011f,-.759f,.098f,.003f,"482B21",0);
            Detail(root,"Monitor LED",-2.359f,1.063f,-.689f,.009f,.003f,.002f,Ice);
            Detail(root,"Shelf",-2.78f,1.874f,-.114f,2.25f,.044f,.278f,Frame,.012f);
            Detail(root,"Diffuser",-2.78f,1.849f,-.219f,2.18f,.015f,.024f,Warm);
            float nextSpine=-3.736f;
            for(int i=0;i<5;i++)
            {
                float w=i==3?.077f:.053f, h=i<3?.248f:.217f;
                float x=nextSpine+w*.5f;
                nextSpine+=w+.003f;
                float y=1.896f+h*.5f;
                string cover=i<3?Leather:i==3?Trim:Cloth;
                Detail(root,"Paper block",x,y,-.102f,w-.009f,h-.009f,.158f,"CEBFA8",.002f);
                Detail(root,"Bound spine",x,y,-.186f,w,h,.016f,cover,.007f);
                for(int side=-1;side<=1;side+=2)
                    Detail(root,"Hardback",x+side*(w-.004f)*.5f,y,-.103f,.004f,h,.165f,cover,.001f);
                Detail(root,"Spine band",x,1.931f,-.194f,w-.01f,.004f,.002f,Brass);
                Detail(root,"Spine label",x,1.85f+h,-.194f,w-.015f,.014f,.002f,"DBCCB5");
            }
            Furniture("potted_plant_04",new Vector3(-1.984f,.881f,-.701f),Vector3.one,"E6DDD6",.34f,-33);
            Furniture("potted_plant_04",new Vector3(-2.077f,1.899f,-.117f),Vector3.one*.79f,"E6DDD6",.34f,88);
            Plant(eastFinish,3.62f,0,-2.137f,.91f);
            Lounge();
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
                Detail(eastFinish,"Return",3.912f,y,0,.084f,.078f,4.974f,Frame,.008f);
                Detail(eastFinish,"Return cove",3.867f,y,0,.009f,.016f,4.974f,y>1 ? Warm : Accent);
            }
            EntryDoor();
            Detail(root,"Exit light",-1.1f,2.331f,-2.455f,.39f,.067f,.062f,Ice);
            for (int i=0;i<3;i++)
            {
                Detail(eastFinish,"Stripe",3.935f,1.5f,-.035f+i*.404f,.058f,3.55f,.236f,i==2 ? Trim : Cloth,0,-23);
                Detail(root,"Badge",.535f+i*.107f,2.0575f,2.411f,.067f,.313f,.056f,i==2 ? Accent : Opal,.007f,0,-12);
            }
            Studio();
            Wordmark();
            Circuit(eastFinish);
            Batch(eastFinish,"East end");
            Batch(root,"Hall");
            // Diffuse daylight from the privacy glass, angled down the arrival path.
            Spot("Entry spill",new Vector3(-1.1f,1.75f,-2.36f),new Vector3(-1.11f,.33f,.5f),"DFECFF",3.25f,121,false);
            Spot("Desk apron",new Vector3(-2.78f,.67f,-1.77f),new Vector3(-2.78f,.52f,-1f),"FFDDB5",.39f,138,false);
            Spot("Oak grazer",new Vector3(.172f,2.67f,1.91f),new Vector3(-.63f,1.27f,2.41f),"FFBD81",3,93,false);
            Spot("Indirect warm wash",new Vector3(-1.997f,1.82f,-.36f),new Vector3(-2.68f,1.27f,.03f),"FFDAB6",1.25f,109,false);
            Spot("Circuit grazer",new Vector3(3.22f,2.677f,-1.511f),new Vector3(4,1.707f,-1.511f),"FFCCA4",3,104,false,eastFinish);
            Spot("Counter bounce",new Vector3(-3.31f,2.61f,-1.17f),new Vector3(-3.99f,1.47f,-.95f),"FFE0BF",1.54f,126,false);
            Spot("Reception",new Vector3(-2.9f,2.73f,-1.32f),new Vector3(-2.72f,.75f,-.45f),"FFEAD5",6.2f,109,true);
            Spot("Storage",new Vector3(-2.75f,2.76f,1.44f),new Vector3(-2.69f,0,1.36f),"FFF1DF",7,94,false);
            Spot("Key",new Vector3(.05f,2.755f,-1.44f),new Vector3(1.47f,.38f,.15f),"FFE0BF",12.2f,102,true);
            Spot("Soft side",new Vector3(-.42f,2.58f,1.524f),new Vector3(1.025f,.725f,-.971f),"DCE5F8",7.5f,92,false);
            Spot("Rim",new Vector3(3.53f,2.756f,1.67f),new Vector3(1.66f,.635f,-.22f),"D3E0F4",11.9f,99,true);
            Spot("Wall wash",new Vector3(1.77f,2.76f,1.631f),new Vector3(1.77f,1.475f,2.48f),"D8E1ED",4.1f,122,false);
            Spot("Screen fill",new Vector3(1.02f,1.96f,2.26f),new Vector3(1.06f,.94f,-.116f),"D1E6FA",3.1f,91,false);
            Spot("Side cove",new Vector3(3.12f,2.53f,.35f),new Vector3(4,.91f,.49f),"B7C8E2",6.1f,104,false,eastFinish);
            Spot("Lounge",new Vector3(2.11f,2.68f,-1.59f),new Vector3(2.47f,.22f,-2.2f),"FFE1C5",9,101,true);
        }

        void Plant(Transform parent,float x,float y,float z,float h)
        {
            var pot=new GameObject("Planter").transform;
            pot.SetParent(parent,false);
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

        void Circuit(Transform wall)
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
            Detail(wall,"Circuit plaque",3.938f,1.815f,-1.56f,.058f,1.172f,1.583f,Dark,.024f);
            for (int i=0;i<route.Length;i++)
            {
                var a=route[i];
                var b=route[(i+1)%route.Length];
                var centre=(a+b)*.5f;
                float angle=-Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;
                var finish=i<3 ? Accent : Porcelain;
                Detail(wall,"Sector",3.899f,centre.y,centre.x,.021f,.024f,(b-a).magnitude+.004f,finish,0,angle);
                Round(wall,"Bend",3.899f,a.y,a.x,.024f,.021f,finish,0,90);
            }
            for (int i=0;i<6;i++)
                Detail(wall,"Finish line",3.884f,1.384f+i*.014f,-1.94f+(i%2)*.015f,.006f,.014f,.016f,Porcelain);
        }
    }
}
