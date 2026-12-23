Shader "Club/Pass at dusk"
{
    Properties
    {
        _Dawn ("Kiara dawn", 2D) = "black" {}
        _Instruments ("Dashboard", 2D) = "black" {}
        _Travel ("Playback in seconds", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Dawn);
            SAMPLER(sampler_Dawn);
            TEXTURE2D(_Instruments);
            SAMPLER(sampler_Instruments);
            CBUFFER_START(UnityPerMaterial)
                float _Travel;
            CBUFFER_END
            struct Vertex
            {
                float4 p : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct Screen
            {
                float4 p : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            Screen Vert(Vertex input)
            {
                Screen output;
                output.p=TransformObjectToHClip(input.p.xyz);
                output.uv=1-input.uv;
                return output;
            }
            float bend(float t,float depth)
            {
                return (.19*sin(.74*t)+.053*sin(1.92*t))*exp(-depth*8);
            }
            // UI Toolkit keeps a single strip of sixteen cells. Explicit gradients keep
            // the mip level stable at the cell edges and at oblique viewing angles.
            float glyph(float2 uv,float2 dx,float2 dy,float4 box,float first,float count)
            {
                float2 local=(uv-box.xy)/box.zw;
                float2 scale=float2(count/16.,1.)/box.zw;
                float2 at=float2((first+saturate(local.x)*count)/16.,saturate(local.y));
                float mask=SAMPLE_TEXTURE2D_GRAD(_Instruments,sampler_Instruments,at,dx*scale,dy*scale).r;
                return all(abs(local-.5)<.5) ? mask : 0;
            }

            half4 Frag(Screen input) : SV_Target
            {
                float t=_Travel;
                float2 uv=input.uv;
                float y=uv.y-.004*sin(t*3.3);
                float d=.452-y;
                // Project an equirectangular sky onto the driver's view. Keep azimuth
                // synchronised with the vanishing point and compress direct sunlight.
                float x=uv.x-.5;
                float view=.598-.028*sin(.74*t);
                float2 panorama=float2(view+atan(2.12*x)*.159155,
                    .498+atan(-d*.91*rsqrt(1+2.5*x*x))*.31831);
                float3 hdr=SAMPLE_TEXTURE2D(_Dawn,sampler_Dawn,panorama).rgb;
                float peak=max(hdr.r,max(hdr.g,hdr.b));
                half3 color=hdr/(2.8+.57*peak);
                color*=lerp(half3(1.15,.94,.85),half3(.45,.67,1.1),smoothstep(.48,.648,panorama.y));
                color+=half3(1.8,.94,.35)*exp(-130*length(panorama-float2(.631,.522)));
                float glare=exp(-abs(panorama.x-.631)*16);
                float2 dx=ddx(uv),dy=ddy(uv);
                // Playback only. The speed indication follows the derivative of scroll.
                float scroll=3.75*t+.57*sin(1.48*t);
                float speed=round(168+37.8*cos(1.48*t));
                float ground=max(.002,d);
                float lane=(uv.x-.5-bend(t,ground))/ground;
                float side=abs(lane);
                float z=.78/ground+scroll;
                float aa=max(.001,fwidth(z));
                float curb=saturate(.5+sin(z*6.283)/max(.05,aa*4.5));
                float grain=frac(52.982*frac(dot(floor(uv*float2(710,315)),float2(.06711,.00583))));
                float gravel=lerp(grain,.5,saturate(440*length(dx)));
                float laneAA=max(.001,fwidth(side));
                if (d>0)
                {
                    float streak=sin(103*lane+sin(z*.23)*.3);
                    float glint=glare*exp(-ground*5.5);
                    half3 track=half3(.057,.063,.081)*(.8+.31*gravel+.04*streak);
                    track+=half3(.49,.238,.124)*glint*(.73+.23*gravel);
                    track*=1-.32*(1-smoothstep(.05,.2,abs(side-.53)));
                    track=lerp(track,half3(.83,.83,.83),saturate(.5+(.013-abs(side-.893))/laneAA));
                    if(side>.94) track=lerp(half3(.79,.81,.88),half3(.82,.058,.023),curb);
                    if(side>1.09) track=half3(.028,.121,.097);
                    if(side>1.27) track=half3(.119,.127,.046)*(.59+.35*gravel+.12*sin(z*4));
                    if(side>1.63) track=half3(.024,.048,.038)*(.72+.28*gravel);
                    float haze=.47*exp(-ground*19);
                    color=lerp(track,half3(.65,.405,.254),haze);
                }
                // Find rail depth on the bent road and project its posts vertically.
                float depth=abs(x)/1.63;
                [unroll] for(int j=0;j<3;j++) depth=abs(x-bend(t,depth))/1.63;
                float distanceToRail=max(.01,depth);
                float gate=frac(.53/distanceToRail+scroll*(.53/.78));
                float height=1-d/distanceToRail;
                float fade=smoothstep(.032,.083,depth);
                if(height>0 && height<.64)
                {
                    float rib=sin(height*31);
                    half3 barrier=half3(.138,.146,.159)*(.63+.35*rib);
                    barrier+=half3(.53,.32,.146)*glare;
                    if(height>.56) barrier+=.23;
                    if(gate<.05) barrier*=.43;
                    color=lerp(color,barrier,fade);
                }
                if(height>.64 && height<1.64)
                {
                    float wire=saturate(.57+sin(height*59)*.56);
                    float fence=gate<.036?.78:wire*.25;
                    if(height>1.60) fence=.76;
                    color=lerp(color,half3(.014,.022,.034),fence*fade);
                }
                if(height>.14 && height<.44 && gate>.12 && gate<.41)
                    color=lerp(color,half3(.9,.24,.042),fade);

                // Silhouette of the lead GT car, spoiler, reflections and brake lights.
                float delta=.151+.044*sin(.87*t);
                float2 car=(uv-float2(.5+bend(t,delta)+delta*.33*sin(1.69*t),.452-delta))/delta;
                car.y*=.61;
                float a=abs(car.x);
                if (car.y>-.05 && car.y<.036 && a<.239) color*=.34;
                if (car.y>0 && car.y<.284 && a<.222-.29*max(0,car.y-.105))
                {
                    color=car.y>.185 ? half3(.05,.082,.119) : half3(.68,.085,.017);
                    if(car.y<.067 || (a<.093 && car.y<.115)) color=.016;
                    if(car.y>.115 && car.y<.158 && a>.093) color=half3(2,.034,.006);
                }
                if(a<.254 && car.y>.232 && car.y<.252) color=.009;
                if(a<.123 && car.y>.26 && car.y<.299-.85*max(0,a-.075)) color=half3(.074,.115,.164);
                if(a>.126 && a<.142 && car.y>.145 && car.y<.245) color=.014;
                if(car.y>.164 && car.y<.188 && a<.16) color=half3(.97,.39,.055);
                if(car.y>.084 && car.y<.124 && a<.046) color=.75;
                if(car.y>.02 && car.y<.094 && a>.15 && a<.227) color=.008;
                if (uv.x>.025 && uv.x<.224 && uv.y>.855 && uv.y<.97)
                {
                    float lap=min(3.,1+floor(t/10));
                    float ink=glyph(uv,dx,dy,float4(.031,.86,.078,.107),10,2)
                        +glyph(uv,dx,dy,float4(.107,.861,.038,.104),lap,1)
                        +glyph(uv,dx,dy,float4(.140,.861,.033,.104),12,1)
                        +glyph(uv,dx,dy,float4(.170,.861,.038,.104),3,1);
                    color=lerp(half3(.008,.013,.023),half3(1.,1.,1.),ink);
                    if (uv.y<.863 && uv.x<.025+.199*frac(t*.1)) color=half3(1,.18,.045);
                }
                if (uv.x>.68 && uv.x<.975 && uv.y>.046 && uv.y<.219)
                {
                    float gear=speed<149?4:(speed<182?5:6);
                    float rpm=saturate(.62+(speed-119-(gear-4)*32)*.011);
                    if (uv.y>.19)
                    {
                        float k=(uv.x-.68)/.295;
                        color=k>rpm?half3(.02,.03,.04):(k>.90?half3(1,.05,.02):half3(.18,.89,.78));
                    }
                    else if (uv.x<.75)
                    {
                        float ink=glyph(uv,dx,dy,float4(.686,.047,.056,.145),gear,1);
                        color=lerp(half3(1,.224,.046),half3(.007,.014,.023),ink);
                    }
                    else
                    {
                        float ink=glyph(uv,dx,dy,float4(.757,.052,.044,.137),floor(speed*.01),1)
                            +glyph(uv,dx,dy,float4(.799,.052,.044,.137),fmod(floor(speed*.1),10.),1)
                            +glyph(uv,dx,dy,float4(.841,.052,.044,.137),fmod(speed,10.),1);
                        float unit=glyph(uv,dx,dy,float4(.884,.045,.085,.109),13,3);
                        color=lerp(half3(.007,.014,.023),half3(1.,1.,1.),ink)+unit*half3(.33,.77,.84);
                    }
                }
                return half4(color*1.24,1);
            }
            ENDHLSL
        }
    }
}
