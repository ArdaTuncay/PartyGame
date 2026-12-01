using TMPro;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// Başlık yazısı stili (Aşama A2 kimlik): yazının kendi boyutunu koruyarak başlık yazı tipine (Bungee) geçirir, kontur ve gölge
    /// ekler, Türkçe büyük "İ" düzeltmesini takar. Boyutu temadan gelmeyen büyük yazılar için (oyun adı, geri sayım, ekran başlıkları).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class HeadingText : MonoBehaviour
    {
        [SerializeField] private UITheme theme;

        [Tooltip("Geniş harfli başlık fontu için boyut çarpanı.")]
        [SerializeField] private float sizeScale = 0.85f;

        private bool _applied;

        private void OnEnable()
        {
            if (_applied || theme == null || !Application.isPlaying)
            {
                return;
            }

            _applied = true;
            var text = GetComponent<TMP_Text>();
            if (theme.HeadingFont != null)
            {
                text.font = theme.HeadingFont;
            }

            float size = text.fontSize * sizeScale;
            text.fontSize = size;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Min(18f, size);
            text.enableAutoSizing = true;
            TextStyle.ApplyTitle(text);
            if (GetComponent<TurkishCaps>() == null)
            {
                gameObject.AddComponent<TurkishCaps>();
            }
        }
    }
}
