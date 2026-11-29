using System.Collections.Generic;
using System.Linq;

namespace Kaos.Match
{
    /// <summary>
    /// İzleyici modunun seçim mantığı (F09 Adım 8; ağsız, Unity'siz). Elenen oyuncu Sağ/Sol ile hayatta kalanlar
    /// arasında dolaşır, Yukarı ile ortak görünüme (hepsi) döner. Seçili oyuncu elenirse ortak görünüme düşer.
    /// Kamera tarafı (Cinemachine hedefi) bu sınıfın sonucunu okur.
    /// </summary>
    public sealed class SpectatorSelector
    {
        /// <summary>Ortak görünümü belirten değer (hiçbir oyuncuyu izlemiyor).</summary>
        public const int Overview = 0;

        private List<int> _alive = new List<int>();

        /// <summary>Şu an izlenen oyuncu; <see cref="Overview"/> ise ortak görünüm.</summary>
        public int Selected { get; private set; } = Overview;

        public bool IsOverview => Selected == Overview;

        /// <summary>Hayatta kalanların güncel listesi (sıralı). Seçili oyuncu listede yoksa ortak görünüme döner.</summary>
        public void SetAlive(IEnumerable<int> alivePlayers)
        {
            _alive = (alivePlayers ?? Enumerable.Empty<int>()).Where(id => id != Overview).Distinct().OrderBy(id => id).ToList();
            if (Selected != Overview && !_alive.Contains(Selected))
            {
                Selected = Overview;
            }
        }

        /// <summary>Sağdaki sonraki oyuncu (ortak görünümdeyken ilk oyuncu). Kimse yoksa ortak görünüm.</summary>
        public void Next() => Step(+1);

        /// <summary>Soldaki önceki oyuncu (ortak görünümdeyken son oyuncu).</summary>
        public void Previous() => Step(-1);

        /// <summary>Ortak görünüme döner.</summary>
        public void ShowOverview() => Selected = Overview;

        private void Step(int direction)
        {
            if (_alive.Count == 0)
            {
                Selected = Overview;
                return;
            }

            int index = _alive.IndexOf(Selected);
            if (index < 0)
            {
                index = direction > 0 ? -1 : 0; // Ortak görünümden: Sağ → ilk, Sol → son.
            }

            Selected = _alive[((index + direction) % _alive.Count + _alive.Count) % _alive.Count];
        }
    }
}
