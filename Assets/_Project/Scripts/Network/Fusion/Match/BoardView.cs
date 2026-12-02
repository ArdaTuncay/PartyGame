using System.Collections.Generic;
using System.Linq;
using Kaos.Board;
using Kaos.Cosmetics;
using Kaos.Player;
using Kaos.UI;
using TMPro;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Kaos Turnuvası masa sahnesinin görüntüsü (B1). Haritayı (<see cref="KaosIslandLayout"/>, herkeste aynı) karelerden ve yollardan kurar,
    /// her oyuncu için kostümlü bir piyon (ağ karakteri değil, fiziği yok) koyar ve <see cref="BoardDirector"/>'ın ağ alanlarına göre
    /// kare kare zıplatır. Yıldızı, yol ayrımı oklarını ve kamerayı da yönetir; bu bilgisayardaki oyuncuların tuşlarını okuyup
    /// sıraları geldiğinde host'a RPC gönderir. Yalnızca görüntüdür: kuralları host'taki BoardGame işletir.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        [Header("Görünüm")]
        [Tooltip("Kareler arası mesafe (m): harita kare birimiyle tanımlıdır.")]
        [SerializeField] private float tileSpacing = 2.6f;
        [SerializeField] private float tileRadius = 0.95f;
        [Tooltip("Karelerin ve yolların malzemesi (renk kodla verilir; URP Lit tabanlı bir malzeme).")]
        [SerializeField] private Material baseMaterial;
        [Tooltip("Yıldız modeli (KayKit star).")]
        [SerializeField] private GameObject starModel;
        [Tooltip("Piyonların animasyon denetleyicisi (KaosCharacter).")]
        [SerializeField] private RuntimeAnimatorController animator;
        [SerializeField] private float characterScale = 0.75f;
        [SerializeField] private TMP_FontAsset iconFont;

        [Header("Kamera")]
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 9.5f, -7.5f);
        [SerializeField] private Vector3 overviewOffset = new Vector3(0f, 26f, -17f);
        [SerializeField] private float cameraSmoothing = 3f;

        [Header("Zamanlama")]
        [SerializeField] private float hopSeconds = 0.28f;
        [SerializeField] private float hopHeight = 0.7f;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int StateId = Animator.StringToHash("State");

        private static readonly Color CoinColor = new Color(0.30f, 0.62f, 1f);
        private static readonly Color LossColor = new Color(1f, 0.36f, 0.36f);
        private static readonly Color LuckyColor = new Color(0.40f, 0.84f, 0.42f);
        private static readonly Color TrapColor = new Color(0.62f, 0.38f, 1f);
        private static readonly Color ChaosColor = new Color(1f, 0.62f, 0.22f);
        private static readonly Color StartColor = new Color(0.97f, 0.97f, 0.97f);
        private static readonly Color ShopColor = new Color(0.98f, 0.78f, 0.28f);
        private static readonly Color PathColor = new Color(0.96f, 0.88f, 0.70f);

        private BoardMap _map;
        private readonly Dictionary<int, Vector3> _tilePositions = new Dictionary<int, Vector3>();
        private readonly Piece[] _pieces = new Piece[BoardDirector.MaxSlots];
        private Transform _star;
        private int _shownStarNode = -1;
        private float _starPop;
        private readonly GameObject[] _arrows = new GameObject[2];
        private int _selectedPath;
        private float _lastHorizontal;
        private Vector3 _boardCenter;
        private float _celebrateUntil;
        private int _celebrateSlot = -1;
        private int _shownEventSerial = -1;

        /// <summary>Yol ayrımında bu bilgisayarın seçtiği yön (ekran vurgusu için).</summary>
        public int SelectedPath => _selectedPath;

        /// <summary>Kullanılmak üzere seçili eşya yuvası (0/1).</summary>
        public int SelectedItemSlot { get; private set; }

        /// <summary>Dükkânda seçili seçenek: <see cref="BoardItems.ShopStock"/> sırası; son seçenek "geç".</summary>
        public int ShopSelection { get; private set; }

        public static BoardView Instance { get; private set; }

        private int _builtMap = -1;

        private sealed class Piece
        {
            public int PlayerId;
            public Transform Root;
            public Animator Animator;
            public int Node = -1;
            public Vector3 From;
            public Vector3 To;
            public float HopTime = 1f;
            public float HopLength = 1f;
            public bool Landed = true;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Haritayı ağdan gelen numaraya göre kurar (herkes aynı haritayı görür). Kaos Adası'nın sahne dekoru yalnızca onda açıktır.</summary>
        private void BuildFor(int mapIndex)
        {
            _builtMap = mapIndex;
            _map = BoardMaps.Create(mapIndex);
            BuildBoard();
            GameObject islandDecor = GameObject.Find("Decor_Board");
            if (islandDecor != null)
            {
                islandDecor.SetActive(mapIndex == 0);
            }

            // Kaos Gemisi suyun üstünde yüzer: ada zemini gizlenir.
            GameObject island = GameObject.Find("Island");
            if (island != null)
            {
                island.SetActive(mapIndex == 0);
            }

            if (mapIndex == 1)
            {
                BuildShipDecor();
            }

            if (viewCamera == null)
            {
                viewCamera = Camera.main;
            }

            if (viewCamera != null)
            {
                viewCamera.transform.position = _boardCenter + overviewOffset;
                viewCamera.transform.LookAt(_boardCenter);
            }
        }

        /// <summary>Kaos Gemisi: karelerin altında tahta güverte, ortada direk ve bayrak.</summary>
        private void BuildShipDecor()
        {
            var root = new GameObject("Decor_Ship").transform;
            root.SetParent(transform, false);
            Vector3 min = Vector3.positiveInfinity;
            Vector3 max = Vector3.negativeInfinity;
            foreach (Vector3 p in _tilePositions.Values)
            {
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }

            Vector3 center = (min + max) * 0.5f;
            Vector3 size = max - min + new Vector3(6f, 0f, 6f);
            GameObject deck = Primitive(PrimitiveType.Cube, root, "Deck", new Color(0.62f, 0.43f, 0.26f));
            deck.transform.localPosition = new Vector3(center.x, -0.15f, center.z);
            deck.transform.localScale = new Vector3(size.x, 0.3f, size.z);
            GameObject hull = Primitive(PrimitiveType.Cube, root, "Hull", new Color(0.45f, 0.29f, 0.18f));
            hull.transform.localPosition = new Vector3(center.x, -0.9f, center.z);
            hull.transform.localScale = new Vector3(size.x + 1.2f, 1.2f, size.z + 1.2f);

            Vector3 mastFoot = _tilePositions.Count > 1 ? _tilePositions[1] : center;
            GameObject mast = Primitive(PrimitiveType.Cylinder, root, "Mast", new Color(0.5f, 0.33f, 0.2f));
            mast.transform.localPosition = mastFoot + new Vector3(0f, 4f, 1.6f);
            mast.transform.localScale = new Vector3(0.5f, 4f, 0.5f);
            GameObject sail = Primitive(PrimitiveType.Cube, root, "Sail", new Color(0.97f, 0.95f, 0.88f));
            sail.transform.localPosition = mastFoot + new Vector3(0f, 6.6f, 1.9f);
            sail.transform.localScale = new Vector3(3.2f, 2.2f, 0.12f);
            GameObject flag = Primitive(PrimitiveType.Cube, root, "Flag", new Color(1f, 0.36f, 0.36f));
            flag.transform.localPosition = mastFoot + new Vector3(0.7f, 8.2f, 1.6f);
            flag.transform.localScale = new Vector3(1.4f, 0.8f, 0.06f);
        }

        // ---------------- Kurulum ----------------

        private Vector3 TilePosition(int node)
        {
            BoardNode n = _map[node];
            return new Vector3(n.X * tileSpacing, 0f, n.Z * tileSpacing);
        }

        private void BuildBoard()
        {
            var root = new GameObject("Board").transform;
            root.SetParent(transform, false);
            Vector3 min = Vector3.positiveInfinity;
            Vector3 max = Vector3.negativeInfinity;

            foreach (BoardNode node in _map.Nodes)
            {
                Vector3 p = TilePosition(node.Id);
                _tilePositions[node.Id] = p;
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);

                bool start = node.Type == BoardTileType.Start;
                float radius = start ? tileRadius * 1.35f : tileRadius;
                GameObject tile = Primitive(PrimitiveType.Cylinder, root, $"Tile_{node.Id}_{node.Type}", ColorOf(node.Type));
                tile.transform.localPosition = p + Vector3.up * 0.08f;
                tile.transform.localScale = new Vector3(radius * 2f, 0.08f, radius * 2f);

                // Kenar halkası: kare daha "oyun taşı" görünsün.
                GameObject rim = Primitive(PrimitiveType.Cylinder, root, "Rim", Color.Lerp(ColorOf(node.Type), Color.black, 0.35f));
                rim.transform.localPosition = p + Vector3.up * 0.02f;
                rim.transform.localScale = new Vector3(radius * 2.18f, 0.05f, radius * 2.18f);

                string icon = IconOf(node.Type);
                if (icon != null)
                {
                    AddIcon(root, p, icon);
                }
            }

            foreach (BoardNode node in _map.Nodes)
            {
                foreach (int next in node.Next)
                {
                    AddPath(root, _tilePositions[node.Id], _tilePositions[next]);
                }
            }

            _boardCenter = (min + max) * 0.5f;

            if (starModel != null)
            {
                _star = Instantiate(starModel, root).transform;
                _star.name = "Star";
                _star.gameObject.SetActive(false);
                foreach (Collider c in _star.GetComponentsInChildren<Collider>(true))
                {
                    Destroy(c);
                }
            }

            for (int i = 0; i < _arrows.Length; i++)
            {
                _arrows[i] = Primitive(PrimitiveType.Cube, root, $"PathArrow_{i}", Color.white);
                _arrows[i].transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
                _arrows[i].SetActive(false);
            }
        }

        private void AddPath(Transform root, Vector3 a, Vector3 b)
        {
            Vector3 dir = b - a;
            float length = dir.magnitude - tileRadius * 2f;
            if (length <= 0.05f)
            {
                return;
            }

            GameObject plank = Primitive(PrimitiveType.Cube, root, "Path", PathColor);
            plank.transform.localPosition = (a + b) * 0.5f + Vector3.up * 0.04f;
            plank.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            plank.transform.localScale = new Vector3(0.55f, 0.06f, length);
        }

        private void AddIcon(Transform root, Vector3 position, string icon)
        {
            var go = new GameObject("Icon");
            go.transform.SetParent(root, false);
            go.transform.localPosition = position + Vector3.up * 0.2f; // Karenin üst yüzü 0,16 m'de.
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var text = go.AddComponent<TextMeshPro>();
            if (iconFont != null)
            {
                text.font = iconFont;
            }

            text.text = icon;
            text.fontSize = 7f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1f, 1f, 1f, 0.95f);
            text.rectTransform.sizeDelta = new Vector2(2f, 2f);
        }

        private GameObject Primitive(PrimitiveType type, Transform parent, string name, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            Destroy(go.GetComponent<Collider>());
            var renderer = go.GetComponent<Renderer>();
            if (baseMaterial != null)
            {
                var m = new Material(baseMaterial);
                m.SetColor("_BaseColor", color);
                m.color = color;
                renderer.sharedMaterial = m;
            }
            else
            {
                renderer.material.color = color;
            }

            return go;
        }

        private static Color ColorOf(BoardTileType type) => type switch
        {
            BoardTileType.Coin => CoinColor,
            BoardTileType.Loss => LossColor,
            BoardTileType.Lucky => LuckyColor,
            BoardTileType.Trap => TrapColor,
            BoardTileType.Chaos => ChaosColor,
            BoardTileType.Shop => ShopColor,
            _ => StartColor,
        };

        /// <summary>Karenin üstündeki simge (dilden bağımsız işaretler).</summary>
        private static string IconOf(BoardTileType type) => type switch
        {
            BoardTileType.Coin => "+",
            BoardTileType.Loss => "-",
            BoardTileType.Lucky => "?",
            BoardTileType.Trap => "!",
            BoardTileType.Chaos => "!?",
            BoardTileType.Shop => "$",
            _ => null,
        };

        /// <summary>Kare rengi (arayüz de aynı renkleri kullanır).</summary>
        public static Color TileColor(BoardTileType type) => ColorOf(type);

        // ---------------- Her kare ----------------

        private void Update()
        {
            MatchManager match = MatchManager.Instance;
            BoardDirector director = BoardDirector.Instance;
            if (match == null || director == null || director.Object == null || !director.Object.IsValid)
            {
                return;
            }

            if (_builtMap != director.MapIndex)
            {
                if (_builtMap >= 0)
                {
                    return; // Harita sahne içinde değişmez.
                }

                BuildFor(Mathf.Clamp(director.MapIndex, 0, BoardMaps.Count - 1));
            }

            UpdatePieces(match, director);
            UpdateStar(director);
            UpdateArrows(director);
            UpdateCelebration(director, match);
            UpdateCamera(director, match);
            ReadLocalInput(match, director);
        }

        private void UpdatePieces(MatchManager match, BoardDirector director)
        {
            for (int slot = 0; slot < BoardDirector.MaxSlots; slot++)
            {
                int id = match.PlayerInSlot(slot);
                Piece piece = _pieces[slot];
                if (id == 0)
                {
                    if (piece != null)
                    {
                        Destroy(piece.Root.gameObject);
                        _pieces[slot] = null;
                    }

                    continue;
                }

                if (piece == null || piece.PlayerId != id)
                {
                    if (piece != null)
                    {
                        Destroy(piece.Root.gameObject);
                    }

                    piece = _pieces[slot] = CreatePiece(match, slot, id);
                }

                int node = director.NodeInSlot(slot);
                if (node < 0 || node >= _map.Count)
                {
                    continue;
                }

                Vector3 target = _tilePositions[node] + SlotOffset(slot) + Vector3.up * 0.14f;
                if (piece.Node < 0)
                {
                    piece.Node = node;
                    piece.Root.position = piece.From = piece.To = target;
                }
                else if (node != piece.Node)
                {
                    // Komşu kare ise bir zıplama; ışınlanma (kaos yer değiştirme) ise daha uzun bir uçuş.
                    bool adjacent = _map[piece.Node].Next.Contains(node);
                    piece.From = piece.Root.position;
                    piece.To = target;
                    piece.HopLength = adjacent ? hopSeconds : hopSeconds * 3f;
                    piece.HopTime = 0f;
                    piece.Node = node;
                    piece.Landed = false;
                }

                piece.HopTime += Time.deltaTime;
                float t = Mathf.Clamp01(piece.HopTime / piece.HopLength);
                Vector3 pos = Vector3.Lerp(piece.From, piece.To, t);
                float height = piece.HopLength > hopSeconds ? hopHeight * 3f : hopHeight;
                pos.y += Mathf.Sin(t * Mathf.PI) * height;
                piece.Root.position = pos;
                if (t >= 1f && !piece.Landed)
                {
                    piece.Landed = true;
                    Kaos.Effects.VfxService.Play(Kaos.Effects.VfxId.Dust, piece.To);
                }

                Vector3 flat = piece.To - piece.From;
                flat.y = 0f;
                if (t < 1f && flat.sqrMagnitude > 0.01f)
                {
                    piece.Root.rotation = Quaternion.Slerp(piece.Root.rotation, Quaternion.LookRotation(flat), Time.deltaTime * 12f);
                }
                else if (t >= 1f && viewCamera != null)
                {
                    // Dururken kameraya dönük (kostüm görünsün).
                    Vector3 toCam = viewCamera.transform.position - piece.Root.position;
                    toCam.y = 0f;
                    if (toCam.sqrMagnitude > 0.01f)
                    {
                        piece.Root.rotation = Quaternion.Slerp(piece.Root.rotation, Quaternion.LookRotation(toCam), Time.deltaTime * 4f);
                    }
                }

                if (piece.Animator != null)
                {
                    piece.Animator.SetFloat(SpeedId, t < 1f ? 0.7f : 0f);
                }
            }
        }

        private Piece CreatePiece(MatchManager match, int slot, int id)
        {
            var holder = new GameObject($"Piece_{id}").transform;
            holder.SetParent(transform, false);
            var piece = new Piece { PlayerId = id, Root = holder };

            Color color = LobbyScreen.PlayerColors[slot % LobbyScreen.PlayerColors.Length];
            GameObject ring = Primitive(PrimitiveType.Cylinder, holder, "ColorRing", color);
            ring.transform.localPosition = Vector3.up * 0.02f;
            ring.transform.localScale = new Vector3(0.9f, 0.025f, 0.9f);

            CosmeticCatalog catalog = CosmeticService.Catalog;
            if (catalog != null)
            {
                CharacterLoadout loadout = match.TryGetLoadout(id, out CharacterLoadout l)
                    ? l
                    : CharacterLoadout.DefaultForSeat(slot, catalog.ItemsOf(CosmeticSlot.Body).Count);
                GameObject model = CharacterAppearance.Build(catalog, loadout, holder);
                if (model != null)
                {
                    model.transform.localScale = Vector3.one * characterScale;
                    foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
                    {
                        Destroy(c);
                    }

                    Animator a = model.GetComponent<Animator>();
                    if (a == null)
                    {
                        a = model.AddComponent<Animator>();
                    }

                    if (animator != null)
                    {
                        a.runtimeAnimatorController = animator;
                    }

                    a.applyRootMotion = false;
                    piece.Animator = a;
                }
            }

            return piece;
        }

        /// <summary>Aynı karede duran piyonlar üst üste binmesin: koltuğa göre küçük kaydırma.</summary>
        private static Vector3 SlotOffset(int slot)
        {
            const float d = 0.42f;
            switch (slot)
            {
                case 0: return new Vector3(-d, 0f, d);
                case 1: return new Vector3(d, 0f, d);
                case 2: return new Vector3(-d, 0f, -d);
                default: return new Vector3(d, 0f, -d);
            }
        }

        private void UpdateStar(BoardDirector director)
        {
            if (_star == null)
            {
                return;
            }

            int node = director.StarNode;
            bool valid = node >= 0 && node < _map.Count && _map[node].IsStarCandidate;
            _star.gameObject.SetActive(valid);
            if (!valid)
            {
                return;
            }

            if (node != _shownStarNode)
            {
                _shownStarNode = node;
                _starPop = 0f;
            }

            _starPop = Mathf.Min(1f, _starPop + Time.deltaTime * 2f);
            float bob = Mathf.Sin(Time.time * 2.2f) * 0.18f;
            _star.position = _tilePositions[node] + Vector3.up * (2.1f + bob);
            _star.rotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
            float pop = 1.6f * (1f + Mathf.Sin(_starPop * Mathf.PI) * 0.35f) * Mathf.SmoothStep(0f, 1f, _starPop * 3f);
            _star.localScale = Vector3.one * pop;
        }

        private void UpdateArrows(BoardDirector director)
        {
            int count = director.PathOptionCount;
            for (int i = 0; i < _arrows.Length; i++)
            {
                bool show = i < count;
                _arrows[i].SetActive(show);
                if (!show)
                {
                    continue;
                }

                int node = director.PathOption(i);
                if (node < 0 || node >= _map.Count)
                {
                    _arrows[i].SetActive(false);
                    continue;
                }

                bool selected = i == _selectedPath;
                float bob = Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.35f;
                _arrows[i].transform.position = _tilePositions[node] + Vector3.up * (1.2f + bob);
                _arrows[i].transform.rotation = Quaternion.Euler(45f, Time.time * 120f, 45f);
                _arrows[i].transform.localScale = Vector3.one * (selected ? 0.75f : 0.45f);
                _arrows[i].GetComponent<Renderer>().sharedMaterial.SetColor("_BaseColor",
                    selected ? new Color(1f, 0.83f, 0.35f) : new Color(1f, 1f, 1f, 0.8f));
            }

            if (count == 0)
            {
                _selectedPath = 0;
            }
        }

        /// <summary>Yıldız alan piyon kısa bir sevinç dansı yapar.</summary>
        private void UpdateCelebration(BoardDirector director, MatchManager match)
        {
            if (director.EventSerial != _shownEventSerial)
            {
                // Sahne açılınca görülen ilk olay önceki turdan kalmadır: yeniden kutlanmaz, görev de sayılmaz.
                bool stale = _shownEventSerial < 0;
                _shownEventSerial = director.EventSerial;
                if (stale)
                {
                    return;
                }

                if (director.EventKind == BoardEventKind.StarBought && match.Runner != null &&
                    director.EventPlayer == match.Runner.LocalPlayer.PlayerId && !MatchManager.DebugAutoPlayHost)
                {
                    Kaos.Progress.ProfileService.RecordQuest(Kaos.Progress.QuestEvent.StarBought); // B4 görevi
                }
                if (director.EventKind == BoardEventKind.StarBought || director.EventKind == BoardEventKind.LuckyCoins ||
                    director.EventKind == BoardEventKind.LuckySteal)
                {
                    _celebrateSlot = match.SlotOf(director.EventPlayer);
                    _celebrateUntil = Time.time + 2f;
                }

                if (director.EventKind == BoardEventKind.StarBought && _star != null)
                {
                    Kaos.Effects.VfxService.Play(Kaos.Effects.VfxId.Poof, _star.position, new Color(1f, 0.85f, 0.3f));
                }
                else if (director.EventKind == BoardEventKind.ChaosSwap || director.EventKind == BoardEventKind.ChaosStarMoved)
                {
                    int a = match.SlotOf(director.EventPlayer);
                    if (a >= 0 && _pieces[a] != null)
                    {
                        Kaos.Effects.VfxService.Play(Kaos.Effects.VfxId.Poof, _pieces[a].Root.position, new Color(1f, 0.62f, 0.22f));
                    }
                }
            }

            for (int slot = 0; slot < _pieces.Length; slot++)
            {
                Piece piece = _pieces[slot];
                if (piece?.Animator != null)
                {
                    bool cheer = slot == _celebrateSlot && Time.time < _celebrateUntil;
                    piece.Animator.SetInteger(StateId, cheer ? (int)CharacterAnimState.Celebrate : (int)CharacterAnimState.Locomotion);
                }
            }
        }

        private void UpdateCamera(BoardDirector director, MatchManager match)
        {
            if (viewCamera == null)
            {
                return;
            }

            Vector3 focus = _boardCenter;
            Vector3 offset = overviewOffset;
            int slot = director.CurrentPlayer != 0 ? match.SlotOf(director.CurrentPlayer) : -1;
            if (director.Active && slot >= 0 && _pieces[slot] != null)
            {
                focus = _pieces[slot].Root.position;
                offset = followOffset;
                if (director.Phase == BoardPhase.ChoosingPath || director.Phase == BoardPhase.StarOffer)
                {
                    offset *= 1.25f; // Seçenekler görünsün diye biraz uzaklaş.
                }
            }

            float k = 1f - Mathf.Exp(-cameraSmoothing * Time.deltaTime);
            Vector3 desired = focus + offset;
            viewCamera.transform.position = Vector3.Lerp(viewCamera.transform.position, desired, k);
            Quaternion look = Quaternion.LookRotation(focus + Vector3.up * 0.5f - viewCamera.transform.position);
            viewCamera.transform.rotation = Quaternion.Slerp(viewCamera.transform.rotation, look, k * 1.5f);
        }

        // ---------------- Yerel oyuncu tuşları ----------------

        private void ReadLocalInput(MatchManager match, BoardDirector director)
        {
            int current = director.CurrentPlayer;
            if (!director.Active || current == 0 || !TryGetLocalButtons(match, current, out IBoardButtons buttons))
            {
                return;
            }

            switch (director.Phase)
            {
                case BoardPhase.WaitingRoll:
                {
                    int slot = match.SlotOf(current);
                    float hItem = buttons.RawMoveValue.x;
                    if (Mathf.Abs(hItem) > 0.5f && Mathf.Abs(_lastHorizontal) <= 0.5f)
                    {
                        SelectedItemSlot = 1 - SelectedItemSlot;
                    }

                    _lastHorizontal = hItem;
                    if (director.ItemInSlot(slot, SelectedItemSlot) == BoardItem.None)
                    {
                        SelectedItemSlot = 0;
                    }

                    if (buttons.JumpPressedThisFrame)
                    {
                        director.RPC_Roll(current);
                    }
                    else if (buttons.GrabPressedThisFrame && BoardItems.IsUsable(director.ItemInSlot(slot, SelectedItemSlot)))
                    {
                        director.RPC_UseItem(current, SelectedItemSlot);
                    }

                    break;
                }
                case BoardPhase.ShopOffer:
                {
                    int options = BoardItems.ShopStock.Length + 1;
                    float hShop = buttons.RawMoveValue.x;
                    if (Mathf.Abs(hShop) > 0.5f && Mathf.Abs(_lastHorizontal) <= 0.5f)
                    {
                        ShopSelection = (ShopSelection + (hShop > 0f ? 1 : options - 1)) % options;
                        Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.UiMove);
                    }

                    _lastHorizontal = hShop;
                    if (buttons.JumpPressedThisFrame)
                    {
                        BoardItem pick = ShopSelection < BoardItems.ShopStock.Length ? BoardItems.ShopStock[ShopSelection] : BoardItem.None;
                        director.RPC_BuyItem(current, (int)pick);
                    }
                    else if (buttons.GrabPressedThisFrame)
                    {
                        director.RPC_BuyItem(current, (int)BoardItem.None);
                    }

                    break;
                }
                case BoardPhase.ChoosingPath:
                    float h = buttons.RawMoveValue.x;
                    if (Mathf.Abs(h) > 0.5f && Mathf.Abs(_lastHorizontal) <= 0.5f && director.PathOptionCount > 1)
                    {
                        _selectedPath = 1 - _selectedPath;
                        Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.UiMove);
                    }

                    _lastHorizontal = h;
                    if (buttons.JumpPressedThisFrame)
                    {
                        director.RPC_ChoosePath(current, Mathf.Clamp(_selectedPath, 0, director.PathOptionCount - 1));
                    }

                    break;
                case BoardPhase.StarOffer:
                    if (buttons.JumpPressedThisFrame)
                    {
                        director.RPC_AnswerStar(current, true);
                    }
                    else if (buttons.GrabPressedThisFrame)
                    {
                        director.RPC_AnswerStar(current, false);
                    }

                    break;
            }
        }

        /// <summary>Bu oyuncu bu bilgisayarda mı oynuyor; öyleyse tuşları (ana oyuncu: PlayerInputReader, ek yerel oyuncu: kendi cihazı).</summary>
        public static bool TryGetLocalButtons(MatchManager match, int playerId, out IBoardButtons buttons)
        {
            buttons = null;
            if (match == null || match.Runner == null)
            {
                return false;
            }

            if (LocalPlayers.TryGetSource(playerId, out ICharacterInputSource source) && source is IBoardButtons local)
            {
                buttons = local;
                return true;
            }

            if (playerId == match.Runner.LocalPlayer.PlayerId && !MatchManager.DebugAutoPlayHost)
            {
                buttons = FindFirstObjectByType<PlayerInputReader>();
                return buttons != null;
            }

            return false;
        }
    }
}
