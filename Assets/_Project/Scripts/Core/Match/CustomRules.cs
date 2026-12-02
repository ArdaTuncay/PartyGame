namespace Kaos.Match
{
    /// <summary>Oda sahibinin ayarlayabildiği özel kural (B3).</summary>
    public enum RuleKind
    {
        Gravity = 0,
        Speed = 1,
        Time = 2,
    }

    /// <summary>Özel kuralın seviyesi. Ağda sayı olarak gider; sıra sabit kalmalı.</summary>
    public enum RuleLevel
    {
        Low = 0,
        Normal = 1,
        High = 2,
    }

    /// <summary>
    /// Özel oyun kuralları (B3, karar 2026-12-02): yerçekimi, hız ve mini oyun süresi. Yalnızca maç sırasında uygulanır
    /// (lobide herkes normal). Sayılar oynanınca ayarlanır.
    /// </summary>
    public static class CustomRules
    {
        public const int KindCount = 3;

        /// <summary>Yerçekimi çarpanı: düşük yerçekiminde zıplama yaklaşık 1,8 kat yüksek, yüksekte 0,67 kat.</summary>
        public static float GravityScale(RuleLevel level) => level switch
        {
            RuleLevel.Low => 0.55f,
            RuleLevel.High => 1.5f,
            _ => 1f,
        };

        public static float SpeedScale(RuleLevel level) => level switch
        {
            RuleLevel.Low => 0.8f,
            RuleLevel.High => 1.25f,
            _ => 1f,
        };

        /// <summary>Mini oyun süre sınırının çarpanı (kısa / normal / uzun).</summary>
        public static float TimeScale(RuleLevel level) => level switch
        {
            RuleLevel.Low => 0.67f,
            RuleLevel.High => 1.5f,
            _ => 1f,
        };

        /// <summary>Düğmeye basınca sıradaki seviye (Normal → Yüksek → Düşük → Normal).</summary>
        public static RuleLevel Next(RuleLevel level) => level switch
        {
            RuleLevel.Normal => RuleLevel.High,
            RuleLevel.High => RuleLevel.Low,
            _ => RuleLevel.Normal,
        };

        public static bool IsValid(RuleKind kind, RuleLevel level) =>
            (int)kind >= 0 && (int)kind < KindCount && (int)level >= 0 && (int)level <= 2;
    }
}
