using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Club
{
    public sealed partial class ClubRoom
    {
        // Static receivers use a single local mesh per assembly. No depth prepass,
        // camera filter or additional shadow-casting lights are required.
        sealed class Contacts
        {
            readonly List<Vector3> vertices=new();
            readonly List<Vector2> offsets=new();
            readonly List<Vector4> profiles=new();
            readonly List<Color32> colors=new();
            readonly List<int> indices=new();

            public void Patch(float x,float y,float z,float width,float depth,
                float radius,float falloff,float amount)
            {
                float w=width*.5f, d=depth*.5f;
                var profile=new Vector4(w-radius,d-radius,radius,falloff);
                int start=vertices.Count;
                for(int i=0;i<4;i++)
                {
                    var p=new Vector2((i<2?-1:1)*(w+falloff), (i==1||i==2?1:-1)*(d+falloff));
                    vertices.Add(new Vector3(x+p.x,y,z+p.y));
                    offsets.Add(p);
                    profiles.Add(profile);
                    colors.Add(new Color32(255,255,255,(byte)(amount*255)));
                }
                indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }

            public Mesh Bake(string key)
            {
                var mesh=new Mesh{name=key};
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,offsets);
                mesh.SetUVs(1,profiles);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices,0);
                return mesh;
            }
        }

        void PlaceContacts(Transform parent,string key,Contacts contacts)
        {
            if(!palette.TryGetValue("Contact",out var material))
            {
                material=new Material(Resources.Load<Shader>("Contact")){name="Contact"};
                palette.Add("Contact",material);
            }
            if(!models.TryGetValue(key,out var mesh))
            {
                mesh=contacts.Bake(key);
                models.Add(key,mesh);
            }
            var obj=Group(parent,key,Vector3.zero).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }

        void RigContacts(Transform rig)
        {
            var c=new Contacts();
            c.Patch(0,.007f,0,.97f,1.96f,.018f,.084f,.62f);
            // Rubber mat top is at 19.5 mm. Layer the broad seat shadow and sharp foot contacts.
            c.Patch(0,.0204f,-.45f,.45f,.51f,.18f,.25f,.55f);
            c.Patch(0,.0204f,.65f,.45f,.31f,.12f,.18f,.45f);
            foreach(float x in new[]{-.305f,.305f})
            {
                c.Patch(x,.0204f,0,.074f,1.77f,.035f,.114f,.58f);
                foreach(float z in new[]{-.78f,.78f})
                    c.Patch(x,.0204f,z,.087f,.087f,.0435f,.06f,.83f);
            }
            foreach(float z in new[]{-.78f,-.26f,.75f})
                c.Patch(0,.0204f,z,.518f,.061f,.029f,.093f,.32f);
            // Under the sliding rails and between the pedals and tower, away from the mat edge.
            foreach(float x in new[]{-.194f,.194f})
                c.Patch(x,.0204f,-.47f,.046f,.51f,.02f,.12f,.36f);
            c.Patch(.304f,.0204f,.683f,.155f,.411f,.052f,.09f,.54f);
            PlaceContacts(rig,"Station contacts",c);
        }

        void FloorContacts()
        {
            var c=new Contacts();
            // Tile, lounge recess, planter and the milled base of the service counter.
            for(int i=-1;i<=1;i++)
            {
                float x=2+.702f*i;
                c.Patch(x,.002f,-2.352f,.48f,.51f,.16f,.275f,.66f);
                foreach(float side in new[]{-.266f,.266f})
                    c.Patch(x+side,.002f,-2.352f,.041f,.61f,.02f,.115f,.59f);
            }
            var planter=new Contacts();
            planter.Patch(3.62f,.002f,-2.137f,.29f,.29f,.145f,.225f,.84f);
            PlaceContacts(eastFinish,"Planter contact",planter);
            c.Patch(-2.78f,.002f,-.658f,2.05f,.735f,.02f,.187f,.75f);
            c.Patch(-2.72f,.002f,1.33f,1.21f,1.17f,.01f,.13f,.71f);
            c.Patch(1.5f,.002f,.25f,4.49f,3.49f,.006f,.05f,.46f);
            // Each contact must end inside its receiver, even at grazing camera angles.
            c.Patch(-2.61f,.881f,-.789f,.824f,.379f,.006f,.023f,.62f);
            c.Patch(-2.7f,.887f,-.61f,.28f,.181f,.014f,.045f,.69f);
            c.Patch(-2.71f,.887f,-.893f,.38f,.137f,.008f,.029f,.78f);
            c.Patch(-2.39f,.887f,-.863f,.056f,.105f,.027f,.043f,.71f);
            c.Patch(-3.352f,.881f,-.759f,.158f,.158f,.079f,.047f,.63f);
            c.Patch(-1.984f,.881f,-.701f,.113f,.113f,.0565f,.087f,.82f);
            c.Patch(-2.917f,1.897f,-.113f,.185f,.158f,.075f,.057f,.68f);
            c.Patch(-2.494f,1.897f,-.113f,.104f,.093f,.02f,.064f,.69f);
            c.Patch(-2.077f,1.9f,-.117f,.091f,.091f,.0455f,.059f,.78f);
            PlaceContacts(root,"Room contacts",c);
        }
    }
}
