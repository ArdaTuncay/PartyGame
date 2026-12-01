// Karakter kenar çizgisi (F11.1 toon görünüm): "ters yüzey" yöntemi. Model yüzeyi normaller boyunca biraz şişirilir,
// yalnızca arka yüzleri koyu renkle çizilir; önde kalan asıl model bunu örter, kenarlarda ince çizgi kalır.
// Karakter parçalarına ikinci malzeme olarak eklenir (CharacterAppearance). Işık hesabı yoktur, ucuzdur.
Shader "Kaos/Outline"
{
    Properties
    {
        _OutlineColor ("Çizgi rengi", Color) = (0.12, 0.09, 0.16, 1)
        _OutlineWidth ("Çizgi kalınlığı", Range(0, 0.1)) = 0.018
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                positionWS += normalWS * _OutlineWidth;
                output.positionCS = TransformWorldToHClip(positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
