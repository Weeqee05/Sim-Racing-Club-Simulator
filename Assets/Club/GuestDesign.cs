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

        Mesh Pilot()
        {
            if(models.TryGetValue("Pilot",out var cached)) return cached;
            using var file=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Pilot/Driver").bytes));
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
                var indices=triangles[part]=new int[file.ReadInt32()];
                for(int i=0;i<indices.Length;i++) indices[i]=offset+file.ReadInt32();
            }
            var mesh=new Mesh {name="Pilot • MakeHuman hm08"};
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0,uv);
            mesh.bindposes=bind;
            mesh.boneWeights=links.ToArray();
            mesh.subMeshCount=triangles.Length;
            for(int i=0;i<triangles.Length;i++) mesh.SetTriangles(triangles[i],i);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            models.Add("Pilot",mesh);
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
            if(cutout)
            {
                mat.SetFloat("_Cull",0);
                mat.SetFloat("_AlphaClip",1);
                mat.SetFloat("_Cutoff",.32f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType","TransparentCutout");
                mat.renderQueue=2450;
            }
            palette.Add(key+tint,mat);
            return mat;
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
            var mesh=Pilot();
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
            driver.Stride(0);
            var skin=person.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;
            skin.rootBone=person;
            skin.bones=bones;
            skin.quality=SkinQuality.Bone4;
            skin.localBounds=new Bounds(Vector3.up*.94f,new Vector3(1.6f,2.1f,2.3f));
            skin.sharedMaterials=new[] {
                Costume("young_lightskinned_male_diffuse",style==0?"FFE5D3":style==1?"B37D62":"FFEFE5",.24f),
                Costume("male_casualsuit01_diffuse",style==0?"F3F8FF":style==1?"92BDB6":"F2B4A8",.13f,normal:true),
                Costume("shoes04_diffuse","CCCCCC",.33f,normal:true),
                Costume("short02_diffuse",style==2?"E7AF84":"9B7E71",.18f,true),
                Costume("eyebrow001","755743",.11f,true),
                Costume("brown_eye","FFFFFF",.56f)
            };
            return person;
        }
    }
}
