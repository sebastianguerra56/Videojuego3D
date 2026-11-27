Shader "VFX/Dark Projectile/Glow"
{
    Properties
    {
        _EffectDecay ("Effect Decay", Range(0,1)) = 0
        _PrimaryColor ("Primary Color", Color) = (1,0.372549,0,1)
        _Emission ("Emission", Float) = 4
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha One, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _EffectDecay;
                float4 _PrimaryColor;
                float _Emission;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.uv = float2(input.uv.x, 1.0 - input.uv.y);
                float3 position = input.positionOS.xyz;
                output.positionCS = TransformObjectToHClip(position);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float fade = 1.0 - saturate(input.uv.y);
                float alpha = max(smoothstep(0.3, 0.6, fade * fade) - _EffectDecay, 0.0);
                return half4(_PrimaryColor.rgb * _Emission, alpha);
            }
            ENDHLSL
        }
    }
}
