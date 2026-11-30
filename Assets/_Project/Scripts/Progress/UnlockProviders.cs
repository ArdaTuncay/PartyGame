using System;
using System.Collections.Generic;

namespace Kaos.Progress
{
    /// <summary>
    /// Bir öğenin (kostüm parçası, renk, yüz ifadesi) bu oyuncuya açık olup olmadığını söyler (F16.3 / F12.7).
    /// Gelir modeli kararı (K1/K4) verilene kadar kozmetiklerin nasıl kazanılacağı açık kalır: öğe yalnızca bu arayüze sorar,
    /// seviye, oyun içi para ya da satın alma arkasındaki sağlayıcı sonradan değiştirilebilir.
    /// </summary>
    public interface IUnlockProvider
    {
        /// <summary>Öğe açık mı? Bilinmeyen öğe kimliği için false.</summary>
        bool IsUnlocked(string itemId);
    }

    /// <summary>Hiçbir şey kilitli değil (geliştirme ve testler için; ücretsiz tüm kozmetik seçeneği).</summary>
    public sealed class AllUnlockedProvider : IUnlockProvider
    {
        public bool IsUnlocked(string itemId) => !string.IsNullOrEmpty(itemId);
    }

    /// <summary>Öğeler profil seviyesine göre açılır: öğe kimliği → gereken seviye.</summary>
    public sealed class LevelUnlockProvider : IUnlockProvider
    {
        private readonly Func<int> _level;
        private readonly Dictionary<string, int> _requirements;

        /// <param name="level">Şu anki seviye (ör. () =&gt; ProfileService.Current.Level).</param>
        /// <param name="requirements">Öğe kimliği → gereken seviye. Listede olmayan öğe kilitlidir.</param>
        public LevelUnlockProvider(Func<int> level, IDictionary<string, int> requirements)
        {
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _requirements = new Dictionary<string, int>(requirements ?? throw new ArgumentNullException(nameof(requirements)));
        }

        public bool IsUnlocked(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && _requirements.TryGetValue(itemId, out int required) && _level() >= required;
        }

        /// <summary>Öğenin gerektirdiği seviye; bilinmiyorsa -1.</summary>
        public int RequiredLevel(string itemId) => itemId != null && _requirements.TryGetValue(itemId, out int level) ? level : -1;
    }
}
