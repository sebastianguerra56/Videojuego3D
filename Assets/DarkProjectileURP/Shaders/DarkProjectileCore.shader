Shader "VFX/Dark Projectile/Core"
{
    Properties
    {
        _EffectDecay ("Effect Decay", Range(0,1)) = 0
        _DisplacementFrequency ("Displacement Frequency", Range(0,8)) = 2
        _DisplacementAmount ("Displacement Amount", Range(0,2)) = 0.5
        _SpeedScale ("Speed Scale", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-1" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _EffectDecay;
                float _DisplacementFrequency;
                float _DisplacementAmount;
                float _SpeedScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.uv = float2(input.uv.x, 1.0 - input.uv.y);
                float3 position = input.positionOS.xyz;
                float2 phase = output.uv * (TWO_PI * _DisplacementFrequency)
                    + float2(-4.0, 4.0) * _Time.y * _SpeedScale;
                float wobble = sin(phase.x) * sin(phase.y);
                float mask = sqrt(max(sin(output.uv.y * PI), 0.0));
                position += input.normalOS * wobble * 0.1 * _DisplacementAmount * mask;
                output.positionCS = TransformObjectToHClip(position);
                output.positionWS = TransformObjectToWorld(position);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float facing = dot(GetWorldSpaceNormalizeViewDir(input.positionWS), normalize(input.normalWS));
                return half4(0.0, 0.0, 0.0, saturate(facing - _EffectDecay));
            }
            ENDHLSL
        }
    }
}
