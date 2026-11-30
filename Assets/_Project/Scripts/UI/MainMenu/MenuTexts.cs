namespace Kaos.UI
{
    /// <summary>
    /// Ana menünün çeviri anahtarları (UI tablosu; F09.3). Durum ve hata metinleri bağlantı katmanıyla ortak
    /// olduğu için DevLobbyTexts'te kalır (ConnectionMessages onları seçer).
    /// </summary>
    public static class MenuTexts
    {
        public const string Title = "menu.title";               // Oyunun adı (geçici; isim kararı F14)
        public const string Host = "menu.host";
        public const string Join = "menu.join";
        public const string Solo = "menu.solo";
        public const string Training = "menu.training";
        public const string Local = "menu.local";
        public const string Quick = "menu.quick";
        public const string Quit = "menu.quit";
        public const string JoinTitle = "menu.join_title";
        public const string JoinConfirm = "menu.join_confirm";
        public const string Back = "menu.back";

        /// <summary>Tüm anahtarlar (testler için).</summary>
        public static readonly string[] All = { Title, Host, Join, Solo, Training, Local, Quick, Quit, JoinTitle, JoinConfirm, Back };
    }
}
