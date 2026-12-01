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
