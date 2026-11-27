Shader "VFX/Javelin"
{
    Properties
    {
        [Enum(Head,0,Trail,1,Core,2)] _Layer ("Layer", Float) = 0
        _PrimaryColor ("Primary Color", Color) = (1, 0.917647, 0.8, 1)
        _SecondaryColor ("Secondary Color", Color) = (1, 0.905882, 0, 1)
        _TertiaryColor ("Tertiary Color", Color) = (0.996078, 0.756863, 0.27451, 1)
        _EmissionStrength ("Emission Strength", Float) = 2
        _AlphaMultiplier ("Alpha Multiplier", Range(0, 1)) = 1
        _TimeScale ("Time Scale", Float) = 1
        _DisplacementMultiplier ("Displacement Multiplier", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }

        Pass
        {
            Name "Javelin"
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
                float4 _TertiaryColor;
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
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float alpha : TEXCOORD1;
            };

            float2 MaskUV(float2 uv)
            {
                // The Godot helper applies a quarter turn even at zero rotation.
                return frac(float2(1.0 - uv.y, uv.x));
            }

            float CellNoise(float2 uv)
            {
                const float period = 6.0;
                float2 samplePosition = uv * period;
                float2 cell = floor(samplePosition);
                float2 positionInCell = frac(samplePosition);
                float nearest = 4.0;

                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 offset = float2(x, y);
                        float2 wrappedCell = frac((cell + offset) / period) * period;
                        float2 hashInput = float2(dot(wrappedCell, float2(127.1, 311.7)),
                                                  dot(wrappedCell, float2(269.5, 183.3)));
                        float2 feature = 0.2 + 0.6 * frac(sin(hashInput + 3.0) * 43758.5453);
                        float2 delta = abs(offset + feature - positionInCell);
                        nearest = min(nearest, delta.x + delta.y);
                    }
                }

                return saturate(nearest);
            }

            float GradientPosition(float2 uv, float2 start, float2 end)
            {
                float2 direction = end - start;
                return saturate(dot(uv - start, direction) / dot(direction, direction));
            }

            float Mask(float2 uv)
            {
                float time = _Time.y * _TimeScale;
                if (_Layer < 0.5)
                {
                    float gradient = GradientPosition(MaskUV(uv * float2(1.0, 0.9)),
                                                      float2(0.4, 0.0), float2(0.94086, 0.0));
                    float noise = CellNoise(MaskUV(uv * float2(2.0, 1.0) + time * float2(0.0, -0.5)));
                    return gradient < 0.5
                        ? 2.0 * gradient * noise
                        : 1.0 - 2.0 * (1.0 - gradient) * (1.0 - noise);
                }

                if (_Layer < 1.5)
                {
                    float noise = CellNoise(MaskUV(uv * float2(2.0, 1.0) + time * float2(-0.1, -2.0)));
                    float position = GradientPosition(MaskUV(uv), float2(0.5, 0.0), float2(1.0, 0.0));
                    float gradient = position < 0.598361
                        ? smoothstep(0.0, 0.598361, position)
                        : lerp(1.0, 0.28485, smoothstep(0.598361, 1.0, position));
                    return noise * gradient;
                }

                float core = GradientPosition(MaskUV(uv), float2(0.0806452, 0.00537634),
                                              float2(0.752688, 0.0));
                return lerp(0.344076, 1.0, core);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.uv = float2(input.uv.x, 1.0 - input.uv.y);
                output.alpha = input.color.a;
                float3 position = input.positionOS.xyz;

                if (_Layer < 1.5 && _DisplacementMultiplier != 0.0)
                {
                    float displacement = _Layer < 0.5 ? 0.1 : 0.05;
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
                float3 color = (_Layer >= 0.5 && _Layer < 1.5)
                    ? lerp(_TertiaryColor.rgb, _SecondaryColor.rgb, colorBlend)
                    : lerp(_SecondaryColor.rgb, _PrimaryColor.rgb, colorBlend);

                float alphaMask = _Layer >= 1.5 ? clamp(maskValue, 0.023, 0.977) : maskValue;
                float alpha = saturate(alphaMask * alphaMask * alphaMask * _AlphaMultiplier * input.alpha);
                return half4(color * _EmissionStrength, alpha);
            }
            ENDHLSL
        }
    }
}
