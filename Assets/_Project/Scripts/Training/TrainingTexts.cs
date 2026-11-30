namespace Kaos.UI
{
    /// <summary>Antrenman ekranının çeviri anahtarları (UI tablosu; F17.1).</summary>
    public static class TrainingTexts
    {
        public const string Title = "training.title";                 // Antrenman {0}/{1}
        public const string Move = "training.move";                   // Hareket et: {0}
        public const string Jump = "training.jump";                   // Zıpla: {0}
        public const string Grab = "training.grab";                   // Bir kutuyu ya da kuklayı tut: {0}
        public const string Throw = "training.throw";                 // Tuşu basılı tutup bırakarak fırlat
        public const string Target = "training.target";               // Kuklayı parlayan halkaya fırlat
        public const string Done = "training.done";                   // Antrenman tamamlandı! ...
        public const string Tip = "training.tip";                     // Tutulursan tuşlara hızlı bas...
        public const string Dummy = "training.dummy";                 // Kukla

        public static readonly string[] All = { Title, Move, Jump, Grab, Throw, Target, Done, Tip, Dummy };
    }
}
