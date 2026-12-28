using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Club
{
    public sealed partial class ClubRoom
    {
        const string Jacket="224651", Cuff="142933", Jeans="384457", Stitch="D7D5BD";

        static Vector3 Point(BinaryReader file) =>
            new Vector3(file.ReadSingle(),file.ReadSingle(),file.ReadSingle());

        // Converter supplies bind joints in metres. Match the direction and scale convention in DriverPose.Bone.
        static Matrix4x4 Bind(int index,Vector3 pivot,Vector3 end,Vector3 thumb)
        {
            var q=Quaternion.identity;
            var scale=Vector3.one;
            if(index>=2 && index<14)
            {
                int part=(index-2)%6;
                if(part==2) q=Quaternion.LookRotation(pivot-end,thumb-pivot);
                else if(part!=5)
                {
                    var delta=end-pivot;
                    q=Quaternion.FromToRotation(Vector3.up,delta);
                    float length=part==0?.299f:part==1?.265f:part==3?.45f:.425f;
                    scale.y=delta.magnitude/length;
                }
            }
            return Matrix4x4.TRS(pivot,q,scale).inverse;
        }

        readonly Vector3[] fingerTips=new Vector3[30];

        Mesh Pilot(string model)
        {
            if(models.TryGetValue(model,out var cached)) return cached;
            using var file=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Pilot/"+model).bytes));
            if(file.ReadInt32()!=0x50494c32) throw new InvalidDataException("Pilot stream version");
            var bind=new Matrix4x4[46];
            for(int i=0;i<bind.Length;i++)
            {
                var pivot=Point(file);
                var end=Point(file);
                bind[i]=Bind(i,pivot,end,Point(file));
                if(i>=16) fingerTips[i-16]=end;
            }
            var vertices=new List<Vector3>();
            var normals=new List<Vector3>();
            var uv=new List<Vector2>();
            var links=new List<BoneWeight>();
            int skinCount=0;
            var triangles=new int[6][];
            for(int part=0;part<triangles.Length;part++)
            {
                int offset=vertices.Count, count=file.ReadInt32();
                for(int i=0;i<count;i++)
                {
                    vertices.Add(Point(file));
                    normals.Add(Point(file));
                    uv.Add(new Vector2(file.ReadSingle(),file.ReadSingle()));
                    links.Add(new BoneWeight {
                        boneIndex0=file.ReadByte(), boneIndex1=file.ReadByte(),
                        boneIndex2=file.ReadByte(), boneIndex3=file.ReadByte(),
                        weight0=file.ReadSingle(), weight1=file.ReadSingle(),
                        weight2=file.ReadSingle(), weight3=file.ReadSingle()
                    });
                }
                if(part==0) skinCount=count;
                var indices=triangles[part]=new int[file.ReadInt32()];
                for(int i=0;i<indices.Length;i++) indices[i]=offset+file.ReadInt32();
            }
            var mesh=new Mesh {name=model+" • MakeHuman hm08"};
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0,uv);
            mesh.bindposes=bind;
            mesh.boneWeights=links.ToArray();
            mesh.subMeshCount=triangles.Length;
            for(int i=0;i<triangles.Length;i++) mesh.SetTriangles(triangles[i],i);
            // Fold the lid margins toward each other around the eye centres in bind space.
            // Limit the morph to facial skin, preserving eye corners and the eyebrow mesh.
            var blink=new Vector3[vertices.Count];
            var eyeCentre=bind[15].inverse.MultiplyPoint3x4(Vector3.zero);
            for(int i=0;i<skinCount;i++)
            {
                var p=vertices[i];
                p.x=Mathf.Abs(p.x);
                var d=p-eyeCentre;
                float x=Mathf.InverseLerp(.017f,.009f,Mathf.Abs(d.x));
                float y=Mathf.InverseLerp(.016f,.005f,Mathf.Abs(d.y+.002f));
                float z=Mathf.InverseLerp(.007f,.013f,d.z);
                blink[i]=x*y*z*new Vector3(0,(-.0024f-d.y)*1.03f,.001f);
                // Start with relaxed lids. Keep the fully closed target unchanged.
                float rest=model=="Rider"?.31f:model=="Coach"?.26f:.19f;
                vertices[i]+=rest*blink[i];
                blink[i]*=1-rest;
            }
            mesh.SetVertices(vertices);
            mesh.AddBlendShapeFrame("Blink",100,blink,null,null);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            models.Add(model,mesh);
            return mesh;
        }

        Material Costume(string texture,string tint,float shine,bool cutout=false,bool normal=false)
        {
            string key="Pilot/"+texture;
            if(palette.TryGetValue(key+tint,out var cached)) return cached;
            var mat=new Material(shader) {name=key,color=Tint(tint)};
            mat.SetTexture("_BaseMap",Resources.Load<Texture2D>(key));
            mat.SetFloat("_Smoothness",shine);
            if(normal)
            {
                mat.SetTexture("_BumpMap",Resources.Load<Texture2D>(key.Replace("_diffuse","_normal")));
                mat.SetFloat("_BumpScale",.68f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if(texture.StartsWith("male_casualsuit"))
            {
                mat.SetTexture("_OcclusionMap",Resources.Load<Texture2D>(key.Replace("_diffuse","_ao")));
                mat.SetFloat("_OcclusionStrength",.78f);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            if(cutout)
            {
                mat.SetFloat("_Cull",0);
                mat.SetFloat("_AlphaClip",1);
                mat.SetFloat("_Cutoff",.24f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType","TransparentCutout");
                mat.renderQueue=2450;
            }
            palette.Add(key+tint,mat);
            return mat;
        }

        internal Transform Attendant(Vector3 position)
        {
            // Use the same fitted suit and skeleton, but never tint a visitor's shared material.
            var person=Customer(position,0);
            person.name="Attendant";
            var actor=person.GetComponent<DriverPose>();
            var uniform=actor.face.sharedMaterials;
            uniform[1]=Costume("male_casualsuit01_diffuse","6ED5CF",.13f,normal:true);
            actor.face.sharedMaterials=uniform;

            var kit=Group(actor.spine,"Service kit",Vector3.zero);
            // The chest follows the suit's bind-space slope. Three slashes echo the desk mark.
            Detail(kit,"Badge clip",-.084f,.412f,.15f,.025f,.034f,.013f,Dark,.004f,-18);
            Detail(kit,"Credential",-.084f,.37f,.16f,.091f,.059f,.009f,Stitch,.004f,-9);
            Detail(kit,"Badge stripe",-.084f,.349f,.169f,.09f,.009f,.002f,Trim,0,-9);
            Detail(kit,"Back patch",0,.372f,-.113f,.19f,.089f,.018f,Cuff,.008f);
            for(int i=-1;i<=1;i++)
            {
                Detail(kit,"Badge mark",-.084f+i*.015f,.375f,.165f,.009f,.029f,.003f,
                    i==1?Trim:Cuff,0,-9,19);
                Detail(kit,"Club mark",i*.033f,.372f,-.123f,.021f,.06f,.004f,
                    i==1?Trim:Stitch,0,0,-19);
            }
            Loft(kit,"Utility belt",Cuff,.78f,
                S(.066f,.353f,.257f,.026f),S(.069f,.362f,.27f,.026f),
                S(.11f,.362f,.27f,.026f),S(.113f,.353f,.257f,.026f));
            Detail(kit,"Belt clasp",0,.089f,.161f,.068f,.046f,.013f,Dark,.005f);
            Detail(kit,"Clasp release",0,.089f,.168f,.039f,.023f,.004f,Trim,.001f);
            // Flapped pouch and a capped pump bottle sit behind the hip, clear of the arm swing.
            Detail(kit,"Supply pouch",.098f,.046f,-.099f,.138f,.152f,.078f,Cuff,.017f,0,0,-16);
            Detail(kit,"Pocket flap",.103f,.074f,-.135f,.099f,.059f,.018f,Dark,.007f,0,0,-16);
            Detail(kit,"Pull tab",.105f,.037f,-.143f,.025f,.043f,.009f,Trim,.004f,0,0,-16);
            Round(kit,"Bottle",.146f,.113f,-.098f,.043f,.089f,Stitch,0);
            Round(kit,"Pump collar",.146f,.163f,-.098f,.028f,.017f,Dark,0);
            Detail(kit,"Pump",.14f,.178f,-.098f,.036f,.013f,.019f,Trim,.005f);
            Batch(kit,"Service kit");

            const string mint="67DEC9";
            if(!palette.ContainsKey(mint))
                Surface(Paint(mint),"scuba_suede",mint,Vector2.one,.34f,false);
            actor.cloth=Group(person,"Microfiber cloth",Vector3.zero);
            // A soft fold over the palm. Its local Y runs from the wrist to the fingers.
            Loft(actor.cloth,"Microfiber fold",mint,.54f,
                S(-.069f,.009f,.104f,0),S(-.064f,.02f,.124f,0),
                S(-.036f,.023f,.131f,.004f),S(.008f,.018f,.124f,-.005f),
                S(.055f,.021f,.137f,.003f),S(.084f,.015f,.121f,.008f),
                S(.088f,.006f,.116f,.008f));
            Cord(actor.cloth,"Fold hem",Jacket,.0026f,new(0,.083f,-.053f),
                new(.008f,.083f,-.042f),new(.008f,.083f,.046f),new(0,.083f,.068f));
            actor.OnStandby(0);
            return person;
        }

        internal Transform Customer(Vector3 position,int style)
        {
            style%=3;
            var person=Group(root,"Visitor",position);
            var driver=person.gameObject.AddComponent<DriverPose>();
            var bones=new Transform[46];
            driver.style=style;
            driver.spine=bones[0]=Group(person,"Spine",Vector3.zero);
            driver.head=bones[1]=Group(driver.spine,"Gaze",new Vector3(0,.66755f,.05083f));
            driver.eyes=new Transform[2];
            for(int i=0;i<2;i++)
            {
                int first=2+i*6;
                var side=i==0?".R":".L";
                Transform Joint(int n,string title) => bones[first+n]=Group(person,title+side,Vector3.zero);
                driver.limbs[i]=new DriverPose.Side {
                    upper=Joint(0,"Shoulder"),lower=Joint(1,"Forearm"),hand=Joint(2,"Palm"),
                    thigh=Joint(3,"Thigh"),shin=Joint(4,"Shin"),shoe=Joint(5,"Foot")
                };
                driver.eyes[i]=bones[14+i]=Group(driver.head,"Eye"+side,
                    new Vector3((2*i-1)*.02931f,.03887f,.08344f));
            }
            var mesh=Pilot(style==0?"Driver":style==1?"Rider":"Coach");
            var rest=mesh.bindposes;
            for(int i=0;i<2;i++)
            {
                var arm=driver.limbs[i];
                int hand=4+i*6;
                bones[hand]=arm.knuckles=Group(arm.hand,"Knuckles",Vector3.zero);
                for(int j=0;j<15;j++)
                {
                    int index=16+15*i+j;
                    var pivot=rest[hand].MultiplyPoint3x4(rest[index].inverse.MultiplyPoint3x4(Vector3.zero));
                    var end=rest[hand].MultiplyPoint3x4(fingerTips[index-16]);
                    var joint=bones[index]=Group(arm.knuckles,"Phalanx "+j,pivot);
                    // The finger's bind matrix is aligned to model space rather than the rotated palm.
                    arm.fingers[j]=new DriverPose.Finger(joint,pivot,end-pivot,rest[hand].rotation);
                }
            }
            driver.headphones=Headset(driver.head);
            if(style==2) Spectacles(driver.head);
            driver.Stride(0);
            var skin=person.gameObject.AddComponent<SkinnedMeshRenderer>();
            driver.face=skin;
            skin.sharedMesh=mesh;
            skin.rootBone=person;
            skin.bones=bones;
            skin.quality=SkinQuality.Bone4;
            skin.localBounds=new Bounds(Vector3.up*.94f,new Vector3(1.6f,2.1f,2.3f));
            skin.sharedMaterials=new[] {
                Costume(style==0?"young_lightskinned_male_diffuse":
                    style==1?"young_darkskinned_male_diffuse":"middleage_lightskinned_male_diffuse",
                    style==1?"FFF5F0":"F3D8C7",.17f),
                Costume(style==0?"male_casualsuit01_diffuse":
                    style==1?"male_casualsuit03_diffuse":"male_casualsuit05_diffuse","F3F8FF",.16f,normal:true),
                Costume("shoes04_diffuse","CCCCCC",.33f,normal:true),
                Costume(style==0?"short02_diffuse":style==1?"short01_diffuse":"short04_diffuse",
                    style==2?"E2C9B7":"A28A80",.12f,true),
                Costume(style==0?"eyebrow001":"eyebrow002",style==2?"BFAD98":"9D806D",.11f,true),
                Costume("brown_eye",style==1?"C3B9AB":"DED3C9",.47f)
            };
            return person;
        }
    }
}
