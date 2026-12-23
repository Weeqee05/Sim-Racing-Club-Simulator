using System.IO;
using UnityEngine;

namespace Club
{
    public sealed partial class ClubRoom
    {
        // Static Poly Haven meshes retain their source UV seams, normals and metre units.
        Mesh FurnitureMesh(string key)
        {
            if(models.TryGetValue(key,out var result)) return result;
            using var stream=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Furniture/"+key).bytes));
            int count=stream.ReadInt32();
            var faces=new int[stream.ReadInt32()];
            var positions=new Vector3[count];
            var normals=new Vector3[count];
            var uv=new Vector2[count];
            for(int i=0;i<count;i++)
            {
                positions[i]=Point(stream);
                normals[i]=Point(stream);
                uv[i]=new Vector2(stream.ReadSingle(),stream.ReadSingle());
            }
            for(int i=0;i<faces.Length;i++) faces[i]=stream.ReadInt32();
            result=new Mesh {name=key,vertices=positions,normals=normals,uv=uv,triangles=faces};
            result.RecalculateTangents();
            result.RecalculateBounds();
            models.Add(key,result);
            return result;
        }

        void Furniture(string key,Vector3 position,Vector3 size,string tint,float gloss,float angle=0)
        {
            if(!palette.TryGetValue(key,out var material))
            {
                material=new Material(shader) {name=key,color=Tint(tint),enableInstancing=true};
                string path="Furniture/"+key;
                material.SetTexture("_BaseMap",Resources.Load<Texture2D>(path+"_diff_1k"));
                material.SetTexture("_BumpMap",Resources.Load<Texture2D>(path+"_nor_gl_1k"));
                material.SetFloat("_BumpScale",.75f);
                material.SetFloat("_Smoothness",gloss);
                material.EnableKeyword("_NORMALMAP");
                palette.Add(key,material);
            }
            var item=Group(root,key,position);
            item.localRotation=Quaternion.Euler(0,angle,0);
            item.localScale=size;
            item.gameObject.AddComponent<MeshFilter>().sharedMesh=FurnitureMesh(key);
            item.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        }

        Texture2D daylight;

        void EntryDoor()
        {
            const string pane="627385";
            // A satin privacy pane diffuses the exterior. Sky above, shaded street below.
            var glass=Paint(pane);
            daylight=new Texture2D(4,64,TextureFormat.RGBA32,true,true)
                {name="Transmitted daylight",wrapMode=TextureWrapMode.Clamp};
            for(int row=0;row<64;row++)
            {
                float h=row/63f;
                var tint=Color.Lerp(Tint("897A6B").linear,Tint("B3CDE3").linear,
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(.34f,.83f,h)));
                for(int x=0;x<4;x++) daylight.SetPixel(x,row,tint*(.46f+.83f*h));
            }
            daylight.Apply(true,true);
            glass.EnableKeyword("_EMISSION");
            glass.SetTexture("_EmissionMap",daylight);
            glass.SetColor("_EmissionColor",Color.white);
            glass.SetFloat("_Smoothness",.55f);
            Detail(root,"Door lining",-1.1f,1.11f,-2.476f,1.159f,2.22f,.047f,Dark,.006f);
            Detail(root,"Door leaf",-1.1f,1.09f,-2.444f,1.055f,2.16f,.029f,Frame,.007f);
            Detail(root,"Glazing gasket",-1.1f,1.228f,-2.424f,.933f,1.739f,.014f,Rubber,.005f);
            Detail(root,"Frosted glass",-1.1f,1.228f,-2.416f,.913f,1.72f,.009f,pane);
            Detail(root,"Mid rail",-1.1f,.921f,-2.405f,.936f,.066f,.035f,Frame,.004f);
            Detail(root,"Kick plate",-1.1f,.173f,-2.425f,1.014f,.276f,.011f,Alloy,.004f);
            Detail(root,"Threshold",-1.1f,.009f,-2.43f,1.144f,.018f,.122f,Alloy,.004f);
            foreach(float y in new[]{.776f,1.406f})
                Round(root,"Standoff",-1.591f,y,-2.381f,.024f,.116f,Alloy);
            Round(root,"Door pull",-1.591f,1.091f,-2.332f,.031f,.704f,Alloy,0);
            foreach(float y in new[]{.266f,1.088f,1.941f})
                Round(root,"Hinge",-.565f,y,-2.421f,.026f,.124f,Alloy,0);
            Detail(root,"Closer",-.768f,2.121f,-2.401f,.264f,.062f,.067f,Dark,.009f);
            Detail(root,"Slide channel",-.923f,2.191f,-2.406f,.537f,.026f,.027f,Frame,.004f);
        }

        void Lounge()
        {
            // Recess the chairs behind the original collision line, preserving the visitor route at -1.75 m.
            Box(root,"Entry", -1.56f,1.5f,-2.6f,4.88f,3,.2f,Wall);
            Box(root,"Return wall",3.56f,1.5f,-2.6f,.88f,3,.2f,Wall);
            Box(root,"Gallery",2,2.055f,-2.6f,2.24f,1.89f,.2f,Wall);
            Detail(root,"Niche",2,.555f,-2.849f,2.24f,1.11f,.052f,Oak);
            Detail(root,"Niche floor",2,-.014f,-2.664f,2.24f,.028f,.336f,Tile);
            Detail(root,"Soffit",2,1.111f,-2.663f,2.24f,.043f,.342f,Oak);
            Detail(root,"Reading strip",2,1.087f,-2.626f,2.13f,.006f,.012f,Warm);
            for(int i=-1;i<=1;i+=2)
            {
                Detail(root,"Reveal",2+1.111f*i,.555f,-2.643f,.032f,1.11f,.377f,Oak,.005f);
                Detail(root,"Reveal trim",2+1.111f*i,.555f,-2.451f,.017f,1.11f,.01f,Brass,.003f);
            }
            Detail(root,"West panel",.262f,.566f,-2.476f,1.236f,1.13f,.041f,Oak);
            Detail(root,"East panel",3.53f,.566f,-2.476f,.82f,1.13f,.041f,Oak);
            for(int i=-1;i<=1;i++)
            {
                var origin=new Vector3(2+.702f*i,.002f,-2.352f);
                var size=new Vector3(.785f,.85f,.765f);
                Furniture("modern_arm_chair_01_legs",origin,size,"F8DDC0",.3f);
                Furniture("modern_arm_chair_01_pillow",origin,size,"FFF3E9",.42f);
                var seat=Group(root,"Lounge seat",new Vector3(origin.x,.32f,-2.404f));
                seat.gameObject.AddComponent<BoxCollider>().size=new Vector3(.65f,.64f,.746f);
            }
            Spot("Lounge bounce",new Vector3(2,1.044f,-2.455f),new Vector3(2,.352f,-2.67f),"FFCB96",.085f,128,false);
        }
    }
}
