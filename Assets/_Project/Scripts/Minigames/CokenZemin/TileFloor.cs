using Kaos.Core;
using UnityEngine;

namespace Kaos.Minigames.CokenZemin
{
    /// <summary>
    /// Çöken Zemin karolarının sahnedeki görünümü (yer tutucu küpler): ayarlara göre katları ve karoları kurar,
    /// Apply(ızgara, tick) ile her karoyu durumuna göre yerinde tutar, titretir ya da düşürür. Çöken karonun çarpışması
    /// hemen kapanır (F06 sık hatalar: düşen karo oyuncuyu itmesin). Titreme tick'ten hesaplanır: ağda herkes aynı görür.
    /// Durum TileGrid'de (ağda NetworkArray) durur; bu bileşen yalnızca gösterir.
    /// </summary>
    public sealed class TileFloor : MonoBehaviour
    {
        [SerializeField] private CokenZeminSettings settings;
        [Tooltip("Kat başına malzeme (0 = en alt). Eksikse sonuncusu kullanılır.")]
        [SerializeField] private Material[] floorMaterials;

        [Header("Görünüm (yer tutucu)")]
        [Min(0.05f)] [SerializeField] private float thickness = 0.5f;
        [Tooltip("Karolar arası boşluk (m); karoları ayırt etmek için.")]
        [Min(0f)] [SerializeField] private float gap = 0.06f;
        [Min(0f)] [SerializeField] private float shakeAmplitude = 0.06f;
        [Min(0f)] [SerializeField] private float fallAcceleration = 18f;
        [Min(0f)] [SerializeField] private float hideAfterSeconds = 2f;

        private Transform[] _tiles;
        private BoxCollider[] _colliders;
        private Vector3[] _restPositions;

        public CokenZeminSettings Settings => settings;

        public bool IsSolid(int tile) => _colliders[tile].enabled;

        public Transform Tile(int tile) => _tiles[tile];

        private void Awake()
        {
            if (settings == null)
            {
                Debug.LogError("TileFloor: ayar dosyası bağlanmamış.", this);
                enabled = false;
                return;
            }

            Build();
        }

        /// <summary>Tüm katları ve karoları (yeniden) kurar. Karo numaraları TileGrid ile aynıdır.</summary>
        public void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            _floorAlpha = null; // Saydamlık bilgisi yeni karolar için yeniden kurulur.
            var layout = new TileGrid(settings, 1f); // Yalnızca karo merkezlerini hesaplamak için.
            _tiles = new Transform[layout.TileCount];
            _colliders = new BoxCollider[layout.TileCount];
            _restPositions = new Vector3[layout.TileCount];
            int groundLayer = LayerMask.NameToLayer(GameLayers.Ground);
            float size = settings.TileSize - gap;

            for (int tile = 0; tile < layout.TileCount; tile++)
            {
                Vector2 center = layout.TileCenter(tile, out int floor);
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"Tile_{floor}_{tile % layout.TilesPerFloor}";
                cube.transform.SetParent(transform, false);
                cube.transform.localScale = new Vector3(size, thickness, size);
                _restPositions[tile] = new Vector3(center.x, settings.FloorHeight(floor) - thickness * 0.5f, center.y);
                cube.transform.localPosition = _restPositions[tile];
                if (groundLayer >= 0)
                {
                    cube.layer = groundLayer;
                }

                if (floorMaterials != null && floorMaterials.Length > 0)
                {
                    cube.GetComponent<Renderer>().sharedMaterial = floorMaterials[Mathf.Min(floor, floorMaterials.Length - 1)];
                }

                _tiles[tile] = cube.transform;
                _colliders[tile] = cube.GetComponent<BoxCollider>();
            }
        }

        // ---------------- Üst katların saydamlaşması (görüş) ----------------

        private const float FadedAlpha = 0.18f;
        private const float FadeSpeed = 4f;

        private int[] _tileFloors;
        private Material[] _fadedMaterials;
        private float[] _floorAlpha;
        private bool[] _floorFaded;

        /// <summary>
        /// Bu kat, bakan oyuncunun üstünde mi kalıyor (görüşü kapatır)? Karakter katın yüzeyinin biraz altına indiyse evet (testli).
        /// </summary>
        public static bool IsAboveViewer(float floorHeight, float viewerY) => viewerY < floorHeight - 0.6f;

        /// <summary>
        /// Bakan oyuncunun yüksekliğine göre üstte kalan katları yarı saydam yapar (yalnızca bu bilgisayarın görüntüsü;
        /// çarpışma değişmez). <paramref name="viewerY"/> yoksa (izleyici, karakter yok) hepsi tam görünür.
        /// </summary>
        public void SetViewer(float? viewerY)
        {
            if (_tiles == null || settings == null)
            {
                return;
            }

            EnsureFadeData();
            for (int f = 0; f < _floorAlpha.Length; f++)
            {
                bool fade = viewerY.HasValue && IsAboveViewer(settings.FloorHeight(f), viewerY.Value);
                float target = fade ? FadedAlpha : 1f;
                _floorAlpha[f] = Mathf.MoveTowards(_floorAlpha[f], target, Time.deltaTime * FadeSpeed);
                bool useFaded = _floorAlpha[f] < 0.999f;
                if (_fadedMaterials[f] != null)
                {
                    Color c = _fadedMaterials[f].GetColor(BaseColorId);
                    c.a = _floorAlpha[f];
                    _fadedMaterials[f].SetColor(BaseColorId, c);
                }

                if (useFaded == _floorFaded[f])
                {
                    continue;
                }

                _floorFaded[f] = useFaded;
                for (int tile = 0; tile < _tiles.Length; tile++)
                {
                    if (_tileFloors[tile] != f)
                    {
                        continue;
                    }

                    var renderer = _tiles[tile].GetComponent<Renderer>();
                    renderer.sharedMaterial = useFaded && _fadedMaterials[f] != null ? _fadedMaterials[f] : OpaqueMaterial(f);
                    renderer.shadowCastingMode = useFaded
                        ? UnityEngine.Rendering.ShadowCastingMode.Off
                        : UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Material OpaqueMaterial(int floor) =>
            floorMaterials != null && floorMaterials.Length > 0 ? floorMaterials[Mathf.Min(floor, floorMaterials.Length - 1)] : null;

        private void EnsureFadeData()
        {
            if (_floorAlpha != null && _floorAlpha.Length == settings.FloorCount)
            {
                return;
            }

            int floors = settings.FloorCount;
            _floorAlpha = new float[floors];
            _floorFaded = new bool[floors];
            _fadedMaterials = new Material[floors];
            for (int f = 0; f < floors; f++)
            {
                _floorAlpha[f] = 1f;
                Material source = OpaqueMaterial(f);
                if (source == null)
                {
                    continue;
                }

                // Saydam kopya (URP Lit): yüzey türü saydam, karışım alfa, derinlik yazmaz.
                var m = new Material(source) { name = source.name + " (Saydam)" };
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                _fadedMaterials[f] = m;
            }

            _tileFloors = new int[_tiles.Length];
            var layout = new TileGrid(settings, 1f);
            for (int tile = 0; tile < _tiles.Length; tile++)
            {
                layout.TileCenter(tile, out int floor);
                _tileFloors[tile] = floor;
            }
        }

        private void OnDestroy()
        {
            if (_fadedMaterials == null)
            {
                return;
            }

            foreach (Material m in _fadedMaterials)
            {
                if (m != null)
                {
                    Destroy(m);
                }
            }
        }

        private TileState[] _lastStates;

        /// <summary>Karoları ızgaranın bu tick'teki durumuna göre gösterir.</summary>
        public void Apply(TileGrid grid, int tick)
        {
            if (_lastStates == null || _lastStates.Length != _tiles.Length)
            {
                _lastStates = new TileState[_tiles.Length];
            }

            for (int tile = 0; tile < _tiles.Length; tile++)
            {
                Transform t = _tiles[tile];
                TileState state = grid.GetState(tile);
                if (state != _lastStates[tile] && _lastStates[tile] == TileState.Trembling && state != TileState.Solid)
                {
                    // Karo çöktü: taş tozu ve çatırtı (F11.4 / F11.6; yalnızca görüntü/ses).
                    Vector3 at = t.parent != null ? t.parent.TransformPoint(_restPositions[tile]) : _restPositions[tile];
                    Kaos.Effects.VfxService.Play(Kaos.Effects.VfxId.Crumble, at);
                    Kaos.Audio.AudioService.PlayAt(Kaos.Audio.SoundId.TileCrack, at);
                }

                _lastStates[tile] = state;
                switch (state)
                {
                    case TileState.Solid:
                        _colliders[tile].enabled = true;
                        t.gameObject.SetActive(true);
                        t.localPosition = _restPositions[tile];
                        break;
                    case TileState.Trembling:
                        _colliders[tile].enabled = true;
                        t.gameObject.SetActive(true);
                        float phase = (tick + tile * 13) * grid.TickSeconds;
                        t.localPosition = _restPositions[tile] + new Vector3(Mathf.Sin(phase * 61f), 0f, Mathf.Cos(phase * 47f)) * shakeAmplitude;
                        break;
                    default:
                        float sinceCollapse = (tick - grid.CollapseTick(tile)) * grid.TickSeconds;
                        _colliders[tile].enabled = false;
                        t.localPosition = _restPositions[tile] + Vector3.down * (0.5f * fallAcceleration * sinceCollapse * sinceCollapse);
                        t.gameObject.SetActive(sinceCollapse < hideAfterSeconds);
                        break;
                }
            }
        }
    }
}
