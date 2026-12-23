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

        // Separate finned housing, machined end plates and cable relief for the direct drive base.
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
