namespace Kaos.UI
{
    /// <summary>Profil sayfasının çeviri anahtarları (UI tablosu; F16.4).</summary>
    public static class ProfileTexts
    {
        public const string Open = "profile.open";                       // Profil · Seviye {0}
        public const string Title = "profile.title";
        public const string Level = "profile.level";                     // Seviye {0}
        public const string Xp = "profile.xp";                           // Deneyim: {0} / {1}
        public const string XpMax = "profile.xp_max";                    // Deneyim: {0} (en yüksek seviye)
        public const string Matches = "profile.matches";                 // Maç: {0} oynandı · {1} galibiyet
        public const string Rounds = "profile.rounds";                   // Tur: {0} oynandı · {1} galibiyet
        public const string Streak = "profile.streak";                   // En uzun galibiyet serisi: {0}
        public const string BestMinigames = "profile.best_minigames";
        public const string MinigameLine = "profile.minigame_line";      // {0}: {1} / {2}

        public static readonly string[] All =
        {
            Open, Title, Level, Xp, XpMax, Matches, Rounds, Streak, BestMinigames, MinigameLine,
        };
    }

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
        public const string Region = "settings.region";                    // Hızlı oyun bölgesi: {0}
        public const string Accessibility = "settings.accessibility";
        public const string Credits = "settings.credits";                // Emeği Geçenler ve Lisanslar
        public const string CreditsIntro = "settings.credits_intro";
        public const string ColorblindOn = "settings.colorblind_on";
        public const string ColorblindOff = "settings.colorblind_off";
        public const string ReduceMotionOn = "settings.reduce_motion_on";
        public const string ReduceMotionOff = "settings.reduce_motion_off";
        public const string UiScale = "settings.ui_scale";                 // Arayüz boyutu: %{0}
        public const string AfkWarningOn = "settings.afk_warning_on";
        public const string AfkWarningOff = "settings.afk_warning_off";
        public const string ReplayOn = "settings.replay_on";
        public const string ReplayOff = "settings.replay_off";
        public const string TabGeneral = "settings.tab_general";
        public const string TabAudio = "settings.tab_audio";
        public const string TabVideo = "settings.tab_video";
        public const string TabGame = "settings.tab_game";

        public static readonly string[] All =
        {
            Credits, CreditsIntro, TabGeneral, TabAudio, TabVideo, TabGame,
            Open, Title, Language, LanguageNamePrefix + "tr", LanguageNamePrefix + "en", Master, Music, Sfx,
            FullscreenOn, FullscreenOff, VSyncOn, VSyncOff, Quality, Resolution, Controls, Back, Keyboard, Gamepad,
            MoveUp, MoveDown, MoveLeft, MoveRight, Jump, Grab, BindingRow, PressKey, Reset,
            LanguagePickTitle, LanguageCurrent, LanguageConfirmTitle, LanguageConfirmBody, Confirm, Cancel,
            Region, Accessibility, ColorblindOn, ColorblindOff, ReduceMotionOn, ReduceMotionOff, UiScale, AfkWarningOn, AfkWarningOff, ReplayOn, ReplayOff,
            Kaos.Settings.PhotonRegions.NameKey("eu"), Kaos.Settings.PhotonRegions.NameKey("tr"), Kaos.Settings.PhotonRegions.NameKey("us"),
            Kaos.Settings.PhotonRegions.NameKey("usw"), Kaos.Settings.PhotonRegions.NameKey("asia"), Kaos.Settings.PhotonRegions.NameKey("sa"),
            Kaos.Settings.PhotonRegions.NameKey("jp"), Kaos.Settings.PhotonRegions.NameKey("kr"), Kaos.Settings.PhotonRegions.NameKey("in"),
            Kaos.Settings.PhotonRegions.NameKey("au"), Kaos.Settings.PhotonRegions.NameKey("za"), Kaos.Settings.PhotonRegions.NameKey("cae"),
            Kaos.Settings.PhotonRegions.NameKey(""),
        };
    }
}
