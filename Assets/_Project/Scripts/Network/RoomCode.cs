using System;
using System.Globalization;
using System.Text;

namespace Kaos.Network
{
    /// <summary>
    /// 6 haneli oda kodu: oda kuran oyuncu bir kod alır, diğerleri bu kodla katılır (vizyon Bölüm 3).
    /// Fusion gelince oturum adı (SessionName) olarak kullanılacak; ileride Steam daveti de aynı kodu taşıyabilir.
    /// </summary>
    public static class RoomCode
    {
        public const int Length = 6;

        private const int CodeCount = 1000000; // 000000 ile 999999 arası

        /// <summary>Rastgele 6 haneli bir kod üretir. Baştaki sıfırlar korunur (ör. "042917").</summary>
        public static string Generate(Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            return random.Next(0, CodeCount).ToString("D6", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Yapıştırılan metinden kodu çıkarır (C3): önce tam kod olarak dener, olmazsa metindeki ilk 6 haneli sayıyı alır
        /// (ör. "Hurly Burly'de bana katıl! Oda kodu: 042 917" → "042917"; aradaki tek boşluklar yok sayılır).
        /// </summary>
        public static bool TryExtract(string input, out string code)
        {
            if (TryNormalize(input, out code))
            {
                return true;
            }

            code = null;
            if (string.IsNullOrEmpty(input))
            {
                return false;
            }

            var digits = new StringBuilder(Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (c >= '0' && c <= '9')
                {
                    digits.Append(c);
                    continue;
                }

                bool innerSpace = c == ' ' && digits.Length > 0 && i + 1 < input.Length && input[i + 1] >= '0' && input[i + 1] <= '9';
                if (innerSpace)
                {
                    continue;
                }

                if (digits.Length == Length)
                {
                    break;
                }

                digits.Clear();
            }

            if (digits.Length != Length)
            {
                return false;
            }

            code = digits.ToString();
            return true;
        }

        /// <summary>
        /// Oyuncunun yazdığı kodu temizler (boşlukları atar) ve geçerliyse döndürür.
        /// Geçerli kod: tam 6 hane, yalnızca 0-9 rakamları.
        /// </summary>
        public static bool TryNormalize(string input, out string code)
        {
            code = null;
            if (string.IsNullOrEmpty(input))
            {
                return false;
            }

            var digits = new StringBuilder(Length);
            foreach (char c in input)
            {
                if (char.IsWhiteSpace(c))
                {
                    continue;
                }

                // char.IsDigit başka alfabelerin rakamlarını da kabul eder; yalnızca 0-9 isteniyor.
                if (c < '0' || c > '9' || digits.Length == Length)
                {
                    return false;
                }

                digits.Append(c);
            }

            if (digits.Length != Length)
            {
                return false;
            }

            code = digits.ToString();
            return true;
        }
    }
}
