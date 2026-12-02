using System.Collections.Generic;

namespace Kaos.Board
{
    /// <summary>
    /// İkinci masa haritası "Kaos Gemisi" (geliştirme paketi 2026-12-02): 24 karelik kısa ve tuzaklı bir sekiz şekli.
    /// Başlangıçtan çıkan yol, geminin ortasındaki ana direğe (tek yol ayrımı) gelir; oradan sağ ya da sol güverte halkasına girilir ve
    /// halka yine direğe döner. Her halkanın içinden geçen riskli birer kestirme vardır. Küçük olduğu için oyuncular sık karşılaşır,
    /// yıldız sık el değiştirir. Kare kodları <see cref="KaosIslandLayout"/> ile aynıdır.
    /// </summary>
    public static class KaosShipLayout
    {
        public const string Id = "kaos_ship";

        public static BoardMap Create()
        {
            var b = new BoardMapBuilder();
            int start = b.Add(BoardTileType.Start, 5f, 1.2f);
            int mast = b.Add(BoardTileType.Chaos, 5f, 4.5f); // Ana direk: her turda kaos.

            // Sağ güverte: direkten saat yönünde dolaşıp direğe döner.
            (float, float)[] rightPts =
            {
                (6.2f, 3.4f), (7.4f, 2.4f), (8.6f, 1.8f), (9.8f, 2.4f), (10.6f, 3.6f),
                (10.6f, 5.4f), (9.8f, 6.6f), (8.6f, 7.2f), (7.4f, 6.6f), (6.2f, 5.6f),
            };
            List<int> right = Points(b, "C D C* L ? C T C* C L", rightPts);

            // Sol güverte: ayna görüntüsü.
            (float, float)[] leftPts =
            {
                (3.8f, 5.6f), (2.6f, 6.6f), (1.4f, 7.2f), (0.2f, 6.6f), (-0.6f, 5.4f),
                (-0.6f, 3.6f), (0.2f, 2.4f), (1.4f, 1.8f), (2.6f, 2.4f), (3.8f, 3.4f),
            };
            List<int> left = Points(b, "C L C* ? T C D C* C C", leftPts);

            // Kestirmeler: halkanın içinden kısa ama tehlikeli geçiş.
            int rightCut = b.Add(BoardTileType.Trap, 8.2f, 4.5f, starCandidate: true);
            int leftCut = b.Add(BoardTileType.Trap, 1.8f, 4.5f, starCandidate: true);

            b.Link(start, mast);
            b.Link(mast, right[0]);
            b.Link(mast, left[0]);
            b.Chain(right);
            b.Link(right[right.Count - 1], mast);
            b.Chain(left);
            b.Link(left[left.Count - 1], mast);

            // Sağ: 2. kareden kestirmeye, oradan 9. kareye. Sol: aynısı.
            b.Link(right[1], rightCut);
            b.Link(rightCut, right[8]);
            b.Link(left[1], leftCut);
            b.Link(leftCut, left[8]);
            return b.Build(start);
        }

        private static List<int> Points(BoardMapBuilder b, string codes, (float x, float z)[] points)
        {
            return KaosIslandLayout.Segment(b, codes, i => points[i]);
        }
    }

    /// <summary>Masa haritaları listesi (lobide seçilir; sıra ağda numara olarak gider, yalnızca sona eklenir).</summary>
    public static class BoardMaps
    {
        public const int Count = 2;

        public static BoardMap Create(int index) => index == 1 ? KaosShipLayout.Create() : KaosIslandLayout.Create();

        public static string IdOf(int index) => index == 1 ? KaosShipLayout.Id : KaosIslandLayout.Id;

        /// <summary>Haritanın çeviri anahtarı ("board.map.kaos_island").</summary>
        public static string NameKey(int index) => "board.map." + IdOf(index);
    }
}
