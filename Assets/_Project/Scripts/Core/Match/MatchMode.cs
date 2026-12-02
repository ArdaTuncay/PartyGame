using System.Collections.Generic;

namespace Kaos.Match
{
    /// <summary>Maç modu (lobide oda sahibi seçer).</summary>
    public enum MatchMode
    {
        /// <summary>Her tur bir mini oyun; sıralama puanlarla (vizyon Bölüm 3).</summary>
        Classic = 0,

        /// <summary>Kaos Turnuvası (karar 2026-12-02): her tur önce masada zar + yürüyüş, sonra mini oyun; yıldız toplayan kazanır.</summary>
        Board = 1,
    }

    /// <summary>
    /// Maç sonu sıralamasının kaynağı. Klasik modda puan tablosu (<see cref="MatchScoreboard"/>), masa modunda
    /// yıldız + altın (Kaos Turnuvası). MatchFlow final düellosuna ve genel sıralamaya buradan karar verir.
    /// </summary>
    public interface IMatchRanking
    {
        /// <summary>Oyuncu grupları, en iyiden başlayarak; bir gruptakiler berabere.</summary>
        IEnumerable<IEnumerable<int>> GroupsBestFirst();

        /// <summary>Genel skor ekranında gösterilen sayı (klasikte puan, masada yıldız).</summary>
        int ScoreOf(int playerId);
    }
}
