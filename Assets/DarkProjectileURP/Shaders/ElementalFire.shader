Shader "VFX/Elemental Fire"
{
    Properties
    {
        [Enum(Flames,0,Tail,1,Streaks,2,Sparks,3,Cast,4)] _Layer ("Layer", Float) = 0
        _PrimaryColor ("Primary Color", Color) = (1,0.709804,0.305882,1)
        _SecondaryColor ("Secondary Color", Color) = (1,0.4,0.101961,1)
        _Emission ("Emission", Float) = 2
        [Toggle] _RepeatCast ("Repeat Cast", Float) = 0
        _CastProgress ("Cast Progress", Range(0,1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha One, Zero One
            Cull Off
            ZWrite Off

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
                float _RepeatCast;
                float _CastProgress;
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
                float2 uv : TEXCOORD0;
                float2 particleColor : TEXCOORD1;
            };

            float FireWave(float2 uv, float noise, float time)
            {
                float twist = sin(uv.x * TWO_PI * 3.0 + uv.y * TWO_PI * 2.0) * 0.2;
                float phase = frac((uv.y * 2.0 - time) * 2.0 + noise * 0.6 + twist);
                return saturate(min(phase / 0.6, (1.0 - phase) / 0.4));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.uv = float2(input.uv.x, 1.0 - input.uv.y);
                output.particleColor = input.color.ra;
                float3 position = input.positionOS.xyz;
                if (_Layer < 0.5)
                {
                    float time = _Time.y;
                    float2 uv = output.uv;
                    float noise = DarkRidgedNoise(uv + float2(0, time));
                    float ripple = pow(FireWave(uv, noise, time), 0.4) * 0.1 * uv.y;
                    float spiral = sin(uv.y * 20.0 + uv.x * TWO_PI * 8.0 - time * 20.0);
                    position += input.normalOS * (ripple + spiral * smoothstep(0.2, 0.4, uv.y) * 0.03);
                }
                output.positionCS = TransformObjectToHClip(position);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float time = _Time.y;
                float alpha;
                float3 color;
                if (_Layer < 0.5)
                {
                    float noise = DarkRidgedNoise(uv + float2(time * 0.5, 0));
                    float wave = FireWave(uv, 1.0 - noise, time);
                    float envelope = saturate(0.6 - uv.y + wave * 0.14);
                    color = lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, saturate(wave * envelope * 2.0));
                    alpha = smoothstep(0.0, 0.65, envelope) * lerp(0.55, 1.0, noise);
                }
                else if (_Layer < 1.5)
                {
                    float noise = DarkRidgedNoise(uv + float2(0, time));
                    float tail = max(noise - saturate(uv.y / 0.7) * 0.8, 0.0);
                    color = lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, tail);
                    alpha = smoothstep(0.05, 0.85, tail) * 0.75;
                }
                else if (_Layer < 2.5)
                {
                    float spiral = sin(uv.y * 20.0 + uv.x * TWO_PI * 8.0 - time * 20.0);
                    color = _PrimaryColor.rgb;
                    alpha = smoothstep(0.75, 1.0, spiral) * (1.0 - smoothstep(0.05, 0.6, uv.y)) * 0.45;
                }
                else if (_Layer < 3.5)
                {
                    float distanceFromCenter = length((uv - 0.5) * 2.0);
                    float noise = DarkRidgedNoise(uv * 0.4 + float2(input.particleColor.x, -time * 0.25));
                    color = lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, noise);
                    alpha = (1.0 - smoothstep(0.0, 1.0, distanceFromCenter))
                        * lerp(0.5, 1.0, noise) * input.particleColor.y;
                }
                else
                {
                    float progress = _RepeatCast > 0.5 ? saturate(fmod(time, 2.4) / 0.8) : _CastProgress;
                    float noise = DarkRidgedNoise(uv * float2(1, 2) + time * float2(0.1, 0.3));
                    float fade = saturate(uv.y * 4.0 - 3.0);
                    float wave = max(sin((fade + (progress - 0.5) * 2.0) * PI) * fade, 0.0);
                    float flares = smoothstep(0.2, 0.8, noise * wave) * (cos(uv.x * TWO_PI * 4.0) * 0.5 + 0.5);
                    float glow = pow(saturate((uv.y - 0.8) / 0.2), 2.0) * max(sin(progress * PI * 1.5), 0.0);
                    color = lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, flares)
                        + _PrimaryColor.rgb * saturate(glow * 20.0);
                    alpha = smoothstep(0.1, 0.61, saturate(flares + glow));
                }
                return half4(color * _Emission, alpha);
            }
            ENDHLSL
        }
    }
}
