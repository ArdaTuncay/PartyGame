namespace Kaos.UI
{
    /// <summary>Ayar ekranının çeviri anahtarları (UI tablosu).</summary>
    public static class SettingsTexts
    {
        public const string Open = "settings.open";
        public const string Title = "settings.title";
        public const string Language = "settings.language";             // Dil: {0}
        public const string LanguageNamePrefix = "settings.lang_";      // + dil kodu (tr, en)
        public const string Master = "settings.master";                 // Genel ses: %{0}
        public const string Music = "settings.music";
        public const string Sfx = "settings.sfx";
        public const string FullscreenOn = "settings.fullscreen_on";
        public const string FullscreenOff = "settings.fullscreen_off";
        public const string VSyncOn = "settings.vsync_on";
        public const string VSyncOff = "settings.vsync_off";
        public const string Quality = "settings.quality";               // Kalite: {0}
        public const string Resolution = "settings.resolution";         // Çözünürlük: {0}
        public const string Controls = "settings.controls";
        public const string Back = "settings.back";
        public const string Keyboard = "settings.keyboard";
        public const string Gamepad = "settings.gamepad";
        public const string MoveUp = "settings.act_move_up";
        public const string MoveDown = "settings.act_move_down";
        public const string MoveLeft = "settings.act_move_left";
        public const string MoveRight = "settings.act_move_right";
        public const string Jump = "settings.act_jump";
        public const string Grab = "settings.act_grab";
        public const string BindingRow = "settings.binding_row";         // {0}: {1}
        public const string PressKey = "settings.press_key";
        public const string Reset = "settings.reset";
        public const string LanguagePickTitle = "settings.language_pick_title";
        public const string LanguageCurrent = "settings.language_current";           // {0} (seçili)
        public const string LanguageConfirmTitle = "settings.language_confirm_title";
        public const string LanguageConfirmBody = "settings.language_confirm_body";   // Dil {0} olarak değiştirilecek.
        public const string Confirm = "settings.confirm";
        public const string Cancel = "settings.cancel";

        public static readonly string[] All =
        {
            Open, Title, Language, LanguageNamePrefix + "tr", LanguageNamePrefix + "en", Master, Music, Sfx,
            FullscreenOn, FullscreenOff, VSyncOn, VSyncOff, Quality, Resolution, Controls, Back, Keyboard, Gamepad,
            MoveUp, MoveDown, MoveLeft, MoveRight, Jump, Grab, BindingRow, PressKey, Reset,
            LanguagePickTitle, LanguageCurrent, LanguageConfirmTitle, LanguageConfirmBody, Confirm, Cancel,
        };
    }
}
