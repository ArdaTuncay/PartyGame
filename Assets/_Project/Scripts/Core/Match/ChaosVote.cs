using System;
using System.Collections.Generic;
using System.Linq;

namespace Kaos.Match
{
    /// <summary>
    /// Twitch izleyici oylaması (C2, karar 2026-12-02): izleyiciler sohbete !1-!4 yazarak bir sonraki turun Kaos Kuralı'nı seçer.
    /// Her izleyicinin son oyu sayılır. Tur başlarken kazanan alınır ve oylar sıfırlanır. Beraberlikte listede önce gelen kazanır.
    /// Unity'ye ve ağa bağlı değildir (testli).
    /// </summary>
    public sealed class ChaosVote
    {
        /// <summary>Oy seçenekleri, sohbet komutu sırasıyla (!1 = Normal, !2 = Hızlı, !3 = Ağır, !4 = Çifte Puan).</summary>
        public static readonly RoundModifier[] Options =
        {
            RoundModifier.None, RoundModifier.Fast, RoundModifier.Slow, RoundModifier.DoublePoints,
        };

        private readonly Dictionary<string, int> _votes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Toplam oy veren izleyici.</summary>
        public int VoterCount => _votes.Count;

        /// <summary>Sohbet mesajını okur; "!1".."!4" ise oyu kaydeder (aynı kişinin önceki oyu değişir). Oy sayıldıysa true.</summary>
        public bool Submit(string user, string message)
        {
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(message))
            {
                return false;
            }

            string text = message.Trim();
            if (text.Length < 2 || text[0] != '!')
            {
                return false;
            }

            // "!2", "!2 hızlı olsun" gibi: ilk kelime komut.
            int end = text.IndexOf(' ');
            string command = end > 0 ? text.Substring(1, end - 1) : text.Substring(1);
            if (!int.TryParse(command, out int number) || number < 1 || number > Options.Length)
            {
                return false;
            }

            _votes[user.Trim()] = number - 1;
            return true;
        }

        /// <summary>Seçenek başına oy sayısı (Options sırasıyla).</summary>
        public int[] Tally()
        {
            var counts = new int[Options.Length];
            foreach (int option in _votes.Values)
            {
                counts[option]++;
            }

            return counts;
        }

        /// <summary>Kazanan kural; hiç oy yoksa null (oyun kendi zarını atar).</summary>
        public RoundModifier? Winner()
        {
            if (_votes.Count == 0)
            {
                return null;
            }

            int[] counts = Tally();
            int best = 0;
            for (int i = 1; i < counts.Length; i++)
            {
                if (counts[i] > counts[best])
                {
                    best = i;
                }
            }

            return Options[best];
        }

        /// <summary>Kazananı verir ve yeni oylama için sıfırlar.</summary>
        public RoundModifier? TakeWinner()
        {
            RoundModifier? winner = Winner();
            _votes.Clear();
            return winner;
        }

        public void Clear() => _votes.Clear();

        /// <summary>Twitch IRC satırından (PRIVMSG) kullanıcı adı ve mesajı çıkarır; sohbet mesajı değilse false.</summary>
        public static bool TryParsePrivMsg(string line, out string user, out string message)
        {
            user = null;
            message = null;
            if (string.IsNullOrEmpty(line) || line[0] != ':')
            {
                return false;
            }

            int space = line.IndexOf(' ');
            if (space < 0 || string.CompareOrdinal(line, space + 1, "PRIVMSG ", 0, 8) != 0)
            {
                return false;
            }

            int bang = line.IndexOf('!');
            int textStart = line.IndexOf(" :", space, StringComparison.Ordinal);
            if (bang < 1 || bang > space || textStart < 0)
            {
                return false;
            }

            user = line.Substring(1, bang - 1);
            message = line.Substring(textStart + 2);
            return true;
        }

        /// <summary>Kanal adını IRC biçimine çevirir ("#kanal", küçük harf); geçersizse null.</summary>
        public static string NormalizeChannel(string channel)
        {
            if (string.IsNullOrWhiteSpace(channel))
            {
                return null;
            }

            string c = channel.Trim().TrimStart('#').ToLowerInvariant();
            if (c.StartsWith("https://", StringComparison.Ordinal) || c.StartsWith("twitch.tv/", StringComparison.Ordinal) ||
                c.Contains("twitch.tv/"))
            {
                c = c.Substring(c.LastIndexOf('/') + 1);
            }

            return c.Length >= 3 && c.Length <= 25 && c.All(ch => char.IsLetterOrDigit(ch) || ch == '_') ? "#" + c : null;
        }
    }
}
