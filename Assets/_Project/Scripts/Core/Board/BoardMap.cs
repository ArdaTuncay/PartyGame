using System;
using System.Collections.Generic;
using System.Linq;

namespace Kaos.Board
{
    /// <summary>Masa karesinin türü (Kaos Turnuvası, karar 2026-12-02).</summary>
    public enum BoardTileType
    {
        Start = 0,
        /// <summary>Altın karesi: üstünde duran altın kazanır.</summary>
        Coin = 1,
        /// <summary>Kayıp karesi: üstünde duran altın kaybeder.</summary>
        Loss = 2,
        /// <summary>Şans karesi: rastgele ödül.</summary>
        Lucky = 3,
        /// <summary>Tuzak karesi: rastgele ceza.</summary>
        Trap = 4,
        /// <summary>Kaos karesi: herkesi etkileyebilen rastgele olay.</summary>
        Chaos = 5,

        /// <summary>Dükkân: içinden geçerken altınla eşya alınır.</summary>
        Shop = 6,
    }

    /// <summary>Masada bir kare: türü, düzlemdeki yeri (kare birimiyle) ve ileri bağlantıları.</summary>
    public sealed class BoardNode
    {
        private readonly List<int> _next = new List<int>();

        public BoardNode(int id, BoardTileType type, float x, float z, bool starCandidate)
        {
            Id = id;
            Type = type;
            X = x;
            Z = z;
            IsStarCandidate = starCandidate;
        }

        public int Id { get; }
        public BoardTileType Type { get; }

        /// <summary>Düzlemdeki yer (kare birimi). Görsel taraf bunu metreye çevirir.</summary>
        public float X { get; }
        public float Z { get; }

        /// <summary>Yıldız bu kareye konabilir mi?</summary>
        public bool IsStarCandidate { get; }

        /// <summary>İleri gidilebilen kareler; birden fazlaysa burası yol ayrımıdır.</summary>
        public IReadOnlyList<int> Next => _next;

        public bool IsJunction => _next.Count > 1;

        internal void AddNext(int id) => _next.Add(id);
    }

    /// <summary>
    /// Masa haritası: kareler ve tek yönlü bağlantılar (oyuncular hep ileri yürür). Unity'ye ve ağa bağlı değildir.
    /// Kuruluşta doğrulanır: her kareden ileri yol vardır, her kareye başlangıçtan ulaşılır, en az bir yıldız adayı vardır.
    /// </summary>
    public sealed class BoardMap
    {
        private readonly List<BoardNode> _nodes;
        private readonly int[,] _distance;

        public BoardMap(IEnumerable<BoardNode> nodes, int startNode)
        {
            _nodes = (nodes ?? throw new ArgumentNullException(nameof(nodes))).ToList();
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].Id != i)
                {
                    throw new ArgumentException($"Kare {i}'nin kimliği {_nodes[i].Id}; kimlikler sıra numarası olmalı.");
                }
            }

            if (startNode < 0 || startNode >= _nodes.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(startNode));
            }

            StartNode = startNode;
            Validate();
            _distance = ComputeDistances();
            foreach (BoardNode node in _nodes)
            {
                if (_distance[startNode, node.Id] < 0)
                {
                    throw new ArgumentException($"Kare {node.Id}'e başlangıçtan ulaşılamıyor.");
                }
            }
        }

        public IReadOnlyList<BoardNode> Nodes => _nodes;
        public int StartNode { get; }
        public int Count => _nodes.Count;

        public BoardNode this[int id] => _nodes[id];

        public IEnumerable<int> StarCandidates => _nodes.Where(n => n.IsStarCandidate).Select(n => n.Id);

        /// <summary>İleri yürüyerek <paramref name="from"/>'dan <paramref name="to"/>'ya en az kaç adım; ulaşılamıyorsa -1.</summary>
        public int Distance(int from, int to) => _distance[from, to];

        private void Validate()
        {
            if (!_nodes.Any(n => n.IsStarCandidate))
            {
                throw new ArgumentException("Haritada yıldız adayı kare yok.");
            }

            foreach (BoardNode node in _nodes)
            {
                if (node.Next.Count == 0)
                {
                    throw new ArgumentException($"Kare {node.Id} çıkmaz: ileri bağlantısı yok.");
                }

                foreach (int next in node.Next)
                {
                    if (next < 0 || next >= _nodes.Count || next == node.Id)
                    {
                        throw new ArgumentException($"Kare {node.Id} geçersiz kareye bağlı: {next}.");
                    }
                }

                if (node.Next.Distinct().Count() != node.Next.Count)
                {
                    throw new ArgumentException($"Kare {node.Id} aynı kareye iki kez bağlı.");
                }
            }
        }

        private int[,] ComputeDistances()
        {
            int n = _nodes.Count;
            var result = new int[n, n];
            var queue = new Queue<int>();
            for (int from = 0; from < n; from++)
            {
                for (int i = 0; i < n; i++)
                {
                    result[from, i] = -1;
                }

                result[from, from] = 0;
                queue.Enqueue(from);
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    foreach (int next in _nodes[current].Next)
                    {
                        if (result[from, next] < 0)
                        {
                            result[from, next] = result[from, current] + 1;
                            queue.Enqueue(next);
                        }
                    }
                }
            }

            return result;
        }
    }

    /// <summary>Harita kurma yardımcısı: kare ekle, bağla.</summary>
    public sealed class BoardMapBuilder
    {
        private readonly List<BoardNode> _nodes = new List<BoardNode>();

        public int Add(BoardTileType type, float x, float z, bool starCandidate = false)
        {
            var node = new BoardNode(_nodes.Count, type, x, z, starCandidate);
            _nodes.Add(node);
            return node.Id;
        }

        public void Link(int from, int to) => _nodes[from].AddNext(to);

        /// <summary>Verilen kareleri sırayla birbirine bağlar.</summary>
        public void Chain(IReadOnlyList<int> ids)
        {
            for (int i = 0; i + 1 < ids.Count; i++)
            {
                Link(ids[i], ids[i + 1]);
            }
        }

        public BoardMap Build(int startNode) => new BoardMap(_nodes, startNode);
    }
}
