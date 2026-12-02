namespace Kaos.UI
{
    /// <summary>Görevler ve sezon ekranının çeviri anahtarları (B4). Görev metinleri "quest.&lt;kimlik&gt;" ({0} = hedef).</summary>
    public static class QuestTexts
    {
        public const string Title = "quest.title";                 // Görevler ve Sezon
        public const string Daily = "quest.daily";                 // Günlük görevler (her gece yenilenir)
        public const string Weekly = "quest.weekly";               // Haftalık görevler (her pazartesi yenilenir)
        public const string Progress = "quest.progress";           // {0}/{1}
        public const string Done = "quest.done";                   // Tamamlandı
        public const string Reward = "quest.reward";               // {0} altın
        public const string Completed = "quest.completed";         // Görev tamamlandı: {0} (+{1} altın)
        public const string SeasonLine = "quest.season_line";      // {0} sezonu · Sezon puanı: {1}
        public const string SeasonItem = "quest.season_item";      // {0} — {1} puanda açılır
        public const string SeasonItemOwned = "quest.season_item_owned"; // {0} — açıldı!
        public const string Winter = "season.winter";
        public const string Spring = "season.spring";
        public const string Summer = "season.summer";
        public const string Autumn = "season.autumn";

        public static string SeasonName(int season) => season switch
        {
            0 => Winter,
            1 => Spring,
            2 => Summer,
            _ => Autumn,
        };

        /// <summary>Tüm anahtarlar (testler için), görev metinleri dahil.</summary>
        public static string[] All
        {
            get
            {
                var list = new System.Collections.Generic.List<string>
                {
                    Title, Daily, Weekly, Progress, Done, Reward, Completed, SeasonLine, SeasonItem, SeasonItemOwned, Winter, Spring, Summer, Autumn,
                };
                foreach (Kaos.Progress.QuestDefinition q in Kaos.Progress.QuestBook.All)
                {
                    list.Add(q.TextKey);
                }

                return list.ToArray();
            }
        }
    }
}
