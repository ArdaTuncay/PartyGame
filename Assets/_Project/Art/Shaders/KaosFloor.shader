// Aşama E6: arena zemini — malzemenin kendi rengi korunur, üstüne dünya koordinatına göre yumuşak karo deseni çizilir
// (ölçek her nesnede aynı kalır, UV gerekmez). Üst yüzde karolar ve hafif dama; yan yüzler biraz koyu (derinlik).
// Işık: ana ışık + gölge + ortam ışığı (yumuşak "toon" basamağı). Gölge/derinlik geçişleri URP Lit'ten alınır.
Shader "Kaos/Floor"
{
    Properties
    {
        [MainColor] _BaseColor ("Renk", Color) = (0.4, 0.8, 0.95, 1)
        _TileSize ("Karo boyu (metre)", Float) = 2
        _LineWidth ("Çizgi kalınlığı", Range(0, 0.2)) = 0.045
        _LineStrength ("Çizgi koyuluğu", Range(0, 1)) = 0.22
        _CheckerStrength ("Dama farkı", Range(0, 0.3)) = 0.06
        _SideDarken ("Yan yüz koyuluğu", Range(0, 1)) = 0.22
        _ShadowTint ("Gölge rengi", Color) = (0.55, 0.5, 0.85, 1)
        [Toggle] _ObjectSpace ("Nesneye bağlı desen (dönen/hareketli zemin)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _TileSize;
                float _LineWidth;
                half _LineStrength;
                half _CheckerStrength;
                half _SideDarken;
                half4 _ShadowTint;
                float _ObjectSpace;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float3 patternPos : TEXCOORD3; // Desen konumu: dünya ya da (ölçekli) nesne uzayı.
                float patternUp : TEXCOORD4;   // Desenin "üst yüz" ölçüsü.
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);

                // Nesne uzayında desen: nesneyle birlikte döner/kayar; ölçek çarpılır ki karolar her nesnede aynı boyda olsun.
                float3 scale = float3(length(GetObjectToWorldMatrix()._m00_m10_m20),
                                      length(GetObjectToWorldMatrix()._m01_m11_m21),
                                      length(GetObjectToWorldMatrix()._m02_m12_m22));
                float3 objPos = v.positionOS.xyz * scale;
                o.patternPos = lerp(p.positionWS, objPos, _ObjectSpace);
                o.patternUp = lerp(o.normalWS.y, normalize(v.normalOS).y, _ObjectSpace);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                half top = saturate((i.patternUp - 0.6) * 2.5); // 1 = üst yüz.

                // Karo deseni: yumuşak kenarlı çizgiler + hafif dama.
                float2 uv = i.patternPos.xz / max(_TileSize, 0.01);
                float2 cell = frac(uv);
                float2 edge = min(cell, 1.0 - cell);
                float d = min(edge.x, edge.y);
                float aa = fwidth(d) * 1.5;
                half grout = 1.0 - smoothstep(_LineWidth - aa, _LineWidth + aa, d);
                float2 id = floor(uv);
                half checker = fmod(abs(id.x + id.y), 2.0);

                half3 albedo = _BaseColor.rgb;
                albedo *= 1.0 + (checker - 0.5) * 2.0 * _CheckerStrength * top;
                albedo *= 1.0 - grout * _LineStrength * top;
                albedo *= 1.0 - (1.0 - top) * _SideDarken;

                // Işık: yumuşak basamaklı yayınık + gölge, gölgeli bölge mor tonlu (çizgi film hissi).
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                half ndl = saturate(dot(n, light.direction));
                half lit = smoothstep(0.0, 0.35, ndl) * light.shadowAttenuation;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
                    lit *= ao.directAmbientOcclusion;
                #endif
                half3 ambient = SampleSH(n);
                half3 shadowCol = albedo * _ShadowTint.rgb * 0.75;
                half3 col = lerp(shadowCol, albedo * light.color, lit) + albedo * ambient * 0.35;
                col = MixFog(col, i.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }

    Fallback "Universal Render Pipeline/Lit"
}
