Shader "VFX/Evil Ball"
{
    Properties
    {
        [Enum(Ball,0,Aura,1,Particles,2)] _Layer ("Layer", Float) = 0
        _PrimaryColor ("Primary Color", Color) = (1,0.372549,0,1)
        _SecondaryColor ("Secondary Color", Color) = (1,0,0,1)
        _Emission ("Emission", Float) = 4
        _EffectDecay ("Effect Decay", Range(0,1)) = 0
        _SpeedScale ("Speed Scale", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DestinationBlend ("Destination Blend", Float) = 10
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha [_DestinationBlend], Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "DarkProjectileNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _PrimaryColor;
                float4 _SecondaryColor;
                float _Layer;
                float _Emission;
                float _EffectDecay;
                float _SpeedScale;
                float _DestinationBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float2 particleColor : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.uv = float2(input.uv.x, 1.0 - input.uv.y);
                output.particleColor = input.color.ra;
                float3 position = input.positionOS.xyz;
                if (_Layer < 0.5)
                {
                    float time = _Time.y * _SpeedScale;
                    float2 phase = output.uv * (TWO_PI * 3.0);
                    float2 wobble = sin(phase + float2(-4.0, 4.0) * time)
                        * sin(phase * 2.0 + float2(-1.0, 1.0) * time);
                    position += input.normalOS * (0.25 * wobble.x * wobble.y)
                        * sqrt(max(sin(output.uv.y * PI), 0.0));
                }

                output.positionWS = TransformObjectToWorld(position);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                if (_Layer >= 0.5 && _Layer < 1.5)
                {
                    // Orient the aura toward each rendering camera and retain the prefab scale.
                    float3 centerVS = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                    float2 scale = float2(length(TransformObjectToWorldDir(float3(1, 0, 0), false)),
                                          length(TransformObjectToWorldDir(float3(0, 1, 0), false)));
                    output.positionCS = mul(UNITY_MATRIX_P, float4(centerVS + float3(position.xy * scale, 0), 1));
                }
                else
                {
                    output.positionCS = TransformWorldToHClip(output.positionWS);
                }
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = _Time.y * _SpeedScale;
                if (_Layer < 0.5)
                {
                    float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                    float facing = saturate(dot(view, normalize(input.normalWS)));
                    float noise = DarkRidgedNoise(input.uv + 0.2 * float2(sin(time), cos(time)));
                    float value = facing + pow(noise, 8.0) * 4.0 * sin(input.uv.y * PI);
                    return half4(lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, value) * _Emission,
                                 saturate(facing - _EffectDecay));
                }

                float2 centered = input.uv * 2.0 - 1.0;
                float radius = length(centered);
                float value;
                float emission = _Emission;
                if (_Layer < 1.5)
                {
                    float angle = atan2(centered.x, centered.y + 0.000001);
                    float wave = sin(radius * 5.0 - time * 2.0) + sin(radius * 9.0 - time * 2.0);
                    float2 noiseUV = float2(radius * 0.5 + time * 0.2, angle / TWO_PI + wave * 0.05);
                    float falloff = saturate(1.0 - radius);
                    float streaks = (sin(angle * 5.0 + time) * 0.5 + 0.5) * 0.2;
                    float noise = DarkRidgedNoise(noiseUV) - _EffectDecay * 2.0;
                    float band = smoothstep(0.0, 1.0, (noise + pow(falloff, 4.0) * 1.5) * sqrt(falloff) - streaks);
                    float squared = band * band;
                    value = band < 0.5 ? 2.0 * band * squared
                        : 1.0 - 2.0 * (1.0 - band) * (1.0 - squared);
                    value *= step(radius, 1.0);
                    emission *= 2.0;
                }
                else
                {
                    float wave = sin(input.uv.y * 5.0 - time * 2.0) + sin(input.uv.y * 9.0 - time * 2.0);
                    float2 noiseUV = input.uv * 0.3 + input.particleColor.x + float2(wave * 0.05, time * 0.1);
                    value = max(DarkRidgedNoise(noiseUV) - radius - (1.0 - input.particleColor.y), 0.0);
                    value += value * value;
                }
                value = max(value - 0.05, 0.0);
                return half4(lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, saturate(value)) * emission,
                             saturate(value));
            }
            ENDHLSL
        }
    }
}
