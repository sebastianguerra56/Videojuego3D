Shader "VFX/Projectile Wave 04"
{
    Properties
    {
        [Enum(Wave,0,Head,1,Core,2)] _Layer ("Layer", Float) = 0
        _PrimaryColor ("Primary Color", Color) = (0.992157, 0.905882, 0.698039, 1)
        _SecondaryColor ("Secondary Color", Color) = (0.945098, 0.356863, 0, 1)
        _EmissionStrength ("Emission Strength", Float) = 2
        _AlphaMultiplier ("Alpha Multiplier", Range(0,1)) = 1
        _TimeScale ("Time Scale", Float) = 1
        _DisplacementMultiplier ("Displacement Multiplier", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _PrimaryColor;
                float4 _SecondaryColor;
                float _Layer;
                float _EmissionStrength;
                float _AlphaMultiplier;
                float _TimeScale;
                float _DisplacementMultiplier;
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

            float2 MaskUV(float2 uv)
            {
                // Matches the quarter turn in the Godot shader's UV helper.
                return frac(float2(1.0 - uv.y, uv.x));
            }

            float NoiseCorner(float2 cell, float2 period, float seed)
            {
                float2 wrapped = cell - floor(cell / period) * period;
                return frac(sin(dot(wrapped, float2(127.1, 311.7)) + seed) * 43758.5453);
            }

            float ValueNoise(float2 uv, float2 period, float seed)
            {
                float2 cell = floor(uv * period);
                float2 f = frac(uv * period);
                f = f * f * (3.0 - 2.0 * f);
                float low = lerp(NoiseCorner(cell, period, seed),
                                 NoiseCorner(cell + float2(1, 0), period, seed), f.x);
                float high = lerp(NoiseCorner(cell + float2(0, 1), period, seed),
                                  NoiseCorner(cell + float2(1, 1), period, seed), f.x);
                return lerp(low, high, f.y);
            }

            float WarpNoise(float2 uv, float2 period, float seed)
            {
                float2 warp = float2(ValueNoise(uv, float2(5, 5), seed + 2.0),
                                     ValueNoise(uv, float2(5, 5), seed + 7.0));
                uv += (warp - 0.5) * 0.16;
                return 0.8 * ValueNoise(uv, period, seed)
                     + 0.2 * ValueNoise(uv, period * 3.0, seed);
            }

            float Overlay(float baseValue, float blendValue)
            {
                return baseValue < 0.5 ? 2.0 * baseValue * blendValue
                    : 1.0 - 2.0 * (1.0 - baseValue) * (1.0 - blendValue);
            }

            float Band(float x, float peak)
            {
                return saturate(min(x / peak, (1.0 - x) / (1.0 - peak)));
            }

            float Mask(float2 uv)
            {
                float time = _Time.y * _TimeScale;
                if (_Layer < 0.5)
                {
                    float bands = Band(MaskUV(uv * float2(1, 6) - float2(0, 4 * time)).x,
                                       0.721311);
                    float brush = WarpNoise(MaskUV(uv * float2(1, 0.5) - float2(0, 0.25 * time)),
                                            float2(12, 5), 3.0);
                    float ramp = saturate(2.0 * MaskUV(uv).x - 1.0);
                    float envelope = smoothstep(0.0, 1.0, Band(ramp, 0.688525));
                    return Overlay(brush, bands) * envelope;
                }

                if (_Layer < 1.5)
                {
                    float ramp = saturate((MaskUV(uv * float2(1, 0.9)).x - 0.5) / 0.3);
                    float blotch = WarpNoise(MaskUV(uv - float2(0, 0.5 * time)),
                                             float2(7, 7), 1.0);
                    float bands = Band(MaskUV(uv * float2(1, 8) - float2(0, 3 * time)).x, 0.5);
                    float combined = Overlay(ramp, blotch);
                    return lerp(combined, Overlay(combined, smoothstep(0.0, 1.0, bands)), 0.5);
                }

                float2 start = float2(0.0806452, 0.00537634);
                float2 span = float2(0.752688, 0.0) - start;
                return saturate(dot(MaskUV(uv) - start, span) / dot(span, span));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.uv = float2(input.uv.x, 1.0 - input.uv.y);
                float3 position = input.positionOS.xyz;
                if (_Layer < 1.5 && _DisplacementMultiplier != 0.0)
                {
                    float displacement = _Layer < 0.5 ? 0.05 : 0.1;
                    position += input.normalOS * (Mask(output.uv) - 0.5)
                        * displacement * _DisplacementMultiplier;
                }

                output.positionCS = TransformObjectToHClip(position);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float maskValue = Mask(input.uv);
                float colorBlend = smoothstep(0.25, 0.75, maskValue);
                colorBlend = colorBlend * colorBlend * colorBlend;
                float3 color = lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, colorBlend);
                float alphaMask = (_Layer < 0.5 || _Layer >= 1.5)
                    ? clamp(maskValue, 0.023, 0.977) : maskValue;
                float alpha = saturate(alphaMask * alphaMask * alphaMask * _AlphaMultiplier);
                return half4(color * _EmissionStrength, alpha);
            }
            ENDHLSL
        }
    }
}
