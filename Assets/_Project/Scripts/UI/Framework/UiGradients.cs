using System.Collections.Generic;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// Aşama E4: arayüz için kodla üretilen yumuşak dokular (indirme yok): dikey renk geçişi ve ortası parlak, kenarı saydam
    /// yuvarlak "hale". Bir kez üretilir, önbellekte tutulur.
    /// </summary>
    public static class UiGradients
    {
        private static readonly Dictionary<(Color, Color), Sprite> Verticals = new Dictionary<(Color, Color), Sprite>();
        private static Texture2D _radial;

        /// <summary>Yukarıdan aşağı renk geçişi (Image.sprite için; Image rengi beyaz kalmalı).</summary>
        public static Sprite Vertical(Color top, Color bottom)
        {
            if (Verticals.TryGetValue((top, bottom), out Sprite cached) && cached != null)
            {
                return cached;
            }

            const int height = 128;
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "UiVerticalGradient",
            };
            for (int y = 0; y < height; y++)
            {
                float t = y / (height - 1f); // 0 = alt.
                texture.SetPixel(0, y, Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, t)));
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 1, height), new Vector2(0.5f, 0.5f));
            Verticals[(top, bottom)] = sprite;
            return sprite;
        }

        /// <summary>Ortası beyaz, kenara doğru yumuşakça saydamlaşan daire (RawImage.texture için).</summary>
        public static Texture2D Radial()
        {
            if (_radial != null)
            {
                return _radial;
            }

            const int size = 128;
            _radial = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "UiRadialGlow",
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                    float a = Mathf.Clamp01(1f - d);
                    _radial.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }

            _radial.Apply();
            return _radial;
        }
    }
}
