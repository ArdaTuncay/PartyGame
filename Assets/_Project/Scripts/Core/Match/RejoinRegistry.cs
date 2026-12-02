using System.Collections.Generic;
using System.Linq;

namespace Kaos.Match
{
    /// <summary>
    /// Kopan oyuncunun aynı maça geri dönmesi (F19.2, geliştirme paketi 2026-12-02). Host her oyuncunun cihaz kimliğini (bağlantı jetonu)
    /// maçtaki kimliğiyle eşler. Maç sırasında çıkan "uzakta" sayılır (yerine bot oynar); aynı cihazdan yeniden bağlanırsa eski kimliğine,
    /// puanına ve karakterine döner. Maç sürerken yabancı bağlantı kabul edilmez. Ağdan bağımsızdır (testli).
    /// </summary>
    public sealed class RejoinRegistry
    {
        private readonly Dictionary<string, int> _byToken = new Dictionary<string, int>();
        private readonly HashSet<int> _away = new HashSet<int>();

        /// <summary>Maç sırasında çıkıp henüz dönmeyenler.</summary>
        public IReadOnlyCollection<int> Away => _away;

        /// <summary>Lobide katılan oyuncunun cihaz kimliği kaydedilir (boş kimlik kaydedilmez).</summary>
        public void Register(string token, int matchId)
        {
            if (string.IsNullOrEmpty(token) || matchId == 0)
            {
                return;
            }

            _byToken[token] = matchId;
        }

        /// <summary>Maç sırasında çıktı: geri dönebilir.</summary>
        public void MarkAway(int matchId)
        {
            if (_byToken.ContainsValue(matchId))
            {
                _away.Add(matchId);
            }
        }

        /// <summary>
        /// Bağlantı isteği kabul edilir mi? Lobideyken herkes; maç sürerken yalnızca bu maçtan çıkmış bir cihaz.
        /// </summary>
        public bool Accepts(string token, bool inMatch) => !inMatch || TryGetReturning(token, out _);

        /// <summary>Bu cihaz maçtan çıkmış bir oyuncuya mı ait? Öyleyse eski maç kimliği.</summary>
        public bool TryGetReturning(string token, out int matchId)
        {
            matchId = 0;
            return !string.IsNullOrEmpty(token) && _byToken.TryGetValue(token, out matchId) && _away.Contains(matchId);
        }

        /// <summary>Oyuncu geri döndü.</summary>
        public void MarkBack(int matchId) => _away.Remove(matchId);

        /// <summary>Lobiye dönülünce dönmeyenlerin koltuğu boşalır: kayıtları silinir.</summary>
        public void DropAway()
        {
            foreach (int id in _away.ToList())
            {
                Remove(id);
            }
        }

        /// <summary>Oyuncu lobiden tamamen ayrıldı.</summary>
        public void Remove(int matchId)
        {
            _away.Remove(matchId);
            foreach (string token in _byToken.Where(p => p.Value == matchId).Select(p => p.Key).ToList())
            {
                _byToken.Remove(token);
            }
        }
    }
}
