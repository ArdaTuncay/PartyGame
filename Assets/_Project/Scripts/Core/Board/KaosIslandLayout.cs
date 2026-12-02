using System;
using System.Collections.Generic;

namespace Kaos.Board
{
    /// <summary>
    /// İlk masa haritası "Kaos Adası" (karar 2026-12-02: tek harita, dallı yollar). 44 kare:
    /// dikdörtgen bir ana halka (saat yönünde), ortadan geçen riskli bir kestirme (tuzak ve kaos dolu) ve
    /// üstte şans kareli bir koy dolambacı. Yıldız adayları iki yola da dağıtılmıştır; böylece yol seçimi
    /// yıldızın nerede olduğuna göre değişir.
    /// Kare kodları: S başlangıç, C altın, L kayıp, ? şans, T tuzak, K kaos, D dükkân; sonundaki * yıldız adayı demektir.
    /// </summary>
    public static class KaosIslandLayout
    {
        public const string Id = "kaos_island";

        public static BoardMap Create()
        {
            var b = new BoardMapBuilder();

            // Alt kenar: soldan sağa (0,0) → (10,0). İlk kare başlangıç; (5,0) birinci yol ayrımı.
            List<int> bottom = Segment(b, "S C D ? C C L C* K C C", i => (i, 0f));
            // Sağ kenar: aşağıdan yukarı (10,1) → (10,7).
            List<int> right = Segment(b, "C L C ?* C T C", i => (10f, i + 1));
            // Üst kenar: sağdan sola (9,7) → (0,7). (5,7) kestirmenin bittiği, (3,7) ikinci yol ayrımı.
            List<int> top = Segment(b, "C K C* C L D C ? C* C", i => (9 - i, 7f));
            // Sol kenar: yukarıdan aşağı (0,6) → (0,1); sonra başlangıca döner.
            List<int> left = Segment(b, "C T C C* L ?", i => (0f, 6 - i));
            // Orta kestirme: (5,1) → (5,6). Kısa ama riskli.
            List<int> center = Segment(b, "T K C* T K C", i => (5f, i + 1));
            // Koy dolambacı: (3,7)'den yukarı kıvrılıp (0,7)'ye iner. Uzun ama şanslı.
            List<int> cove = Segment(b, "? C ?* C", i => CovePoint(i));

            b.Chain(bottom);
            b.Link(bottom[bottom.Count - 1], right[0]);
            b.Chain(right);
            b.Link(right[right.Count - 1], top[0]);
            b.Chain(top);
            b.Link(top[top.Count - 1], left[0]);
            b.Chain(left);
            b.Link(left[left.Count - 1], bottom[0]);

            // Birinci ayrım (5,0): sırayla [ana yol, kestirme].
            b.Link(bottom[5], center[0]);
            b.Chain(center);
            b.Link(center[center.Count - 1], top[4]); // (5,7)

            // İkinci ayrım (3,7): sırayla [ana yol, koy].
            b.Link(top[6], cove[0]);
            b.Chain(cove);
            b.Link(cove[cove.Count - 1], top[9]); // (0,7)

            return b.Build(bottom[0]);
        }

        private static (float x, float z) CovePoint(int i)
        {
            switch (i)
            {
                case 0: return (3f, 8.2f);
                case 1: return (2f, 9.2f);
                case 2: return (1f, 9.2f);
                default: return (0f, 8.2f);
            }
        }

        internal static List<int> Segment(BoardMapBuilder b, string codes, Func<int, (float x, float z)> position)
        {
            string[] tokens = codes.Split(' ');
            var ids = new List<int>(tokens.Length);
            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i];
                bool star = token.EndsWith("*", StringComparison.Ordinal);
                (float x, float z) = position(i);
                ids.Add(b.Add(Parse(token[0]), x, z, star));
            }

            return ids;
        }

        internal static BoardTileType Parse(char code)
        {
            switch (code)
            {
                case 'S': return BoardTileType.Start;
                case 'C': return BoardTileType.Coin;
                case 'L': return BoardTileType.Loss;
                case '?': return BoardTileType.Lucky;
                case 'T': return BoardTileType.Trap;
                case 'K': return BoardTileType.Chaos;
                case 'D': return BoardTileType.Shop;
                default: throw new ArgumentException($"Bilinmeyen kare kodu: {code}");
            }
        }
    }
}
