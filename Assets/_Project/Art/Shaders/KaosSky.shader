// Aşama E6: parti gökyüzü — üç renkli yumuşak geçiş (tepe / ufuk / alt), ufukta hafif parıltı ve yavaşça kayan
// yumuşak bulutlar. Doku kullanmaz (indirme yok); bulutlar gürültü fonksiyonuyla hesaplanır.
Shader "Kaos/Sky"
{
    Properties
    {
        _TopColor ("Tepe", Color) = (0.30, 0.52, 0.96, 1)
        _HorizonColor ("Ufuk", Color) = (0.99, 0.82, 0.92, 1)
        _BottomColor ("Alt", Color) = (0.46, 0.50, 0.86, 1)
        _HorizonSharpness ("Ufuk keskinliği", Range(0.5, 8)) = 2.4
        _GlowColor ("Ufuk parıltısı", Color) = (1.0, 0.93, 0.75, 1)
        _GlowStrength ("Parıltı gücü", Range(0, 1)) = 0.35
        _CloudColor ("Bulut", Color) = (1, 1, 1, 1)
        _CloudShade ("Bulut gölgesi", Color) = (0.80, 0.80, 0.96, 1)
        _CloudCover ("Bulut miktarı", Range(0, 1)) = 0.48
        _CloudScale ("Bulut ölçeği", Float) = 1.6
        _CloudSpeed ("Bulut hızı", Float) = 0.012
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _TopColor, _HorizonColor, _BottomColor, _GlowColor, _CloudColor, _CloudShade;
            float _HorizonSharpness, _GlowStrength, _CloudCover, _CloudScale, _CloudSpeed;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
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
                float a = hash(i), b = hash(i + float2(1, 0)), c = hash(i + float2(0, 1)), d = hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0, amp = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += amp * noise(p);
                    p = p * 2.03 + 17.1;
                    amp *= 0.5;
                }
                return v;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;

                // Renk geçişi: ufuktan yukarı tepe rengine, aşağı alt rengine.
                float up = pow(saturate(y), 1.0 / _HorizonSharpness);
                float down = pow(saturate(-y), 0.6);
                float3 col = lerp(_HorizonColor.rgb, _TopColor.rgb, up);
                col = lerp(col, _BottomColor.rgb, down);

                // Ufukta ince sıcak parıltı.
                float glow = exp(-abs(y) * 9.0) * _GlowStrength;
                col += _GlowColor.rgb * glow;

                // Bulutlar: gökyüzü kubbesine yansıtılmış gürültü; ufka yaklaştıkça incelir.
                if (y > 0.0)
                {
                    float2 uv = d.xz / (y + 0.22) * _CloudScale;
                    uv += _Time.y * _CloudSpeed * float2(1.0, 0.35);
                    float n = fbm(uv);
                    float cloud = smoothstep(1.0 - _CloudCover, 1.0 - _CloudCover + 0.22, n);
                    cloud *= smoothstep(0.02, 0.25, y);
                    float shade = saturate((n - (1.0 - _CloudCover)) * 3.0);
                    float3 cloudCol = lerp(_CloudShade.rgb, _CloudColor.rgb, shade);
                    col = lerp(col, cloudCol, cloud * 0.9);
                }

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
