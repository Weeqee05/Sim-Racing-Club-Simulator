using System.Collections.Generic;
using UnityEngine;

namespace Club
{
    public sealed partial class ClubRoom
    {
        const string Anodized="667283";

        // 40 mm extrusion series. Sweep the perimeter counterclockwise, cutting the lips,
        // shoulders and recesses into the section. The two end closures are separate caps.
        Mesh Profile(int nx,int ny,float length)
        {
            var key=$"T-slot {nx}x{ny} {length}";
            if(models.TryGetValue(key,out var existing)) return existing;
            var path=new List<Vector2>();
            void Side(Vector2 normal,int count,int across)
            {
                var tangent=new Vector2(-normal.y,normal.x);
                float half=count*.02f;
                void Edge(float x,float depth) => path.Add(tangent*x+normal*(across*.02f-depth));
                Edge(-half+.002f,0);
                for(int i=0;i<count;i++)
                {
                    float x=(i+.5f)*.04f-half;
                    Edge(x-.005f,0);
                    Edge(x-.004f,.001f);
                    Edge(x-.004f,.004f);
                    Edge(x-.008f,.004f);
                    Edge(x-.008f,.007f);
                    Edge(x-.005f,.01f);
                    Edge(x+.005f,.01f);
                    Edge(x+.008f,.007f);
                    Edge(x+.008f,.004f);
                    Edge(x+.004f,.004f);
                    Edge(x+.004f,.001f);
                    Edge(x+.005f,0);
                }
                Edge(half-.002f,0);
            }
            Side(Vector2.right,ny,nx);
            Side(Vector2.up,nx,ny);
            Side(Vector2.left,ny,nx);
            Side(Vector2.down,nx,ny);
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var faces=new List<int>();
            float distance=0;
            for(int i=0;i<path.Count;i++)
            {
                var a=path[i];
                var b=path[(i+1)%path.Count];
                int v=vertices.Count;
                float end=distance+Vector2.Distance(a,b);
                foreach(float z in new[]{-.5f*length,.5f*length})
                {
                    vertices.Add(new Vector3(a.x,a.y,z));
                    vertices.Add(new Vector3(b.x,b.y,z));
                    uv.Add(new Vector2(distance,z));
                    uv.Add(new Vector2(end,z));
                }
                distance=end;
                faces.AddRange(new[]{v,v+1,v+2,v+2,v+1,v+3});
            }
            var mesh=new Mesh {name=key};
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            models.Add(key,mesh);
            return mesh;
        }

        void Rails(Transform rig,float x,int side)
        {
            var beam=Part(rig,"Longitudinal",Profile(2,3,1.81f),Anodized);
            beam.localPosition=new Vector3(x,.115f,0);
            var post=Part(rig,"Upright",Profile(2,2,.77f),Anodized);
            post.SetLocalPositionAndRotation(new Vector3(x,.505f,.28f),Quaternion.Euler(-99,0,0));
            Detail(rig,"Nose cap",x,.115f,.91f,.081f,.121f,.016f,Rubber,.004f);
            Detail(rig,"Corner cover",x,.884f,.22f,.083f,.016f,.083f,Rubber,.006f,-9);
            foreach(float z in new[]{.28f,.36f})
            foreach(float y in new[]{.135f,.30f})
            {
                float centre=x+side*.055f;
                Round(rig,"Washer",centre,y,z,.026f,.005f,Frame,0,90);
                Round(rig,"Socket",centre+side*.005f,y,z,.017f,.008f,Alloy,0,90);
                Round(rig,"Socket recess",centre+side*.009f,y,z,.009f,.001f,Rubber,0,90);
            }
        }

        void Computer(Transform rig)
        {
            var pc=Group(rig,"PC cradle",new Vector3(.35f,.18f,.735f));
            // Steel cradle sits on the right rail. The case clears the pedal tray by 14 mm.
            Detail(pc,"Shelf",0,.003f,0,.209f,.014f,.413f,Frame,.004f);
            foreach (int s in new[]{-1,1})
            {
                float side=s*.094f;
                Detail(pc,"Cradle lip",s*.101f,.023f,0,.008f,.046f,.412f,Frame,.003f);
                foreach (float end in new[]{-.14f,.14f})
                    Round(pc,"Isolator",s*.067f,.019f,end,.028f,.018f,Rubber,0);
                Detail(pc,"Service panel",side,.247f,0,.005f,.424f,.353f,"343F4E",.002f);
                foreach(float y in new[]{.05f,.444f})
                foreach(float z in new[]{-.159f,.159f})
                {
                    Round(pc,"Panel screw",side+s*.003f,y,z,.011f,.004f,Frame,0,90);
                    Round(pc,"Hex drive",side+s*.005f,y,z,.004f,.001f,Rubber,0,90);
                }
                for (int i=0;i<13;i++)
                    Detail(pc,"Side intake",side+s*.003f,.138f,-.117f+i*.013f,.002f,.122f,.005f,Rubber);
            }
            Detail(pc,"Chassis",0,.246f,0,.185f,.436f,.362f,Dark,.008f);
            Detail(pc,"Front recess",0,.226f,-.182f,.17f,.372f,.006f,Rubber,.002f);
            foreach(float centre in new[]{.137f,.317f})
            {
                Round(pc,"Intake well",0,centre,-.186f,.157f,.006f,"080D12");
                for(int i=0;i<9;i++)
                {
                    float angle=40*i;
                    var blade=Detail(pc,"Impeller",0,0,0,.034f,.055f,.004f,Frame,.0018f,0,angle+22);
                    blade.localPosition=new Vector3(-.043f*Mathf.Sin(angle*Mathf.Deg2Rad),
                        centre+.043f*Mathf.Cos(angle*Mathf.Deg2Rad),-.19f);
                }
                Ring(pc,0,centre,-.191f,.072f,Frame);
                Round(pc,"Bearing",0,centre,-.193f,.047f,.009f,Dark);
                Round(pc,"Centre",0,centre,-.198f,.029f,.004f,Anodized);
            }
            for(int i=0;i<17;i++)
                Detail(pc,"Front grille",-.08f+i*.01f,.226f,-.202f,.003f,.367f,.005f,Dark,.001f);
            foreach(int side in new[]{-1,1})
                Detail(pc,"Front trim",side*.088f,.225f,-.193f,.009f,.383f,.029f,Frame,.004f);
            Detail(pc,"IO",0,.437f,-.19f,.182f,.052f,.025f,Dark,.005f);
            Round(pc,"Power switch",-.056f,.438f,-.204f,.022f,.004f,Frame);
            Round(pc,"Power indicator",-.056f,.438f,-.207f,.006f,.001f,Ice);
            foreach(float x in new[]{.013f,.038f})
                Detail(pc,"USB",x,.438f,-.203f,.015f,.007f,.003f,Rubber,.001f);
            Round(pc,"Audio",.063f,.438f,-.203f,.007f,.004f,Rubber);
            for(int i=0;i<16;i++)
                Detail(pc,"Top exhaust",0,.465f,-.026f+i*.011f,.124f,.002f,.005f,Rubber);
            foreach(float y in new[]{.189f,.375f})
            {
                Detail(pc,"Rear patch",-.046f,y,.183f,.059f,.053f,.006f,Frame,.0025f);
                Detail(pc,"Plug",-.046f,y,.194f,.023f,.014f,.027f,Rubber,.003f);
            }
            Batch(pc,"Enclosure");
        }

        void RigHarness(Transform rig)
        {
            // Separate leads to the rear USB and graphics connectors. Keep inside the footprint.
            Cord(rig,"USB harness",Rubber,.0038f,new(.082f,.913f,.376f),new(.082f,.913f,.412f),
                new(.085f,.899f,.442f),new(.113f,.839f,.49f),new(.184f,.78f,.572f),
                new(.228f,.684f,.714f),new(.244f,.581f,.879f),new(.258f,.551f,.955f),
                new(.276f,.552f,.967f),new(.298f,.555f,.962f),new(.304f,.555f,.94f));
            Cord(rig,"DisplayPort",Rubber,.0046f,new(.142f,1.105f,.501f),new(.142f,1.105f,.565f),
                new(.12f,1.081f,.617f),new(.078f,1.012f,.781f),new(.041f,.943f,.853f),
                new(.023f,.715f,.859f),new(.021f,.549f,.861f),new(.043f,.453f,.882f),
                new(.138f,.369f,.917f),new(.209f,.351f,.948f),new(.269f,.362f,.968f),
                new(.294f,.367f,.963f),new(.304f,.369f,.94f));
            Detail(rig,"Video plug",.142f,1.105f,.512f,.026f,.014f,.051f,Rubber,.005f);
            foreach(float y in new[]{.752f,.901f})
                Detail(rig,"Cable clip",.019f,y,.856f,.042f,.017f,.026f,Dark,.004f);
            foreach(int side in new[]{-1,1})
            {
                float x=side*.305f;
                Detail(rig,"Deck clamp",x,.809f,.235f,.088f,.071f,.081f,Dark,.007f,-9);
                foreach(float z in new[]{.207f,.259f})
                {
                    Round(rig,"Deck bolt",x+side*.046f,.81f,z,.017f,.009f,Alloy,0,90);
                    Round(rig,"Deck recess",x+side*.051f,.81f,z,.008f,.002f,Rubber,0,90);
                }
                foreach(float z in new[]{.504f,.809f})
                    Detail(rig,"Tray support",side*.251f,.225f+(z-.65f)*.21f,z,.067f,.035f,.053f,Frame,.006f,-12);
            }
        }

        void StarterKit(Transform rig,bool complete,bool desk=false)
        {
            // Twin pulley housing. Centreline and shaft match the wheel shared by both kits.
            Detail(rig,"Belt casing",0,.903f,.225f,.284f,.131f,.259f,Leather,.043f);
            Detail(rig,"Cover seam",0,.896f,.225f,.286f,.008f,.258f,Rubber,.0035f);
            Detail(rig,"Nose",0,.92f,.113f,.219f,.123f,.082f,Dark,.033f);
            Round(rig,"Hub",0,.912f,.063f,.114f,.034f,Rubber);
            Round(rig,"Sleeve",0,.912f,.008f,.062f,.134f,Frame);
            Round(rig,"Lock ring",0,.912f,.039f,.088f,.016f,Alloy);
            Round(rig,"Power connector",.082f,.913f,.366f,.028f,.029f,Rubber);
            for(int i=-4;i<=4;i++)
                Detail(rig,"Louvre",i*.019f,.969f,.248f,.008f,.003f,.092f,Rubber,.001f);
            foreach(int s in new[]{-1,1})
            {
                // Motor vents, service cover and deck clamps on the starter wheelbase.
                Round(rig,"Motor surround",s*.141f,.904f,.222f,.097f,.01f,Rubber,0,90);
                Round(rig,"Motor plate",s*.146f,.904f,.222f,.084f,.005f,Frame,0,90);
                for(int j=-3;j<=3;j++)
                {
                    float length=2*Mathf.Sqrt(.036f*.036f-j*j*.0001f);
                    Detail(rig,"Motor vent",s*.149f,.904f+j*.01f,.222f,.003f,.005f,length,Rubber,.001f);
                }
                Detail(rig,"Deck shoe",s*.158f,.84f,.237f,.057f,.009f,.163f,Dark,.003f);
                Detail(rig,"Shoe lip",s*.132f,.852f,.237f,.009f,.031f,.163f,Dark,.003f);
                foreach(float z in new[]{.181f,.293f})
                {
                    Round(rig,"Clamp washer",s*.166f,.846f,z,.023f,.004f,Alloy,0);
                    Round(rig,"Cap screw",s*.166f,.851f,z,.014f,.008f,Frame,0);
                    Round(rig,"Hex recess",s*.166f,.855f,z,.007f,.002f,Rubber,0);
                    Round(rig,"Post anchor",s*.255f,.84f,z,.022f,.009f,Alloy,0);
                    Round(rig,"Drive",s*.255f,.845f,z,.008f,.002f,Rubber,0);
                }
                if(!desk) foreach(float y in new[]{.136f,.302f})
                foreach(float z in new[]{.28f,.36f})
                {
                    Round(rig,"Plate bolt",.363f*s,y,z,.021f,.008f,Frame,0,90);
                    Round(rig,"Socket",.368f*s,y,z,.008f,.002f,Rubber,0,90);
                }
                foreach(float z in new[]{.158f,.316f})
                    Round(rig,"Case screw",s*.108f,.968f,z,.008f,.003f,Rubber,0);
                if (complete) Detail(rig,"Panel stop",s*.315f,1.017f,.476f,.048f,.004f,.002f,Frame);
            }
            Detail(rig,"Power",.078f,.926f,.069f,.022f,.005f,.007f,Ice,.002f);

            if (!complete) return;
            // 31.5 inch flat screen. The replay shader expects reversed U and V.
            Detail(rig,"Housing",0,1.219f,.498f,.724f,.423f,.039f,Dark,.012f);
            Detail(rig,"VESA",0,1.219f,.547f,.199f,.174f,.067f,Shell,.016f);
            Detail(rig,"Standby",.321f,1.016f,.477f,.012f,.003f,.004f,Ice);
            if(desk)
            {
                var panel=Part(rig,"Panel",models["Flat panel"],Dark);
                panel.localPosition=new Vector3(0,1.219f,.476f);
                panel.GetComponent<Renderer>().sharedMaterial=RacePanel();
                return;
            }
            var glass=new Mesh {name="Flat panel"};
            const float w=.349f,h=.1963f;
            glass.vertices=new Vector3[]{new(-w,-h,0),new(-w,h,0),new(w,h,0),new(w,-h,0)};
            glass.uv=new[]{Vector2.one,Vector2.right,Vector2.zero,Vector2.up};
            glass.triangles=new[]{0,1,2,0,2,3};
            glass.RecalculateNormals();
            glass.RecalculateTangents();
            models.Add(glass.name,glass);
            var screen=Part(rig,"Panel",glass,Dark);
            screen.localPosition=new Vector3(0,1.219f,.476f);
            screen.GetComponent<Renderer>().sharedMaterial=RacePanel();
        }

        void PedalSet(Transform t,bool direct)
        {
            // Deck rises twelve degrees. Centre brake and right throttle both meet
            // the shoe targets at 423 mm height; the accelerator has a longer blade.
            for(int i=-1;i<=1;i++)
            {
                float x=i*.15f;
                float width=i==1?.061f:.086f;
                float height=i==1?.166f:.119f;
                float y=i==1?.419f:.427f;
                const float rake=-17;
                Detail(t,"Pedal rail",x,.274f,.739f,.093f,.015f,.201f,Frame,.004f,-12);
                for(int s=-1;s<=1;s+=2)
                {
                    float edge=x+s*.036f;
                    Detail(t,"Pivot cheek",edge,.304f,.733f,.009f,.065f,.084f,Shell,.004f,-12);
                    Round(t,"Pivot end",edge+s*.008f,.315f,.724f,.024f,.01f,Alloy,0,90);
                    Round(t,"Pivot socket",edge+s*.014f,.315f,.724f,.011f,.003f,Rubber,0,90);
                    Round(t,"Bolt",edge,.264f,.655f,.013f,.008f,Alloy,-12);
                }
                Round(t,"Axle",x,.315f,.724f,.027f,.079f,Frame,0,90);
                // Keep the clutch in the chassis batch. Only the two working levers
                // need independent meshes, built in deck coordinates about each axle.
                Transform lever=t;
                if(i>=0)
                {
                    var axle=new Vector3(x,.315f,.724f);
                    var pivot=Group(t,i==0?"Brake":"Throttle",axle);
                    lever=Group(pivot,"Lever",-axle);
                }
                Detail(lever,"Arm",x,.373f,.704f,.033f,.134f,.028f,direct?Alloy:Rubber,.006f,rake);
                Detail(lever,"Blade",x,y,.674f,width,height,.012f,direct?Alloy:Rubber,.005f,rake);
                if(direct)
                {
                    Detail(t,"Slave bracket",x,.337f,.819f,.064f,.092f,.019f,Frame,.006f,-12);
                    Round(t,"Push rod",x,.372f,.76f,.011f,.144f,Alloy);
                    for(int k=0;k<4;k++)
                    {
                        float z=.728f+k*.019f;
                        Round(t,"Elastomer",x,.372f,z,.034f,.015f,i==0?Webbing:Rubber);
                        Round(t,"Spacer",x,.372f,z+.009f,.038f,.003f,Frame);
                    }
                    Round(t,"Preload",x,.372f,.835f,.026f,.018f,Alloy);
                    for(int s=-1;s<=1;s+=2)
                        Round(lever,"Adjuster",x+s*.026f,.372f,.707f,.016f,.021f,Alloy,0,90);
                }
                else
                    Detail(t,"Return housing",x,.321f,.776f,.066f,.065f,.097f,Leather,.011f,-12);

                int rows=i==1?7:5;
                for(int j=0;j<rows;j++)
                {
                    float offset=(j-(rows-1)*.5f)*.019f;
                    float py=y+offset*.9563f-.0024f;
                    float pz=.666f-offset*.2924f;
                    if(direct)
                    {
                        for(int col=-1;col<=1;col++)
                        {
                            float px=x+col*width*.287f;
                            bool screw=col==0 && (j==0 || j==rows-1);
                            Round(lever,"Recess",px,py,pz,screw?.013f:.010f,.005f,Shell,73);
                            if(screw) Round(lever,"Countersunk",px,py-.001f,pz-.002f,.008f,.004f,Alloy,73);
                        }
                    }
                    else Detail(lever,"Anti slip",x,py,pz,width-.012f,.009f,.006f,Suede,.002f,rake);
                }
                if(i>=0) Batch(lever,(direct?"D1 ":"S1 ")+lever.parent.name);
            }
        }

        void Motor(Transform rig)
        {
            Detail(rig,"Drive core",0,.913f,.216f,.197f,.145f,.276f,Shell,.021f);
            foreach(float z in new[]{.081f,.351f})
            {
                Detail(rig,"End bell",0,.913f,z,.22f,.155f,.024f,Anodized,.012f);
                foreach(int side in new[]{-1,1})
                foreach(float y in new[]{.857f,.966f})
                {
                    float outer=z<.2f?-.013f:.013f;
                    Round(rig,"Housing screw",side*.087f,y,z+outer,.012f,.005f,Alloy);
                    Round(rig,"Housing recess",side*.087f,y,z+1.22f*outer,.006f,.002f,Rubber);
                }
            }
            for(int k=-4;k<=4;k++)
            {
                Detail(rig,"Heat sink",k*.019f,.99f,.216f,.006f,.017f,.241f,Anodized,.002f);
                if(Mathf.Abs(k)>3) continue;
                foreach(int side in new[]{-1,1})
                    Detail(rig,"Heat sink",side*.103f,.913f+k*.016f,.216f,.015f,.006f,.243f,Anodized,.002f);
            }
            Round(rig,"Drive shaft",0,.912f,.061f,.135f,.036f,Rubber);
            Round(rig,"Clamp",0,.912f,.027f,.106f,.018f,Trim);
            Round(rig,"Quick release",0,.912f,.013f,.09f,.15f,Alloy);
            Round(rig,"Power connector",.082f,.913f,.371f,.028f,.029f,Rubber);
            for (int k=0;k<11;k++)
                Detail(rig,"Rev light",(k-5)*.013f,.981f,.068f,.009f,.006f,.004f,k<5?Ice:k<8?Warm:Accent);
        }
    }
}
