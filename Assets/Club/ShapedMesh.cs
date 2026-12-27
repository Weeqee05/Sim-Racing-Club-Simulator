using System.Collections.Generic;
using UnityEngine;

namespace Club
{
    public sealed partial class ClubRoom
    {
        // Cross-sections in metres. The positive Z edge faces the driver on the seat.
        readonly struct Slice
        {
            internal readonly float y, radiusX, radiusZ, z, wing;
            public Slice(float height, float width, float depth, float centre, float rise)
            {
                y=height; radiusX=width*.5f; radiusZ=depth*.5f; z=centre; wing=rise;
            }
        }

        static Slice S(float y,float w,float d,float z=0,float wing=0) => new Slice(y,w,d,z,wing);
        readonly Dictionary<string,Mesh> models = new Dictionary<string,Mesh>();

        static Transform Group(Transform parent,string label,Vector3 local)
        {
            var node=new GameObject(label).transform;
            node.SetParent(parent,false);
            node.localPosition=local;
            return node;
        }

        Transform Part(Transform parent,string label,Mesh mesh,string finish)
        {
            var node=Group(parent,label,Vector3.zero);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(finish);
            return node;
        }

        static float Curve(float a,float power) => Mathf.Sign(a)*Mathf.Pow(Mathf.Abs(a),power);

        Transform Loft(Transform parent,string key,string finish,float power,params Slice[] sections)
        {
            if (!models.TryGetValue(key,out var model))
            {
                const int count=32;
                int stride=count+1;
                int length=sections.Length;
                var vertices=new Vector3[length*stride];
                var uv=new Vector2[vertices.Length];
                var faces=new List<int>();
                for (int k=0;k<length;k++)
                {
                    var p=sections[k];
                    for (int j=0;j<=count;j++)
                    {
                        int a=k*stride+j;
                        float rad=(j%count)*Mathf.PI*2/count;
                        float x=Curve(Mathf.Sin(rad),power);
                        vertices[a]=new Vector3(p.radiusX*x,p.y,
                            p.z+p.radiusZ*Curve(Mathf.Cos(rad),power)+p.wing*x*x);
                        // A closed top cap has no vertical span in perimeter coordinates.
                        // Lay out the cushion cloth across the seat instead of pinching it at the seam.
                        uv[a]=finish==SeatWeave ? new Vector2(vertices[a].x+.5f,
                            (vertices[a].z+vertices[a].y)*1.6f) :
                            new Vector2((float)j/count,(float)k/(length-1));
                        if (j==0 || k==0) continue;
                        faces.AddRange(new[]{a-stride-1,a-stride,a,a-stride-1,a,a-1});
                    }
                }
                int last=(length-1)*stride;
                for (int j=1;j<count-1;j++)
                    faces.AddRange(new[]{0,j+1,j,last,last+j,last+j+1});
                model=new Mesh {name=key,vertices=vertices,uv=uv,triangles=faces.ToArray()};
                model.RecalculateNormals();
                var normals=model.normals;
                for (int i=0;i<vertices.Length;i+=stride)
                    normals[i]=normals[i+count]=(normals[i]+normals[i+count]).normalized;
                model.normals=normals;
                model.RecalculateTangents();
                models.Add(key,model);
            }
            return Part(parent,key,model,finish);
        }

        // Smooth, non-planar sweep, parallel transport prevents twists through tight bends.
        void Cord(Transform parent,string key,string finish,float radius,params Vector3[] path)
        {
            if (!models.TryGetValue(key,out var mesh))
            {
                const int sides=8;
                var points=new List<Vector3>();
                var tex=new List<Vector2>();
                var triangles=new List<int>();
                var axis=Vector3.up;
                for (int i=0;i<path.Length;i++)
                {
                    var forward=(path[Mathf.Min(i+1,path.Length-1)]-path[Mathf.Max(0,i-1)]).normalized;
                    if (Mathf.Abs(Vector3.Dot(axis,forward))>.99f) axis=Vector3.right;
                    if (Mathf.Abs(Vector3.Dot(axis,forward))>.99f) axis=Vector3.forward;
                    var right=Vector3.Cross(axis,forward).normalized;
                    axis=Vector3.Cross(forward,right);
                    for (int j=0;j<sides;j++)
                    {
                        float a=j*Mathf.PI*2/sides;
                        points.Add(path[i]+radius*(right*Mathf.Cos(a)+axis*Mathf.Sin(a)));
                        tex.Add(new Vector2((float)j/sides,(float)i/(path.Length-1)));
                        if (i==0) continue;
                        int m=i*sides+j,n=i*sides+(j+1)%sides;
                        triangles.AddRange(new[]{m-sides,n-sides,n,m-sides,n,m});
                    }
                }
                mesh=new Mesh {name=key};
                mesh.SetVertices(points);
                mesh.SetUVs(0,tex);
                mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                models.Add(key,mesh);
            }
            Part(parent,key,mesh,finish);
        }

        // Share one combined mesh per finish across all stations. Moving parts have their own root.
        // Map the combined walls and floor in metres. A narrow slat gets only its share
        // of the grain and adjacent tiles no longer sample an identical square.
        static void FitSurface(Mesh mesh)
        {
            var p=mesh.vertices;
            var normals=mesh.normals;
            var uv=new Vector2[p.Length];
            for(int i=0;i<p.Length;i++)
            {
                var n=normals[i];
                float x=Mathf.Abs(n.x),y=Mathf.Abs(n.y),z=Mathf.Abs(n.z);
                uv[i]=y>x && y>z ? new Vector2(p[i].x,p[i].z) :
                    x>z ? new Vector2(p[i].z,p[i].y) : new Vector2(p[i].x,p[i].y);
            }
            mesh.uv=uv;
            mesh.RecalculateTangents();
        }

        void Batch(Transform group,string family)
        {
            var pieces=new Dictionary<Material,List<CombineInstance>>();
            foreach (var filter in group.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.transform.parent!=group || filter.transform.childCount!=0) continue;
                // Keep colliders and interactables on their original objects.
                if (filter.TryGetComponent<Collider>(out var shape) && shape.enabled) continue;
                var renderer=filter.GetComponent<MeshRenderer>();
                var finish=renderer.sharedMaterial;
                if (!pieces.TryGetValue(finish,out var items))
                    pieces[finish]=items=new List<CombineInstance>();
                items.Add(new CombineInstance {mesh=filter.sharedMesh,
                    transform=group.worldToLocalMatrix*filter.transform.localToWorldMatrix});
                filter.gameObject.SetActive(false);
                // Clones made before end-of-frame must not inherit retired geometry.
                if (group!=root) filter.transform.SetParent(root,false);
                Object.Destroy(filter.gameObject);
            }
            foreach (var set in pieces)
            {
                string key=family+" "+set.Key.name;
                if (!models.TryGetValue(key,out var mesh))
                {
                    mesh=new Mesh {name=key};
                    mesh.CombineMeshes(set.Value.ToArray());
                    if(set.Key.name==Oak || set.Key.name==Tile || set.Key.name==Brick ||
                        set.Key.name==Counter || set.Key.name==Felt || (group==root && set.Key.name==Cloth))
                        FitSurface(mesh);
                    models.Add(key,mesh);
                }
                var node=Group(group,key,Vector3.zero);
                node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=set.Key;
            }
        }
    }
}
