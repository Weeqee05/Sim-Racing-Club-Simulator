Shader "Club/Pass at dusk"
{
    Properties
    {
        _Sky ("Sky and dashboard", 2D) = "black" {}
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
            TEXTURE2D(_Sky);
            SAMPLER(sampler_Sky);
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
            half4 Frag(Screen input) : SV_Target
            {
                float t=_Travel;
                float2 uv=input.uv;
                float y=uv.y-.004*sin(t*3.3);
                float d=.452-y;
                float2 panorama=float2(.5+(uv.x-.5)*.86-.062*sin(t*.74),max(y,.457));
                if (panorama.x<.22 && y>.83) panorama.x=.22;
                half3 color=SAMPLE_TEXTURE2D(_Sky,sampler_Sky,1-panorama).rgb;
                half3 overlay=SAMPLE_TEXTURE2D(_Sky,sampler_Sky,1-uv).rgb;
                float ground=max(.002,d);
                float lane=(uv.x-.5-bend(t,ground))/ground;
                float side=abs(lane);
                float z=.78/ground+3.9*t;
                float aa=max(.001,fwidth(z));
                float curb=saturate(.5+sin(z*6.283)/max(.05,aa*4.5));
                float band=frac(z*.5);
                float gravel=frac(52.982*frac(dot(floor(uv*float2(710,315)),float2(.06711,.00583))));
                if (d>0)
                {
                    half3 track=half3(.087,.09,.123)*(.87+.23*gravel);
                    track*=1-.25*(1-smoothstep(.05,.2,abs(side-.53)));
                    if(side>.88 && side<.906) track=.86;
                    if(side>.94) track=lerp(half3(.86,.89,.92),half3(.92,.081,.026),curb);
                    if(side>1.12) track=half3(.135,.16,.054)*(.65+.35*gravel+.13*sin(z*4));
                    if(side>1.52) track=half3(.149,.16,.19)*(1+sin(side*83)*.42);
                    if(side>1.82) track=half3(.029,.056,.064)*(.78+.22*curb);
                    if(side>1.38 && side<1.8 && band<.105) track=half3(.94,.58,.15);
                    color=lerp(track,half3(.74,.43,.28),.57*exp(-ground*20));
                }
                // Passing marker posts rise above the guard rail. Two opposing sides share depth.
                float depth=abs(uv.x-.5-bend(t,ground))/1.56;
                float gate=frac(.28/max(depth,.005)+1.4*t);
                if(depth>.028 && d>depth*.47 && d<depth*.99 && gate<.048)
                    color=d<depth*.62 ? half3(1,.24,.032) : half3(.64,.65,.69);

                // Silhouette of the lead GT car, spoiler, reflections and brake lights.
                float delta=.099+.042*sin(.87*t);
                float2 car=(uv-float2(.5+bend(t,delta)+delta*.33*sin(1.69*t),.452-delta))/delta;
                float a=abs(car.x);
                if (car.y>-.05 && car.y<.036 && a<.239) color*=.34;
                if (car.y>0 && car.y<.284 && a<.222-.29*max(0,car.y-.105))
                {
                    color=car.y>.185 ? half3(.05,.082,.119) : half3(.68,.085,.017);
                    if(car.y<.067 || (a<.093 && car.y<.115)) color=.016;
                    if(car.y>.115 && car.y<.158 && a>.093) color=half3(2,.034,.006);
                }
                if(a<.254 && car.y>.232 && car.y<.26) color=.009;
                if((uv.y>.835 && uv.x<.217) || (uv.y<.229 && uv.x>.698)) color=overlay;
                if(uv.y>.206 && uv.y<.227 && uv.x>.698+.289*(.74+.22*sin(t*3.11))) color*=.14;
                return half4(color*1.24,1);
            }
            ENDHLSL
        }
    }
}
