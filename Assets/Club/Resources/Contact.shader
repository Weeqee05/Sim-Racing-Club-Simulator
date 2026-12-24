Shader "Club/Contact"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite Off
            Cull Back
            Blend DstColor Zero
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input
            {
                float3 positionOS : POSITION;
                float2 offset : TEXCOORD0;
                float4 profile : TEXCOORD1;
                half4 strength : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 offset : TEXCOORD0;
                float4 profile : TEXCOORD1;
                half strength : TEXCOORD2;
            };
            Varyings Vert(Input v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.offset = v.offset;
                o.profile = v.profile;
                o.strength = v.strength.a;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // Distance to a rectangle swept by a disk, measured in metres.
                float2 d = max(abs(i.offset) - i.profile.xy, 0.0);
                float u = saturate((length(d) - i.profile.z) / i.profile.w);
                half light = 1.0h - i.strength * (1.0h - u) * (1.0h - u);
                return half4(light, light, light, 1);
            }
            ENDHLSL
        }
    }
}
