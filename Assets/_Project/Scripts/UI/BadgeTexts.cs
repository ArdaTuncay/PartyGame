namespace Kaos.UI
{
    /// <summary>Rozet, unvan, zafer pozu ve emote metinleri (geliştirme paketi 2026-12-02).</summary>
    public static class BadgeTexts
    {
        public const string Header = "badge.header";           // Rozetler ({0}/{1})
        public const string Title = "badge.title";             // Unvan: {0}
        public const string NoTitle = "badge.no_title";        // Yok
        public const string VictoryPose = "badge.victory_pose"; // Zafer pozu: {0}

        public static string[] All
        {
            get
            {
                var list = new System.Collections.Generic.List<string> { Header, Title, NoTitle, VictoryPose };
                foreach (Kaos.Progress.BadgeDefinition b in Kaos.Progress.Badges.All)
                {
                    list.Add(b.NameKey);
                    list.Add(b.DescriptionKey);
                }

                list.AddRange(EmoteWheel.NameKeys);
                return list.ToArray();
            }
        }
    }
}
