// Aşama E6: çizgi film su yüzeyi — malzeme rengi üstüne yavaşça kayan açık dalga çizgileri ve parıltılar.
// Doku kullanmaz (indirme yok), dünya koordinatlıdır; ışık hesabı yok (ucuz), sis uygulanır.
Shader "Kaos/Water"
{
    Properties
    {
        [MainColor] _BaseColor ("Renk", Color) = (0.36, 0.72, 0.95, 1)
        _DeepColor ("Uzak renk", Color) = (0.25, 0.55, 0.9, 1)
        _FoamColor ("Dalga rengi", Color) = (0.85, 0.96, 1, 1)
        _WaveScale ("Dalga ölçeği", Float) = 0.18
        _WaveSpeed ("Dalga hızı", Float) = 0.35
        _FoamAmount ("Dalga miktarı", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _WaveScale;
                float _WaveSpeed;
                half _FoamAmount;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.positionWS.xz * _WaveScale;
                float t = _Time.y * _WaveSpeed;
                // İki katman gürültü zıt yönlere kayar; kesiştikleri ince bantlar "dalga çizgisi" olur.
                float a = noise(uv + float2(t, t * 0.6));
                float b = noise(uv * 1.7 - float2(t * 0.8, -t * 0.4));
                float band = 1.0 - abs(a - b) * 6.0;
                half foam = smoothstep(1.0 - _FoamAmount * 0.4, 1.0, band);

                // Uzakta biraz koyulaşır (ufuk derinliği).
                float dist = length(i.positionWS.xz - _WorldSpaceCameraPos.xz);
                half3 col = lerp(_BaseColor.rgb, _DeepColor.rgb, saturate(dist / 120.0));
                col = lerp(col, _FoamColor.rgb, foam * 0.75);
                col = MixFog(col, i.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }

    Fallback "Universal Render Pipeline/Unlit"
}
