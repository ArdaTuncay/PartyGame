using TMPro;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// Arayüzün renkleri ve boyutları tek yerde (F09.1). Ortak düğme ve paneller buradan beslenir;
    /// görsel kaplama (F11.7) yalnızca bu dosyayı ve prefab'ları değiştirerek yapılır.
    /// </summary>
    [CreateAssetMenu(menuName = "KAOS/UI/Tema", fileName = "UITheme")]
    public sealed class UITheme : ScriptableObject
    {
        [Header("Panel")]
        [SerializeField] private Color panelColor = new Color(0.08f, 0.09f, 0.13f, 0.92f);

        [Header("Düğme")]
        [SerializeField] private Color buttonNormal = new Color(0.22f, 0.25f, 0.34f);
        [SerializeField] private Color buttonHighlighted = new Color(1f, 0.83f, 0.35f);
        [SerializeField] private Color buttonPressed = new Color(0.9f, 0.6f, 0.2f);
        [SerializeField] private Color buttonDisabled = new Color(0.22f, 0.25f, 0.34f, 0.45f);

        [Header("Yazı")]
        [SerializeField] private Color textColor = Color.white;
        [Min(8f)] [SerializeField] private float titleSize = 56f;
        [Min(8f)] [SerializeField] private float bodySize = 32f;
        [Min(8f)] [SerializeField] private float buttonTextSize = 34f;
        [Tooltip("Boşsa TextMesh Pro varsayılan fontu (Türkçe destekli font F09.2'de gelir).")]
        [SerializeField] private TMP_FontAsset font;

        [Tooltip("Panel ve düğmelerin yuvarlak köşe dokusu (9 parçalı). Boşsa köşeli kalır.")]
        [SerializeField] private Sprite roundedSprite;

        [Tooltip("Köşe yuvarlaklığı ölçeği: büyük sayı = küçük köşe.")]
        [SerializeField] private float panelCornerScale = 0.8f;
        [SerializeField] private float buttonCornerScale = 1.4f;

        public Sprite RoundedSprite => roundedSprite;
        public float PanelCornerScale => panelCornerScale;
        public float ButtonCornerScale => buttonCornerScale;

        public Color PanelColor => panelColor;
        public Color ButtonNormal => buttonNormal;
        public Color ButtonHighlighted => buttonHighlighted;
        public Color ButtonPressed => buttonPressed;
        public Color ButtonDisabled => buttonDisabled;
        public Color TextColor => textColor;
        public float TitleSize => titleSize;
        public float BodySize => bodySize;
        public float ButtonTextSize => buttonTextSize;
        public TMP_FontAsset Font => font;

        [Tooltip("Başlık ve düğme yazı tipi (Bungee). Boşsa Font kullanılır.")]
        [SerializeField] private TMP_FontAsset headingFont;

        [Tooltip("Başlık yazı tipi geniş harfli olduğu için boyut çarpanı.")]
        [SerializeField] private float headingScale = 0.8f;

        public TMP_FontAsset HeadingFont => headingFont != null ? headingFont : font;

        [Tooltip("Düğme ikonları için ikon yazı tipi (Material Icons Round, Apache 2.0).")]
        [SerializeField] private TMP_FontAsset iconFont;

        public TMP_FontAsset IconFont => iconFont;

        /// <summary>Oyunda son uygulanan tema (UIThemed doldurur); temaya bağlantısı olmayan ekranlar için.</summary>
        public static UITheme Active { get; set; }
        public float HeadingScale => headingFont != null ? headingScale : 1f;
    }
}
