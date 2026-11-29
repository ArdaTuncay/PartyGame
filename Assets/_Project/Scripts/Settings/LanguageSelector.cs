using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kaos.Settings
{
    /// <summary>
    /// Hangi dilin açılacağını seçer (F10.2): kayıtlı seçim varsa o; yoksa sistem dili Türkçe ise Türkçe,
    /// başka her şeyde İngilizce (desteklenen dillerde yoksa listenin ilki).
    /// </summary>
    public static class LanguageSelector
    {
        public const string Turkish = "tr";
        public const string English = "en";

        /// <summary>Sistem dilinden dil kodu (desteklenmeyen diller İngilizce sayılır).</summary>
        public static string FromSystem(SystemLanguage system)
        {
            return system == SystemLanguage.Turkish ? Turkish : English;
        }

        /// <param name="saved">Ayarlardaki dil kodu (boş = daha seçilmedi).</param>
        /// <param name="available">Tablolarda bulunan dil kodları.</param>
        public static string Resolve(string saved, SystemLanguage system, IReadOnlyList<string> available)
        {
            if (available == null || available.Count == 0)
            {
                return FromSystem(system);
            }

            if (!string.IsNullOrEmpty(saved) && available.Contains(saved))
            {
                return saved;
            }

            string byLanguage = FromSystem(system);
            return available.Contains(byLanguage) ? byLanguage : available[0];
        }

        /// <summary>Dil değiştirme düğmesi için sıradaki dil (sona gelince başa döner).</summary>
        public static string Next(string current, IReadOnlyList<string> available)
        {
            if (available == null || available.Count == 0)
            {
                return current;
            }

            int index = available.ToList().IndexOf(current);
            return available[(index + 1) % available.Count];
        }
    }
}
