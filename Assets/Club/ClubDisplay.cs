using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Club.EditMode")]

namespace Club
{
    public static class ClubDisplay
    {
        static bool Player => Application.platform==RuntimePlatform.WindowsPlayer &&
            !Application.isEditor && !Application.isBatchMode;

        static Vector2Int Desktop()
        {
            var monitor=Screen.mainWindowDisplayInfo;
            if(monitor.width>0 && monitor.height>0) return new Vector2Int(monitor.width,monitor.height);
            var current=Screen.currentResolution;
            return new Vector2Int(current.width,current.height);
        }

        public static Vector2Int[] Modes()
        {
            // A docked Game view is often smaller than any supported player window.
            return Player ? Choices(Desktop(),Screen.resolutions) : Choices(new Vector2Int(1920,1080),null);
        }

        internal static Vector2Int[] Choices(Vector2Int desktop,Resolution[] supported)
        {
            var choices=new List<Vector2Int>();
            void Add(int w,int h)
            {
                if(w<1280 || h<720 || w<=h || w>desktop.x || h>desktop.y) return;
                var size=new Vector2Int(w,h);
                if(!choices.Contains(size)) choices.Add(size);
            }
            // Windowed and borderless modes also accept sizes not enumerated by the driver.
            Add(1280,720);
            Add(1600,900);
            Add(1920,1080);
            Add(2560,1440);
            Add(3840,2160);
            Add(desktop.x,desktop.y);
            if(supported!=null)
                foreach(var mode in supported) Add(mode.width,mode.height);
            if(choices.Count==0) choices.Add(new Vector2Int(1280,720));
            choices.Sort((a,b)=>a.x==b.x?a.y.CompareTo(b.y):a.x.CompareTo(b.x));
            return choices.ToArray();
        }

        internal static int TargetRate(int fps)=>fps switch
        {
            0 => -1,
            100 or 120 => fps,
            _ => 60
        };

        static bool applied;
        static int originalSync,originalRate,currentQuality,lastRequestFrame=-1;
        static Vector2Int originalSize;
        static FullScreenMode originalMode;
        static RenderPipelineAsset originalOverride;
        static UniversalRenderPipelineAsset reduced;

        public static void Apply(Vector2Int size,bool fullscreen,int quality,int fps)
        {
            if(!Player) return;
            if(!applied)
            {
                originalSize=new Vector2Int(Screen.width,Screen.height);
                originalMode=Screen.fullScreenMode;
                originalSync=QualitySettings.vSyncCount;
                originalRate=Application.targetFrameRate;
                originalOverride=QualitySettings.renderPipeline;
                currentQuality=2;
                applied=true;
            }
            var desktop=Desktop();
            // On undersized monitors leave the existing OS-managed window alone.
            if(desktop.x>=1280 && desktop.y>=720)
            {
                var choices=Choices(desktop,Screen.resolutions);
                if(System.Array.IndexOf(choices,size)<0) size=choices[choices.Length-1];
                Request(size,fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
            }
            SetQuality(quality==0 || quality==1 ? quality : 2);
            // Desktop players ignore targetFrameRate while VSync is enabled.
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=TargetRate(fps);
        }

        static void Request(Vector2Int size,FullScreenMode mode)
        {
            // Resolution changes are deferred. A same-frame rollback must replace
            // the pending request even if Screen still reports the original size.
            if(lastRequestFrame!=Time.frameCount && Screen.width==size.x && Screen.height==size.y &&
                Screen.fullScreenMode==mode) return;
            Screen.SetResolution(size.x,size.y,mode);
            lastRequestFrame=Time.frameCount;
        }

        static void SetQuality(int quality)
        {
            if(quality==currentQuality) return;
            // The PC preset is the high setting. Never edit its serialized URP asset
            // or the renderer data it shares with a runtime clone.
            var source=(originalOverride ? originalOverride : GraphicsSettings.defaultRenderPipeline)
                as UniversalRenderPipelineAsset;
            if(quality==2 || !source)
            {
                QualitySettings.renderPipeline=originalOverride;
                if(reduced) Object.Destroy(reduced);
                reduced=null;
            }
            else
            {
                if(!reduced)
                {
                    reduced=Object.Instantiate(source);
                    reduced.hideFlags=HideFlags.DontSave;
                }
                reduced.msaaSampleCount=quality==0?1:2;
                reduced.renderScale=quality==0?.85f:source.renderScale;
                reduced.shadowDistance=Mathf.Min(source.shadowDistance,quality==0?7f:10f);
                if(QualitySettings.renderPipeline!=reduced) QualitySettings.renderPipeline=reduced;
            }
            currentQuality=quality;
        }

        public static void Release()
        {
            if(!Player || !applied) return;
            SetQuality(2);
            QualitySettings.vSyncCount=originalSync;
            Application.targetFrameRate=originalRate;
            Request(originalSize,originalMode);
            originalOverride=null;
            applied=false;
        }
    }
}
