using TMPro;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// Yazı stili yardımcıları (netlik iyileştirmesi): başlıklara koyu kontur ve alt gölge. TextMesh Pro'nun kendi gölgelendirici
    /// özellikleri kullanılır; yalnızca oyunda, yazının kendi malzeme kopyasına uygulanır (ortak font malzemesi değişmez).
    /// </summary>
    public static class TextStyle
    {
        public static readonly Color32 OutlineColor = new Color32(26, 16, 52, 255);

        /// <summary>Başlık: kalın kontur + aşağı doğru gölge.</summary>
        public static void ApplyTitle(TMP_Text text)
        {
            if (text == null || !Application.isPlaying || text.fontSharedMaterial == null)
            {
                return;
            }

            text.outlineWidth = 0.22f;
            text.outlineColor = OutlineColor;
            AddShadow(text.fontMaterial, 1f);
        }

        /// <summary>Malzemeye alt gölge (underlay) ekler. <paramref name="strength"/> 0-1.</summary>
        public static void AddShadow(Material material, float strength)
        {
            if (material == null || !material.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                return;
            }

            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.1f, 0.06f, 0.2f, 0.85f * Mathf.Clamp01(strength)));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.75f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.15f);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);
        }
    }
}
