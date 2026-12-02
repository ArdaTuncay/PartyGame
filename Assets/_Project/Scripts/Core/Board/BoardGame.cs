using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;

namespace Kaos.Board
{
    /// <summary>Masa aşamasının o anki adımı.</summary>
    public enum BoardPhase
    {
        /// <summary>Masa aşaması dışında (mini oyun oynanıyor ya da maç başlamadı).</summary>
        Idle = 0,
        /// <summary>Sıradaki oyuncu zar atacak.</summary>
        WaitingRoll = 1,
        /// <summary>Oyuncu kare kare yürüyor.</summary>
        Moving = 2,
        /// <summary>Yol ayrımında: oyuncu yön seçecek.</summary>
        ChoosingPath = 3,
        /// <summary>Yıldız karesinden geçiyor ve altını yetiyor: alacak mı?</summary>
        StarOffer = 4,
        /// <summary>Durduğu karenin olayı gösteriliyor; ardından sıra sonrakine geçer.</summary>
        TurnResult = 5,
        /// <summary>Herkes oynadı; mini oyuna geçilecek.</summary>
        Finished = 6,

        /// <summary>Dükkândan geçiyor: eşya alacak mı?</summary>
        ShopOffer = 7,
    }

    /// <summary>
    /// Kaos Turnuvası masa kuralları (karar 2026-12-02): sıra, zar, kare kare yürüyüş, yol ayrımı, yıldız satın alma,
    /// kare olayları, mini oyun altını ve yıldız + altın sıralaması. Unity'ye ve ağa bağlı değildir; ağda yalnızca host
    /// işletir (tohumlu rastgele), ekranlar sonucu ağ alanlarından okur. Zamanlamayı (kaç saniyede bir adım) çağıran belirler:
    /// her çağrı tek bir adım ilerletir, böylece görsel taraf her adımı canlandırabilir.
    /// </summary>
    public sealed class BoardGame : IMatchRanking
    {
        private readonly Random _random;
        private readonly List<int> _turnOrder;
        private readonly Dictionary<int, int> _node = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _coins = new Dictionary<int, int>();
        private readonly Dictionary<int, int> _stars = new Dictionary<int, int>();
        private readonly List<int> _pathOptions = new List<int>();
        private readonly Dictionary<int, List<BoardItem>> _items = new Dictionary<int, List<BoardItem>>();
        private readonly HashSet<int> _doubleDice = new HashSet<int>();
        private bool _extraRoll;

        public BoardGame(BoardMap map, IEnumerable<int> players, int seed)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            _random = new Random(seed);
            var list = (players ?? throw new ArgumentNullException(nameof(players))).ToList();
            if (list.Count == 0 || list.Distinct().Count() != list.Count)
            {
                throw new ArgumentException("Oyuncu listesi boş olamaz ve aynı oyuncu iki kez olamaz.", nameof(players));
            }

            Players = list;
            foreach (int id in list)
            {
                _node[id] = map.StartNode;
                _coins[id] = BoardRules.StartCoins;
                _stars[id] = 0;
                _items[id] = new List<BoardItem>();
            }

            // Sıra maç başında rastgele belirlenir ve sabit kalır (Fisher-Yates).
            _turnOrder = list.ToList();
            for (int i = _turnOrder.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                (_turnOrder[i], _turnOrder[j]) = (_turnOrder[j], _turnOrder[i]);
            }

            List<int> far = map.StarCandidates.Where(c => map.Distance(map.StartNode, c) >= BoardRules.FirstStarMinDistance).ToList();
            List<int> pool = far.Count > 0 ? far : map.StarCandidates.ToList();
            StarNode = pool[_random.Next(pool.Count)];
        }

        public BoardMap Map { get; }

        /// <summary>Maça katılma sırasıyla oyuncular (ekranda bu sırayla gösterilir).</summary>
        public IReadOnlyList<int> Players { get; }

        /// <summary>Zar sırası (maç başında rastgele).</summary>
        public IReadOnlyList<int> TurnOrder => _turnOrder;

        public BoardPhase Phase { get; private set; } = BoardPhase.Idle;

        /// <summary>Sırası gelen oyuncu; masa aşaması dışında 0.</summary>
        public int CurrentPlayer => Phase == BoardPhase.Idle || Phase == BoardPhase.Finished ? 0 : _turnOrder[TurnIndex];

        /// <summary>Bu masa aşamasında kaçıncı oyuncunun sırası (0'dan).</summary>
        public int TurnIndex { get; private set; }

        public int StarNode { get; private set; }

        /// <summary>Son atılan zar (zar beklenirken 0).</summary>
        public int Dice { get; private set; }

        public int StepsLeft { get; private set; }

        /// <summary>Yol ayrımındaki seçenekler (kare kimlikleri, haritadaki sırayla).</summary>
        public IReadOnlyList<int> PathOptions => _pathOptions;

        /// <summary>Son olay; <see cref="EventSerial"/> her yeni olayda artar (ekran aynı olayı iki kez göstermesin).</summary>
        public BoardEvent LastEvent { get; private set; }

        public int EventSerial { get; private set; }

        /// <summary>Son mini oyunda kim kaç altın kazandı.</summary>
        public IReadOnlyDictionary<int, int> LastMinigameCoins { get; private set; } = new Dictionary<int, int>();

        public int NodeOf(int playerId) => _node[playerId];
        public int CoinsOf(int playerId) => _coins[playerId];
        public int StarsOf(int playerId) => _stars[playerId];

        /// <summary>Oyuncunun eşyaları (en fazla <see cref="BoardItems.MaxHeld"/>).</summary>
        public IReadOnlyList<BoardItem> ItemsOf(int playerId) => _items[playerId];

        /// <summary>Bir sonraki zarı çift zar mı?</summary>
        public bool HasDoubleDice(int playerId) => _doubleDice.Contains(playerId);

        // ---------------- Akış ----------------

        /// <summary>Yeni masa aşaması: sıra baştan başlar.</summary>
        public void BeginPhase()
        {
            if (Phase != BoardPhase.Idle && Phase != BoardPhase.Finished)
            {
                throw new InvalidOperationException($"Masa aşaması zaten sürüyor ({Phase}).");
            }

            TurnIndex = 0;
            StartTurn();
        }

        /// <summary>Masa aşaması bitti (mini oyuna geçiliyor).</summary>
        public void EndPhase()
        {
            Phase = BoardPhase.Idle;
            Dice = 0;
            StepsLeft = 0;
            _pathOptions.Clear();
        }

        /// <summary>Sırası gelen oyuncu zar atar (1-6, tohumlu rastgele).</summary>
        public int Roll()
        {
            int value = _random.Next(BoardRules.MinDice, BoardRules.MaxDice + 1);
            if (_doubleDice.Contains(CurrentPlayer))
            {
                value += _random.Next(BoardRules.MinDice, BoardRules.MaxDice + 1);
            }

            return Roll(value);
        }

        /// <summary>Belirli bir zar değeriyle (testler ve tekrar için).</summary>
        public int Roll(int value)
        {
            Require(BoardPhase.WaitingRoll);
            int max = _doubleDice.Contains(CurrentPlayer) ? BoardRules.MaxDice * 2 : BoardRules.MaxDice;
            if (value < BoardRules.MinDice || value > max)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, $"Zar 1-{max} olmalı.");
            }

            _doubleDice.Remove(CurrentPlayer);
            Dice = value;
            StepsLeft = value;
            Phase = BoardPhase.Moving;
            Raise(BoardEventKind.Rolled, CurrentPlayer, amount: value);
            return value;
        }

        /// <summary>Bir kare ilerler. Yol ayrımında durup seçim bekler; yıldız karesinde teklif bekler; adımlar bitince karenin olayı olur.</summary>
        public void Advance()
        {
            Require(BoardPhase.Moving);
            int player = CurrentPlayer;
            if (StepsLeft <= 0)
            {
                Land(player);
                return;
            }

            BoardNode here = Map[_node[player]];
            if (here.IsJunction)
            {
                _pathOptions.Clear();
                _pathOptions.AddRange(here.Next);
                Phase = BoardPhase.ChoosingPath;
                return;
            }

            MoveTo(player, here.Next[0]);
        }

        /// <summary>Yol ayrımında seçim (seçenek sırası, <see cref="PathOptions"/>).</summary>
        public void ChoosePath(int optionIndex)
        {
            Require(BoardPhase.ChoosingPath);
            if (optionIndex < 0 || optionIndex >= _pathOptions.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(optionIndex));
            }

            int target = _pathOptions[optionIndex];
            _pathOptions.Clear();
            Phase = BoardPhase.Moving;
            MoveTo(CurrentPlayer, target);
        }

        // ---------------- Eşyalar ve dükkân ----------------

        /// <summary>Zardan önce eşya kullanır (yalnızca zar beklenirken). Kullanılabilir değilse false.</summary>
        public bool UseItem(int slot)
        {
            Require(BoardPhase.WaitingRoll);
            int player = CurrentPlayer;
            List<BoardItem> items = _items[player];
            if (slot < 0 || slot >= items.Count || !BoardItems.IsUsable(items[slot]))
            {
                return false;
            }

            BoardItem item = items[slot];
            switch (item)
            {
                case BoardItem.DoubleDice:
                    if (!_doubleDice.Add(player))
                    {
                        return false; // Zaten hazır.
                    }

                    Raise(BoardEventKind.ItemUsed, player, amount: (int)item);
                    break;
                case BoardItem.Teleport:
                {
                    List<int> targets = Map.Nodes
                        .Where(n => n.Id != _node[player] && n.Type != BoardTileType.Start && n.Id != StarNode)
                        .Where(n =>
                        {
                            int d = Map.Distance(n.Id, StarNode);
                            return d >= BoardItems.TeleportMinDistance && d <= BoardItems.TeleportMaxDistance;
                        })
                        .Select(n => n.Id).ToList();
                    if (targets.Count == 0)
                    {
                        return false;
                    }

                    _node[player] = targets[_random.Next(targets.Count)];
                    Raise(BoardEventKind.Teleported, player, amount: (int)item);
                    break;
                }
                case BoardItem.CoinThief:
                {
                    int victim = RichestRival(player);
                    if (victim == 0)
                    {
                        return false;
                    }

                    if (TryShield(victim, player))
                    {
                        break;
                    }

                    int taken = Lose(victim, BoardItems.ThiefAmount);
                    Gain(player, taken);
                    Raise(BoardEventKind.ThiefStole, player, victim, taken);
                    break;
                }
            }

            items.RemoveAt(slot);
            return true;
        }

        /// <summary>Dükkân teklifine yanıt: eşya ya da <see cref="BoardItem.None"/> (geç). Alınamıyorsa (para/yer yok) false ve teklif sürer.</summary>
        public bool AnswerShop(BoardItem item)
        {
            Require(BoardPhase.ShopOffer);
            int player = CurrentPlayer;
            if (item != BoardItem.None)
            {
                int price = BoardItems.Price(item);
                if (Array.IndexOf(BoardItems.ShopStock, item) < 0 || _coins[player] < price || _items[player].Count >= BoardItems.MaxHeld)
                {
                    return false;
                }

                _coins[player] -= price;
                _items[player].Add(item);
                Raise(BoardEventKind.ItemBought, player, amount: (int)item);
            }

            Phase = BoardPhase.Moving;
            if (StepsLeft <= 0)
            {
                Land(player);
            }

            return true;
        }

        /// <summary>Dükkân teklif edilebilir mi (yer var ve en ucuzuna altın yetiyor)?</summary>
        public bool CanShop(int playerId) =>
            _items[playerId].Count < BoardItems.MaxHeld && _coins[playerId] >= BoardItems.CheapestPrice;

        /// <summary>Kalkan varsa kötü olayı engeller ve kalkanı harcar.</summary>
        private bool TryShield(int player, int attacker = 0)
        {
            List<BoardItem> items = _items[player];
            int index = items.IndexOf(BoardItem.Shield);
            if (index < 0)
            {
                return false;
            }

            items.RemoveAt(index);
            Raise(BoardEventKind.ShieldBlocked, player, attacker);
            return true;
        }

        /// <summary>Yıldız teklifine yanıt.</summary>
        public void AnswerStarOffer(bool buy)
        {
            Require(BoardPhase.StarOffer);
            int player = CurrentPlayer;
            if (buy)
            {
                _coins[player] -= BoardRules.StarPrice;
                _stars[player]++;
                Raise(BoardEventKind.StarBought, player, amount: BoardRules.StarPrice);
                MoveStar();
            }
            else
            {
                Raise(BoardEventKind.StarDeclined, player);
            }

            Phase = BoardPhase.Moving;
            if (StepsLeft <= 0)
            {
                Land(player);
            }
        }

        /// <summary>Kare olayı gösterildi; sıra sonraki oyuncuya geçer (Şans "bir daha at" çıktıysa aynı oyuncu yeniden atar).</summary>
        public void EndTurn()
        {
            Require(BoardPhase.TurnResult);
            if (_extraRoll)
            {
                _extraRoll = false;
                StartTurn();
                return;
            }

            TurnIndex++;
            if (TurnIndex >= _turnOrder.Count)
            {
                Phase = BoardPhase.Finished;
                Dice = 0;
                StepsLeft = 0;
                return;
            }

            StartTurn();
        }

        /// <summary>Mini oyun sıralamasına göre altın verir (düello turunda çağrılmaz).</summary>
        /// <param name="multiplier">Kaos Kuralı "çifte puan" çarpanı (masada altını katlar).</param>
        public void AwardMinigame(IEnumerable<PlayerPlacement> placements, int multiplier = 1)
        {
            var gained = new Dictionary<int, int>();
            foreach (PlayerPlacement p in placements ?? throw new ArgumentNullException(nameof(placements)))
            {
                if (!_coins.ContainsKey(p.PlayerId))
                {
                    continue;
                }

                int amount = BoardRules.MinigameCoins(p.Place) * Math.Max(1, multiplier);
                _coins[p.PlayerId] += amount;
                gained[p.PlayerId] = amount;
            }

            LastMinigameCoins = gained;
        }

        // ---------------- Sıralama (yıldız, sonra altın) ----------------

        public IEnumerable<IEnumerable<int>> GroupsBestFirst()
        {
            return Players
                .GroupBy(id => (_stars[id], _coins[id]))
                .OrderByDescending(g => g.Key.Item1)
                .ThenByDescending(g => g.Key.Item2)
                .Select(g => (IEnumerable<int>)g.ToList());
        }

        public int ScoreOf(int playerId) => _stars[playerId];

        // ---------------- İç işler ----------------

        private void StartTurn()
        {
            Phase = BoardPhase.WaitingRoll;
            Dice = 0;
            StepsLeft = 0;
            _pathOptions.Clear();
        }

        private void MoveTo(int player, int node)
        {
            _node[player] = node;
            StepsLeft--;
            if (Map[node].Type == BoardTileType.Shop && CanShop(player))
            {
                Phase = BoardPhase.ShopOffer;
                return;
            }

            if (node == StarNode)
            {
                if (_coins[player] >= BoardRules.StarPrice)
                {
                    Phase = BoardPhase.StarOffer;
                    return;
                }

                Raise(BoardEventKind.StarTooExpensive, player, amount: BoardRules.StarPrice);
            }
        }

        private void Land(int player)
        {
            Phase = BoardPhase.TurnResult;
            switch (Map[_node[player]].Type)
            {
                case BoardTileType.Coin:
                    Raise(BoardEventKind.CoinTile, player, amount: Gain(player, BoardRules.CoinTileAmount));
                    break;
                case BoardTileType.Loss:
                    if (!TryShield(player))
                    {
                        Raise(BoardEventKind.LossTile, player, amount: Lose(player, BoardRules.LossTileAmount));
                    }

                    break;
                case BoardTileType.Shop:
                    Raise(BoardEventKind.ShopTile, player);
                    break;
                case BoardTileType.Lucky:
                    Lucky(player);
                    break;
                case BoardTileType.Trap:
                    Trap(player);
                    break;
                case BoardTileType.Chaos:
                    Chaos(player);
                    break;
                default:
                    Raise(BoardEventKind.StartTile, player);
                    break;
            }
        }

        private void Lucky(int player)
        {
            int roll = _random.Next(4);
            int richest = RichestRival(player);
            if (roll == 3 && _items[player].Count < BoardItems.MaxHeld)
            {
                BoardItem gift = BoardItems.ShopStock[_random.Next(BoardItems.ShopStock.Length)];
                _items[player].Add(gift);
                Raise(BoardEventKind.LuckyItem, player, amount: (int)gift);
            }
            else if (roll == 1 && richest != 0 && _coins[richest] > 0 && !TryShield(richest, player))
            {
                int taken = Lose(richest, BoardRules.LuckyStealAmount);
                Gain(player, taken);
                Raise(BoardEventKind.LuckySteal, player, richest, taken);
            }
            else if (roll == 2)
            {
                _extraRoll = true;
                Raise(BoardEventKind.LuckyExtraRoll, player);
            }
            else
            {
                int amount = _random.Next(BoardRules.LuckyCoinsMin, BoardRules.LuckyCoinsMax + 1);
                Raise(BoardEventKind.LuckyCoins, player, amount: Gain(player, amount));
            }
        }

        private void Trap(int player)
        {
            if (TryShield(player))
            {
                return;
            }

            List<int> rivals = Rivals(player);
            if (_random.Next(2) == 1 && rivals.Count > 0)
            {
                int rival = rivals[_random.Next(rivals.Count)];
                int paid = Lose(player, BoardRules.TrapPayAmount);
                Gain(rival, paid);
                Raise(BoardEventKind.TrapPayRival, player, rival, paid);
            }
            else
            {
                int amount = _random.Next(BoardRules.TrapLoseMin, BoardRules.TrapLoseMax + 1);
                Raise(BoardEventKind.TrapLoseCoins, player, amount: Lose(player, amount));
            }
        }

        private void Chaos(int player)
        {
            List<int> rivals = Rivals(player);
            switch (_random.Next(4))
            {
                case 0 when rivals.Count > 0:
                {
                    int rival = rivals[_random.Next(rivals.Count)];
                    (_node[player], _node[rival]) = (_node[rival], _node[player]);
                    Raise(BoardEventKind.ChaosSwap, player, rival);
                    break;
                }
                case 1:
                    MoveStar();
                    Raise(BoardEventKind.ChaosStarMoved, player);
                    break;
                case 2:
                {
                    int total = Players.Sum(id => _coins[id]);
                    int share = total / Players.Count;
                    foreach (int id in Players)
                    {
                        _coins[id] = share;
                    }

                    // Bölünemeyen artık, olayı tetikleyene (kaosun küçük ödülü).
                    _coins[player] += total - share * Players.Count;
                    Raise(BoardEventKind.ChaosShareCoins, player, amount: share);
                    break;
                }
                default:
                    foreach (int id in Players)
                    {
                        Gain(id, BoardRules.ChaosEveryoneAmount);
                    }

                    Raise(BoardEventKind.ChaosEveryoneCoins, player, amount: BoardRules.ChaosEveryoneAmount);
                    break;
            }
        }

        /// <summary>Yıldızı başka bir aday kareye taşır (aynı yerde kalmaz).</summary>
        private void MoveStar()
        {
            List<int> pool = Map.StarCandidates.Where(c => c != StarNode).ToList();
            if (pool.Count > 0)
            {
                StarNode = pool[_random.Next(pool.Count)];
            }
        }

        private List<int> Rivals(int player) => Players.Where(id => id != player).ToList();

        private int RichestRival(int player)
        {
            int best = 0;
            foreach (int id in Players)
            {
                if (id != player && (best == 0 || _coins[id] > _coins[best]))
                {
                    best = id;
                }
            }

            return best;
        }

        private int Gain(int player, int amount)
        {
            _coins[player] += amount;
            return amount;
        }

        /// <summary>Altın 0'ın altına inmez; gerçekte kaybedilen miktarı döndürür.</summary>
        private int Lose(int player, int amount)
        {
            int lost = Math.Min(amount, _coins[player]);
            _coins[player] -= lost;
            return lost;
        }

        private void Raise(BoardEventKind kind, int player, int other = 0, int amount = 0)
        {
            LastEvent = new BoardEvent(kind, player, other, amount);
            EventSerial++;
        }

        private void Require(BoardPhase phase)
        {
            if (Phase != phase)
            {
                throw new InvalidOperationException($"Bu işlem {phase} adımında yapılır (şu an: {Phase}).");
            }
        }
    }
}
