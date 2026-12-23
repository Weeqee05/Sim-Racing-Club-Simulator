using System.Collections.Generic;
using UnityEngine;

namespace Club
{
    public sealed partial class ClubRoom
    {
        // Original lettering. Sweep a milled acrylic section along each stroke in cap-height units.
        // The dark edge band and the inset diffuser use independent normals to keep the face flat.
        const string Opal="E9E7DC";
        void Wordmark()
        {
            const float height=.307f, radius=.086f;
            var line=new List<Vector2>();
            var faces=new List<Vector3>();
            var sides=new List<Vector3>();
            var caps=new List<int>();
            var walls=new List<int>();
            void Start(float x,float y)
            {
                line.Clear();
                line.Add(new Vector2(x,y));
            }
            void To(float x,float y) => line.Add(new Vector2(x,y));
            void Bend(float ax,float ay,float bx,float by,float cx,float cy)
            {
                var p=line[line.Count-1];
                for(int i=1;i<=18;i++)
                {
                    float t=i/18f,u=1-t;
                    line.Add(u*u*u*p+3*u*u*t*new Vector2(ax,ay)+
                        3*u*t*t*new Vector2(bx,by)+t*t*t*new Vector2(cx,cy));
                }
            }
            void Quad(bool face,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                var target=face?faces:sides;
                var index=face?caps:walls;
                int s=target.Count;
                target.Add(a); target.Add(b); target.Add(c); target.Add(d);
                index.Add(s);index.Add(s+1);index.Add(s+2);
                index.Add(s);index.Add(s+2);index.Add(s+3);
            }
            void Stroke(float start)
            {
                Vector3[] prev=null;
                for(int i=0;i<line.Count;i++)
                {
                    var p=line[i];
                    var a=(p-line[Mathf.Max(0,i-1)]).normalized;
                    var b=(line[Mathf.Min(i+1,line.Count-1)]-p).normalized;
                    var dir=(a+b).normalized;
                    var n=new Vector2(-dir.y,dir.x)/Mathf.Max(.46f,Vector2.Dot(dir,i>0?a:b));
                    Vector3 Point(float offset,float z)
                    {
                        var q=p+offset*n;
                        return new Vector3(.927f+height*(start+q.x+q.y*.145f),1.904f+height*q.y,2.383f+z);
                    }
                    var next=new[]{Point(radius,.056f),Point(radius,.003f),
                        Point(radius-.009f,0),Point(-radius+.009f,0),
                        Point(-radius,.003f),Point(-radius,.056f)};
                    if(prev!=null)
                    {
                        for(int k=0;k<6;k++)
                        {
                            int l=(k+1)%6;
                            Quad(k==2,prev[k],next[k],next[l],prev[l]);
                        }
                    }
                    else Quad(false,next[0],next[1],next[4],next[5]);
                    prev=next;
                }
                Quad(false,prev[5],prev[4],prev[1],prev[0]);
            }

            Start(.682f,.914f);To(.289f,.914f);
            Bend(.021f,.914f,.02f,.503f,.289f,.503f);
            To(.47f,.503f);Bend(.751f,.503f,.751f,.086f,.47f,.086f);
            To(.054f,.086f);Stroke(0);
            Start(.085f,0);To(.085f,1);Stroke(.873f);
            Start(.086f,0);To(.086f,.914f);To(.158f,.914f);To(.467f,.379f);
            To(.776f,.914f);To(.848f,.914f);To(.848f,0);Stroke(1.232f);

            Start(.71f,.913f);To(.403f,.913f);
            Bend(.185f,.913f,.093f,.823f,.093f,.588f);
            To(.093f,.414f);Bend(.093f,.183f,.185f,.087f,.403f,.087f);
            To(.71f,.087f);Stroke(2.75f);
            Start(.086f,1);To(.086f,.086f);To(.658f,.086f);Stroke(3.63f);
            Start(.086f,1);To(.086f,.379f);Bend(.086f,.158f,.168f,.086f,.392f,.086f);
            Bend(.616f,.086f,.699f,.158f,.699f,.379f);To(.699f,1);Stroke(4.40f);
            Start(.086f,0);To(.086f,1);Stroke(5.371f);
            Start(.085f,.914f);To(.475f,.914f);Bend(.747f,.914f,.747f,.518f,.47f,.518f);
            To(.085f,.518f);Stroke(5.371f);
            Start(.431f,.518f);Bend(.784f,.518f,.784f,.086f,.472f,.086f);
            To(.085f,.086f);Stroke(5.371f);

            void Mount(string name,List<Vector3> vertices,List<int> indices,string finish)
            {
                var mesh=new Mesh {name=name};
                mesh.SetVertices(vertices);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                models.Add(name,mesh);
                Part(root,name,mesh,finish);
            }
            Mount("Letter faces",faces,caps,Opal);
            Mount("Letter returns",sides,walls,"66676B");
        }
    }
}
