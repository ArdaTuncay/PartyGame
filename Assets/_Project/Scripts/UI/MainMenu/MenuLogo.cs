using Kaos.Settings;
using TMPro;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// Aşama E1: ana menüdeki oyun adını logo gibi gösterir: sarıdan turuncuya renk geçişi, kalın koyu kontur,
    /// derin alt gölge (3B his), hafif eğim ve yavaş "nefes alma". "Hareketi azalt" açıksa hareket etmez.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class MenuLogo : MonoBehaviour
    {
        [SerializeField] private Color top = new Color(1f, 0.93f, 0.35f);
        [SerializeField] private Color bottom = new Color(1f, 0.56f, 0.12f);
        [SerializeField] private float tiltDegrees = -4f;

        private TMP_Text _text;

        // Start: UIThemed'in başlık stili (OnEnable) uygulandıktan sonra üstüne yazar.
        private void Start()
        {
            _text = GetComponent<TMP_Text>();
            _text.color = Color.white; // Renk geçişi tepe rengiyle çarpılır; beyaz = geçiş olduğu gibi.
            _text.enableVertexGradient = true;
            _text.colorGradient = new VertexGradient(top, top, bottom, bottom);
            _text.outlineWidth = 0.4f;
            _text.outlineColor = TextStyle.OutlineColor;

            Material material = _text.fontMaterial;
            if (material.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.08f, 0.04f, 0.18f, 0.95f));
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -1f);
                material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.2f);
                material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
                material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.4f);
            }

            transform.localRotation = Quaternion.Euler(0f, 0f, tiltDegrees);
        }

        private void Update()
        {
            if (GameSettings.Current.reduceMotion)
            {
                transform.localScale = Vector3.one;
                return;
            }

            float s = 1f + Mathf.Sin(Time.unscaledTime * 1.8f) * 0.025f;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
