using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace Kaos.UI
{
    /// <summary>
    /// Başlık fontu (Bungee) yalnızca büyük harf çizer ve küçük "i"yi noktasız "I" gibi gösterir. Türkçede bu yanlış olur
    /// ("İTİŞ" yerine "ITIŞ"). Bu bileşen, oyun Türkçeyken yazıdaki "i" harflerini "İ"ye çevirir. Diğer dillerde dokunmaz.
    /// UIThemed başlık ve düğme yazılarına kendiliğinden ekler.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class TurkishCaps : MonoBehaviour
    {
        private TMP_Text _text;

        /// <summary>Türkçe büyük harf düzeltmesi (testli): yalnızca "i" → "İ".</summary>
        public static string Fix(string value, bool turkish) =>
            !turkish || string.IsNullOrEmpty(value) || value.IndexOf('i') < 0 ? value : value.Replace('i', 'İ');

        private void Awake() => _text = GetComponent<TMP_Text>();

        private void OnEnable() => TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);

        private void OnDisable() => TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);

        private void Start() => Apply();

        private void OnTextChanged(Object changed)
        {
            if (changed == _text)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (_text == null)
            {
                return;
            }

            bool turkish = LocalizationSettings.HasSettings && LocalizationSettings.SelectedLocale != null &&
                           LocalizationSettings.SelectedLocale.Identifier.Code == "tr";
            string fixedText = Fix(_text.text, turkish);
            if (fixedText != _text.text)
            {
                _text.text = fixedText; // Yeniden değişiklik olayı gelir; artık "i" kalmadığı için döngü olmaz.
            }
        }
    }
}
