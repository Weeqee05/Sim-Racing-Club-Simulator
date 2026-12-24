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
            // The customer entrance slides in front of the wall on a top track.
            // The manager's collision plane stays at the property boundary.
            slidingDoor=Group(root,"Automatic door",Vector3.zero);
            foreach(float x in new[]{-1.647f,-.553f})
                Detail(root,"Door reveal",x,1.1f,-2.556f,.067f,2.2f,.272f,Frame,.007f);
            Detail(root,"Door header",-.56f,2.193f,-2.399f,2.253f,.112f,.147f,Dark,.01f);
            Detail(root,"Drive rail",-.56f,2.15f,-2.328f,2.24f,.014f,.02f,Alloy,.003f);
            Detail(root,"Sensor",-1.1f,2.202f,-2.318f,.143f,.053f,.053f,Rubber,.012f);
            Detail(root,"Sensor lamp",-1.1f,2.19f,-2.289f,.02f,.006f,.006f,Ice);
            Detail(root,"Threshold",-1.1f,.006f,-2.497f,1.144f,.012f,.188f,Alloy,.003f);
            Detail(slidingDoor,"Door leaf",-1.1f,1.081f,-2.434f,1.096f,2.137f,.031f,Frame,.007f);
            Detail(slidingDoor,"Glazing gasket",-1.1f,1.228f,-2.412f,.956f,1.739f,.014f,Rubber,.005f);
            Detail(slidingDoor,"Frosted glass",-1.1f,1.228f,-2.401f,.936f,1.72f,.009f,pane);
            Detail(slidingDoor,"Mid rail",-1.1f,.921f,-2.392f,.95f,.058f,.032f,Frame,.004f);
            Detail(slidingDoor,"Kick plate",-1.1f,.173f,-2.412f,1.042f,.276f,.011f,Alloy,.004f);
            Detail(slidingDoor,"Edge seal",-1.651f,1.075f,-2.428f,.018f,2.124f,.04f,Rubber,.005f);
            for(int i=-1;i<=1;i++)
                Detail(slidingDoor,"Frit",-1.1f+i*.069f,1.49f,-2.392f,.047f,.157f,.004f,
                    i==-1 ? Accent : Porcelain,.001f,0,15);
            Batch(slidingDoor,"Sliding pane");

            // A shallow, recessed vestibule keeps the first and last steps out of sight.
            Detail(root,"Lobby lintel",-1.56f,2.58f,-2.6f,4.88f,.84f,.2f,Wall);
            Detail(root,"Lobby left",-2.82f,1.08f,-2.6f,2.36f,2.16f,.2f,Wall);
            Detail(root,"Lobby right",.16f,1.08f,-2.6f,1.44f,2.16f,.2f,Wall);
            Detail(root,"Vestibule floor",-1.1f,-.051f,-3.62f,4.8f,.1f,2.25f,Tile);
            Detail(root,"Vestibule mat",-1.1f,.003f,-3.34f,1.345f,.007f,1.51f,Felt);
            Detail(root,"Vestibule soffit",-1.1f,2.45f,-3.62f,4.8f,.1f,2.25f,Cloth);
            foreach(float x in new[]{-3.475f,1.275f})
                Detail(root,"Return wall",x,1.2f,-3.62f,.05f,2.4f,2.25f,Wall);
            Detail(root,"Lobby masonry",-1.1f,1.2f,-4.7f,4.8f,2.4f,.084f,Brick);
            Detail(root,"Lobby skirting",-1.1f,.09f,-4.64f,4.8f,.18f,.043f,Frame);
            Detail(root,"Lobby cove",-1.1f,2.37f,-4.41f,4.64f,.05f,.051f,Warm);
            Detail(root,"Lobby bumper",-1.1f,.746f,-4.637f,4.8f,.105f,.047f,Oak,.005f);
            // Grazing light picks up the panel relief and catches the approaching face.
            Detail(root,"Entry baseboard",-2.82f,.068f,-2.479f,2.36f,.136f,.042f,Frame,.005f);
            Detail(root,"Entry lining",-2.823f,1.236f,-2.483f,2.292f,2.182f,.034f,Counter,.008f);
            Detail(root,"Entry valance",-2.832f,2.357f,-2.417f,2.326f,.067f,.168f,Dark,.005f);
            Detail(root,"Entry strip",-2.832f,2.318f,-2.366f,2.273f,.012f,.026f,Warm);
            Spot("Entry wash",new Vector3(-2.78f,2.265f,-2.232f),new Vector3(-2.78f,.91f,-2.477f),"FFDFC1",1.62f,124,false);
            Spot("Lobby wash",new Vector3(-1.1f,2.326f,-4.11f),new Vector3(-1.1f,.9f,-4.65f),"FFE5CB",3.8f,115,false);
            Spot("Lobby fill",new Vector3(-1.43f,2.165f,-2.19f),new Vector3(-1.1f,1.12f,-3.42f),"F8E8DB",1.72f,110,false);
        }

        Transform slidingDoor;
        float slide;
        internal void SlideEntrance(bool open,float dt)
        {
            slide=Mathf.MoveTowards(slide,open?1:0,dt/(open ? .54f : .85f));
            slidingDoor.localPosition=Vector3.right*(1.111f*Mathf.SmoothStep(0,1,slide));
        }

        void Lounge()
        {
            // Recess the chairs behind the original collision line, preserving the visitor route at -1.75 m.
            Box(root,"Entry", -1.56f,1.5f,-2.6f,4.88f,3,.2f,Wall).GetComponent<Renderer>().enabled=false;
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
