using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Club
{
    public sealed partial class ClubRoom
    {
        VolumeProfile grade;

        internal void StudioCamera(Camera camera)
        {
            var pipeline=camera.GetUniversalAdditionalCameraData();
            camera.allowHDR=true;
            pipeline.renderPostProcessing=true;
            camera.allowDynamicResolution=false;
            camera.allowMSAA=true;
            pipeline.antialiasing=UniversalRenderPipeline.asset.msaaSampleCount>1
                ? AntialiasingMode.None : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            pipeline.antialiasingQuality=AntialiasingQuality.High;
#if UNITY_EDITOR
            Debug.Log($"Club optics {camera.pixelWidth}x{camera.pixelHeight} URP scale {UniversalRenderPipeline.asset.renderScale} MSAA {UniversalRenderPipeline.asset.msaaSampleCount} post AA {pipeline.antialiasing} dynamic {camera.allowDynamicResolution}");
#endif
            var volume=root.gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=10;
            grade=ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile=grade;
            grade.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var tone=grade.Add<ColorAdjustments>();
            tone.postExposure.Override(.42f);
            tone.contrast.Override(-4);
            tone.saturation.Override(-6);
            var diffusion=grade.Add<Bloom>();
            diffusion.threshold.Override(1.12f);
            diffusion.scatter.Override(.54f);
            diffusion.intensity.Override(.045f);
            var lens=grade.Add<Vignette>();
            lens.intensity.Override(.165f);
            lens.smoothness.Override(.49f);
        }

        void StudioReflections()
        {
            // Capture fixed architecture once. Avoid baking temporary title rigs into chrome.
            CaptureRoom("Studio reflections",new Vector3(1.23f,1.52f,.36f),
                new Vector3(5.4f,3,5),new Vector3(.07f,-.02f,-.36f),1.05f);
            CaptureRoom("Shop window reflections",new Vector3(-1.88f,1.49f,-2.26f),
                new Vector3(4.8f,3,3.1f),new Vector3(.28f,.01f,1.07f),1.38f);
        }

        void CaptureRoom(string label,Vector3 position,Vector3 size,Vector3 center,float intensity)
        {
            var p=Group(root,label,position)
                .gameObject.AddComponent<ReflectionProbe>();
            p.mode=ReflectionProbeMode.Realtime;
            p.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
            p.timeSlicingMode=ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            p.boxProjection=true;
            p.size=size;
            p.center=center;
            p.resolution=128;
            p.intensity=intensity;
            p.hdr=true;
            p.nearClipPlane=.08f;
            p.farClipPlane=10;
            p.clearFlags=ReflectionProbeClearFlags.SolidColor;
            p.backgroundColor=Tint("282334");
            p.RenderProbe();
        }

        // Cylindrical 1000R panel. Sweep nested, bevelled contour rings on the same radius
        // so lit pixels meet the bezel with no depth fighting even at grazing angles.
        const float CurveRadius=1f;
        static Vector3 OnPanel(float x,float y,float depth)
        {
            float theta=x/CurveRadius;
            float radius=CurveRadius+depth;
            return new Vector3(Mathf.Sin(theta)*radius,1.219f+y,.478f-CurveRadius+Mathf.Cos(theta)*radius);
        }

        Mesh DisplayMesh(bool glass)
        {
            string key=glass?"Arc glass":"Arc shroud";
            if(models.TryGetValue(key,out var cached)) return cached;
            const int divisions=56;
            var v=new List<Vector3>();
            var uv=new List<Vector2>();
            var indices=new List<int>();
            void Strip(float halfWidth,float bottom,float top,float depth,bool reverse)
            {
                int first=v.Count;
                for(int i=0;i<=divisions;i++)
                {
                    float u=(float)i/divisions;
                    float x=(2*u-1)*halfWidth;
                    v.Add(OnPanel(x,bottom,depth));
                    v.Add(OnPanel(x,top,depth));
                    uv.Add(new Vector2(1-u,1));
                    uv.Add(new Vector2(1-u,0));
                    if(i==0) continue;
                    int a=first+2*i-2;
                    if(reverse) indices.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});
                    else indices.AddRange(new[]{a,a+1,a+2,a+1,a+3,a+2});
                }
            }
            if(glass) Strip(.49f,-.185f,.193f,-.002f,false);
            else
            {
                Strip(.496f,-.201f,.199f,0,false);
                Strip(.486f,-.191f,.189f,.038f,true);
                void Rim(float w,float h,float d)
                {
                    for(int i=0;i<divisions;i++) v.Add(OnPanel(w*(2f*i/divisions-1),-h-.001f,d));
                    for(int i=0;i<divisions;i++) v.Add(OnPanel(w*(1-2f*i/divisions),h-.001f,d));
                    for(int i=0;i<2*divisions;i++) uv.Add(new Vector2((float)i/divisions,d*20));
                }
                int start=v.Count;
                Rim(.496f,.20f,0);
                Rim(.50f,.204f,.003f);
                Rim(.50f,.204f,.009f);
                Rim(.498f,.202f,.011f);
                Rim(.498f,.202f,.028f);
                Rim(.495f,.199f,.034f);
                Rim(.486f,.19f,.038f);
                int ring=2*divisions;
                for(int j=0;j<6;j++)
                for(int i=0;i<ring;i++)
                {
                    int a=start+j*ring+i,b=start+j*ring+(i+1)%ring;
                    indices.AddRange(new[]{a,b,a+ring,b,b+ring,a+ring});
                }
            }
            var mesh=new Mesh {name=key};
            mesh.SetVertices(v);
            mesh.SetUVs(0,uv);
            if (glass)
            {
                var wide=new Vector2[v.Count];
                System.Array.Fill(wide,Vector2.right);
                mesh.uv2=wide;
            }
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            models.Add(key,mesh);
            return mesh;
        }

        void Ultrawide(Transform rig)
        {
            Part(rig,"Bezel",DisplayMesh(false),Rubber);
            Part(rig,"Panel",DisplayMesh(true),Dark).GetComponent<Renderer>().sharedMaterial=RacePanel();
            Detail(rig,"VESA",0,1.217f,.543f,.205f,.199f,.066f,Shell,.019f);
            Detail(rig,"Adjustment",0,1.217f,.589f,.132f,.135f,.045f,Frame,.009f);
            for(int side=-1;side<=1;side+=2)
            {
                for(int k=0;k<19;k++)
                {
                    var point=OnPanel(side*(.127f+.015f*k),.113f,.0385f);
                    Detail(rig,"Vent",point.x,point.y,point.z,.005f,.045f,.002f,Dark,.001f,
                        0,0,side*(.127f+.015f*k)*Mathf.Rad2Deg);
                }
                foreach(float y in new[]{1.167f,1.267f})
                    Round(rig,"VESA bolt",side*.05f,y,.611f,.012f,.008f,Alloy);
            }
            var led=OnPanel(.446f,-.194f,-.001f);
            Detail(rig,"Power light",led.x,led.y,led.z,.014f,.003f,.002f,Ice,0,0,0,25.55f);
        }
    }
}
