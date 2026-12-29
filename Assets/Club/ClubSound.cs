using System;
using UnityEngine;

namespace Club
{
    // Independent, local gain controls. No global AudioListener or OS volume changes.
    internal sealed class ClubSound : IDisposable
    {
        readonly AudioSource bed,cues;
        readonly AudioClip theme,click,arrival;
        float level;
        bool started;

        public ClubSound(GameObject owner)
        {
            bed=owner.AddComponent<AudioSource>();
            cues=owner.AddComponent<AudioSource>();
            bed.playOnAwake=cues.playOnAwake=false;
            bed.loop=true;
            if(Application.isBatchMode) return;
            bed.clip=theme=Make("Club / late practice",24,Theme);
            click=Make("Desk switch",.064f,s=>{
                Strike(s,0,421,.035,.19);
                Strike(s,.012,258,.046,.15);
            });
            arrival=Make("Receiving bell",.62f,s=>{
                Strike(s,0,881,.49,.24);
                Strike(s,.012,1324,.35,.09);
                Strike(s,0,2010,.21,.045);
            });
        }

        const int Rate=24000;
        static AudioClip Make(string label,float seconds,Action<float[]> render)
        {
            var samples=new float[Mathf.RoundToInt(seconds*Rate)];
            render(samples);
            var clip=AudioClip.Create(label,samples.Length,1,Rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        static void Strike(float[] data,double start,double hz,double duration,double gain)
        {
            int offset=(int)(start*Rate), length=(int)(duration*Rate);
            double phase=0,step=hz*2*Math.PI/Rate;
            for(int i=0;i<length;i++,phase+=step)
            {
                double fade=Math.Min(1,Math.Min(i,length-i)/(Rate*.005));
                double tail=1-i/(double)length;
                data[(i+offset)%data.Length]+=(float)(gain*fade*tail*tail*
                    (Math.Sin(phase)+.12*Math.Sin(phase*2.005)));
            }
        }

        // A quiet electric-key loop, eight bars. Notes crossing the seam wrap into bar one.
        static void Theme(float[] samples)
        {
            int[,] voicings={{38,53,60,64},{41,57,60,67},{36,52,59,62},{43,53,58,65},
                             {38,53,60,69},{34,50,57,62},{36,55,59,64},{33,55,60,62}};
            for(int i=0;i<8;i++)
            {
                double t=i*3;
                for(int j=0;j<4;j++)
                {
                    double pitch=440*Math.Pow(2,(voicings[i,j]-69)/12.0);
                    Strike(samples,t+j*.026,pitch,j==0?2.72:3.5,j==0?.135:.082);
                    if(j==2 || (i%2==0 && j==3))
                        Strike(samples,t+(j==2?1.875:2.625),pitch*2,1.35,.047);
                }
            }
        }

        public void Set(int music,int effects)
        {
            level=music*.01f;
            cues.volume=effects*.01f;
        }

        float nextCue;
        public void Listen(int music,int effects,bool sample)
        {
            Set(music,effects);
            bed.volume=level;
            if(sample && click && Time.unscaledTime>=nextCue)
            {
                cues.PlayOneShot(click);
                nextCue=Time.unscaledTime+.13f;
            }
        }

        public void Menu(bool title,bool paused,bool changed)
        {
            bed.volume=level*(title?1:paused?.5f:.32f);
            if(!theme) return;
            if(!started) { bed.Play(); started=true; }
            else if(changed) cues.PlayOneShot(click);
        }

        public void Delivery() { if(arrival) cues.PlayOneShot(arrival); }

        public void Dispose()
        {
            if(theme) UnityEngine.Object.Destroy(theme);
            if(click) UnityEngine.Object.Destroy(click);
            if(arrival) UnityEngine.Object.Destroy(arrival);
        }
    }
}
