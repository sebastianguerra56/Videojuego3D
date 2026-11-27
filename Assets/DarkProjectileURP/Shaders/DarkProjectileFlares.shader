Shader "VFX/Dark Projectile/Flares"
{
    Properties
    {
        _EffectDecay ("Effect Decay", Range(0,1)) = 0
        _PrimaryColor ("Primary Color", Color) = (1,0.372549,0,1)
        _Emission ("Emission", Float) = 4
        _SecondaryColor ("Secondary Color", Color) = (1,0,0,1)
        _NoiseScroll ("Noise Scroll", Vector) = (0,0.5,0,0)
        _NoiseShape ("Noise Shape", Range(0,8)) = 1
        _WaveStrength ("Wave Strength", Range(0,1)) = 0.5
        _WaveFrequency ("Wave Frequency", Float) = 5
        _EdgePosition ("Edge Position", Range(0,1)) = 0
        _EdgeHardness ("Edge Hardness", Range(0,1)) = 0
        _SpeedScale ("Speed Scale", Float) = 1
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
            #include "DarkProjectileNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _EffectDecay;
                float4 _PrimaryColor;
                float _Emission;
                float4 _SecondaryColor;
                float4 _NoiseScroll;
                float _NoiseShape;
                float _WaveStrength;
                float _WaveFrequency;
                float _EdgePosition;
                float _EdgeHardness;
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
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.uv = float2(input.uv.x, 1.0 - input.uv.y);
                float3 position = input.positionOS.xyz;
                float2 noiseUV = output.uv - _NoiseScroll.xy * _Time.y * _SpeedScale;
                float noise = pow(max(DarkRidgedNoise(noiseUV), 0.0001), _NoiseShape);
                position += input.normalOS * 0.03 * (2.0 * noise - 1.0);
                output.positionCS = TransformObjectToHClip(position);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float y = saturate(input.uv.y);
                float2 noiseUV = input.uv * float2(1.0, 1.0)
                    - _NoiseScroll.xy * _Time.y * _SpeedScale;
                float wavePhase = y * _WaveFrequency * 2.0;
                float timePhase = _Time.y * 2.0;
                float wave = sin(wavePhase - timePhase) + sin(wavePhase * 1.8 - timePhase);
                noiseUV.x += wave * 0.2 * _WaveStrength;
                float noise = pow(max(DarkRidgedNoise(noiseUV), 0.0001), _NoiseShape);
                float fade = 1.0 - y;
                float baseValue = noise * fade * fade;
                float overlay = baseValue < 0.5 ? 2.0 * baseValue * fade
                    : 1.0 - 2.0 * (1.0 - baseValue) * (1.0 - fade);
                float value = smoothstep(0.2, 0.6, overlay);
                value = max(value - _EffectDecay - _EdgePosition, 0.0);
                float colorWeight = lerp(value, floor(value * 3.0) / 3.0, _EdgeHardness);
                float3 color = lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, colorWeight);
                float alpha = saturate(value / max(1.0 - _EdgeHardness, 0.0001));
                return half4(color * _Emission, alpha);
            }
            ENDHLSL
        }
    }
}
