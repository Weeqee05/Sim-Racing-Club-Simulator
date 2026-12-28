using UnityEngine;
using UnityEngine.Rendering;

namespace Club
{
    public sealed partial class ClubRoom
    {
        internal void SetTimingDisplay(Transform mount,bool installed,bool direct)
        {
            if(!mount.TryGetComponent<TimingDisplay>(out var display))
            {
                if(!installed) return;
                display=mount.gameObject.AddComponent<TimingDisplay>();
                BuildTimingDisplay(mount,display);
            }
            display.kit.gameObject.SetActive(installed);
            // Lift clear of the D1 extrusion cap before turning in towards its wider screen.
            display.housing.localPosition=new Vector3(.365f,direct?.953f:.946f,.166f);
            display.housing.localRotation=Quaternion.Euler(direct?20:23,direct?28:24,0);
            if(!installed) display.Draw(0,false);
        }

        internal void AnimateTimingDisplay(Transform mount,float time,bool driving)
        {
            if(mount.TryGetComponent<TimingDisplay>(out var display) && display.kit.gameObject.activeSelf)
                display.Draw(time,driving);
        }

        void BuildTimingDisplay(Transform mount,TimingDisplay display)
        {
            var kit=display.kit=Group(mount,"T1",Vector3.zero);
            // Pick up the two M8 sockets on the right deck clamp, common to both rigs.
            Detail(kit,"Adapter plate",.359f,.81f,.234f,.009f,.068f,.087f,Frame,.004f,-9);
            foreach(float z in new[]{.207f,.259f})
            {
                Round(kit,"Captive washer",.365f,.81f,z,.022f,.004f,Alloy,0,90);
                Round(kit,"Socket head",.369f,.81f,z,.014f,.007f,Rubber,0,90);
            }
            Detail(kit,"Riser foot",.376f,.811f,.234f,.04f,.032f,.029f,Frame,.005f);
            Detail(kit,"Riser",.388f,.872f,.227f,.022f,.142f,.025f,Frame,.004f,-6);
            Detail(kit,"Channel",.4f,.872f,.227f,.002f,.086f,.01f,Rubber,0,-6);
            Round(kit,"Tilt barrel",.388f,.943f,.22f,.038f,.058f,Frame,0,90);
            Round(kit,"Pivot",.419f,.943f,.22f,.026f,.005f,Alloy,0,90);
            Round(kit,"Pivot socket",.422f,.943f,.22f,.011f,.002f,Rubber,0,90);
            Detail(kit,"Swivel",.384f,.943f,.207f,.044f,.028f,.039f,Rubber,.005f);
            // Strain relief and a service loop to the second USB port on the tower.
            Cord(kit,"T1 data lead",Rubber,.0036f,new(.429f,.934f,.168f),
                new(.451f,.934f,.19f),new(.449f,.919f,.213f),new(.426f,.884f,.236f),
                new(.402f,.847f,.247f),new(.383f,.791f,.262f),new(.369f,.697f,.301f),
                new(.364f,.637f,.364f),new(.375f,.618f,.423f),new(.388f,.618f,.497f));
            Detail(kit,"USB boot",.388f,.618f,.509f,.019f,.013f,.039f,Rubber,.004f);
            Detail(kit,"USB plug",.388f,.618f,.529f,.014f,.006f,.01f,Alloy,.001f);
            Detail(kit,"Cable clip",.389f,.848f,.241f,.039f,.012f,.026f,Rubber,.004f);
            Batch(kit,"T1 bracket");

            var head=display.housing=Group(kit,"Swivel head",Vector3.zero);
            Detail(head,"Back shell",0,0,.003f,.218f,.106f,.029f,Rubber,.01f);
            Detail(head,"Pivot pad",0,0,.021f,.071f,.053f,.024f,Frame,.007f);
            Detail(head,"USB-C boot",.058f,-.004f,.027f,.018f,.011f,.031f,Rubber,.004f);
            for(int i=0;i<6;i++)
                Detail(head,"Vent",-.078f+i*.006f,.003f,.018f,.003f,.041f,.002f,Frame);
            Detail(head,"Milled rim",0,0,-.01f,.22f,.108f,.011f,Frame,.005f);
            Detail(head,"Display glass",0,0,-.016f,.201f,.095f,.005f,Dark,.002f);
            foreach(int s in new[]{-1,1})
            {
                for(int j=-1;j<=1;j+=2)
                    Round(head,"Countersunk screw",s*.105f,j*.041f,-.016f,.006f,.002f,Rubber);
                Detail(head,"Thumb key",s*.105f,.009f,-.017f,.006f,.023f,.005f,s>0?Trim:Rubber,.002f);
                Detail(head,"Thumb key",s*.105f,-.017f,-.017f,.006f,.017f,.005f,Rubber,.002f);
            }
            Batch(head,"T1 housing");
            // No camera, texture uploads or auxiliary lights. The physical glass is common
            // to all units; each station has only one independent dynamic readout mesh.
            var screen=Group(head,"Telemetry",new Vector3(0,0,-.0196f)).gameObject;
            display.Initialize(screen,Paint(Opal),Paint(Ice),Paint(Accent));
        }
    }

    [DisallowMultipleComponent]
    public sealed class TimingDisplay : MonoBehaviour
    {
        internal Transform kit,housing;
        Mesh readout;
        // Fixed slots per ink. Unlit quads collapse to a point. Dimensions below are in mm.
        const int Capacity=48;
        readonly Vector3[] vertices=new Vector3[Capacity*3*4];
        static readonly byte[] Masks={63,6,91,79,102,109,125,7,127,111};
        int next,lastTick=int.MinValue;

        internal void Initialize(GameObject screen,Material white,Material blue,Material red)
        {
            readout=new Mesh {name="T1 live timing"};
            readout.MarkDynamic();
            readout.vertices=vertices;
            var normals=new Vector3[vertices.Length];
            System.Array.Fill(normals,Vector3.back);
            readout.normals=normals;
            readout.subMeshCount=3;
            var triangles=new int[Capacity*6];
            for(int i=0;i<Capacity;i++)
            {
                int v=i*4,t=i*6;
                triangles[t]=v; triangles[t+1]=v+1; triangles[t+2]=v+2;
                triangles[t+3]=v; triangles[t+4]=v+2; triangles[t+5]=v+3;
            }
            for(int i=0;i<3;i++) readout.SetTriangles(triangles,i,false,i*Capacity*4);
            readout.bounds=new Bounds(Vector3.zero,new Vector3(.2f,.094f,.003f));
            screen.AddComponent<MeshFilter>().sharedMesh=readout;
            var renderer=screen.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=new[]{white,blue,red};
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            Draw(0,false);
        }

        void Bar(float x,float y,float w,float h,float skew=0)
        {
            vertices[next++]=new Vector3(x,y,0)*.001f;
            vertices[next++]=new Vector3(x+skew,y+h,0)*.001f;
            vertices[next++]=new Vector3(x+w+skew,y+h,0)*.001f;
            vertices[next++]=new Vector3(x+w,y,0)*.001f;
        }

        void Digit(int value,float x,float y,float h)
        {
            int mask=Masks[value];
            float b=h*.115f,w=h*.56f,m=h*.5f;
            if((mask&1)!=0) Bar(x+b*.5f,y+h-b,w-b,b);
            if((mask&2)!=0) Bar(x+w-b,y+m+b*.24f,b,m-b);
            if((mask&4)!=0) Bar(x+w-b,y+b*.76f,b,m-b);
            if((mask&8)!=0) Bar(x+b*.5f,y,w-b,b);
            if((mask&16)!=0) Bar(x,y+b*.76f,b,m-b);
            if((mask&32)!=0) Bar(x,y+m+b*.24f,b,m-b);
            if((mask&64)!=0) Bar(x+b*.5f,y+m-b*.5f,w-b,b);
        }

        void Hundredths(int ticks,float y)
        {
            Digit(ticks/100,21,y,29);
            Bar(41,y,4,4);
            Digit(ticks/10%10,50,y,29);
            Digit(ticks%10,73,y,29);
        }

        internal void Draw(float time,bool driving)
        {
            int tick=driving?Mathf.FloorToInt(Mathf.Clamp(time,0,29.999f)*100):-1;
            if(tick==lastTick) return;
            lastTick=tick;
            System.Array.Clear(vertices,0,vertices.Length);
            next=0;
            if(!driving)
            {
                // Standby monogram. Do not leave the previous driver's result on the glass.
                Bar(-44,18,52,9,2);
                Bar(-28,-26,10,44,8);
                Bar(16,-26,11,53,10);
                Bar(12,12,10,15,13);
                next=Capacity*8;
                for(int i=0;i<3;i++) Bar(-74+i*9,-26,5,53,10);
            }
            else
            {
                // Same timebase, thresholds and scroll derivative as ClubPass.shader.
                int speed=Mathf.RoundToInt(168+37.8f*Mathf.Cos(1.48f*time));
                int gear=speed<149?4:speed<182?5:6;
                float rpm=Mathf.Clamp01(.62f+(speed-119-(gear-4)*32)*.011f);
                Digit(gear,-88,-36,63);
                Bar(-42,-38,1.4f,68);
                // Lap number and running lap time on the top line.
                Bar(-32,6,3,19);
                Bar(-29,6,8,3);
                Digit(1+tick/1000,-15,6,19);
                Bar(4,4,2,23,7);
                Hundredths(tick%1000,1);
                // Elapsed minus reference time for the same distance at constant 168 km/h.
                // Each 10 s replay lap starts with zero delta.
                float start=tick/1000*10;
                int delta=Mathf.RoundToInt(-100*.57f/3.75f*(Mathf.Sin(1.48f*time)-Mathf.Sin(1.48f*start)));
                next=Capacity*4;
                for(int i=0;i<18;i++)
                    if((i+.5f)/20<=rpm) Bar(-94+i*9.5f,35,7,7,2);
                if(delta>0) next=Capacity*8;
                // Delta triangle, signed gap and the two redline blocks.
                Bar(-34,-36,20,3);
                Bar(-34,-33,3,19,8.5f);
                Bar(-17,-33,3,19,-8.5f);
                if(delta!=0) Bar(-6,-27,16,3);
                if(delta>0) Bar(.5f,-33,3,15);
                Hundredths(Mathf.Abs(delta),-39);
                if(delta<=0) next=Capacity*8;
                if(rpm>=.925f) Bar(77,35,7,7,2);
                if(rpm>=.975f) Bar(86.5f,35,7,7,2);
            }
            readout.SetVertices(vertices,0,vertices.Length,MeshUpdateFlags.DontRecalculateBounds);
        }

        void OnDestroy()
        {
            if(readout) Destroy(readout);
        }
    }
}
