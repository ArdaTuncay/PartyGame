using Kaos.Core;
using UnityEngine;

namespace Kaos.Minigames.ItisRingi
{
    /// <summary>
    /// İtiş Ringi platformu (yer tutucu görünüm): ayarlardaki yarıçaplarla halkaları ve ortadaki daireyi kurar,
    /// Apply(geçen süre) ile her halkayı yerinde tutar, titretir ya da düşürür. Düşen halkanın çarpışması hemen kapanır
    /// (F05 sık hatalar: üstündeki oyuncu havada kalmasın). Titreme süreden hesaplanır (rastgele değil), böylece ağda
    /// herkes aynı titremeyi görür. Ağda süre tick'ten gelir; mini oyun sınıfı her karede Apply çağırır.
    /// </summary>
    public sealed class RingPlatform : MonoBehaviour
    {
        [SerializeField] private ItisRingiSettings settings;
        [SerializeField] private Material ringMaterial;
        [SerializeField] private Material centerMaterial;

        [Header("Görünüm (yer tutucu)")]
        [Min(0.05f)] [SerializeField] private float thickness = 0.6f;
        [Range(16, 128)] [SerializeField] private int segments = 64;
        [Tooltip("Titreyen halkanın sallanma genliği (m).")]
        [Min(0f)] [SerializeField] private float shakeAmplitude = 0.08f;
        [Tooltip("Düşen halkanın düşüş ivmesi (m/sn²).")]
        [Min(0f)] [SerializeField] private float fallAcceleration = 18f;
        [Tooltip("Düşen halka bu kadar sonra gizlenir (sn).")]
        [Min(0f)] [SerializeField] private float hideAfterSeconds = 3f;

        private RingShrinkSchedule _schedule;
        private Transform[] _rings;
        private MeshCollider[] _colliders;
        private MeshCollider _center;

        public RingShrinkSchedule Schedule => _schedule;

        /// <summary>Halkanın çarpışması açık mı (üstünde durulabilir mi)? Testler ve botlar için.</summary>
        public bool IsSolid(int ring) => _colliders[ring].enabled;

        public Transform Ring(int ring) => _rings[ring];

        private void Awake()
        {
            if (settings == null)
            {
                Debug.LogError("RingPlatform: ayar dosyası bağlanmamış.", this);
                enabled = false;
                return;
            }

            Build();
            Apply(0f);
        }

        /// <summary>Halkaları ve ortadaki daireyi (yeniden) kurar.</summary>
        public void Build()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            _schedule = new RingShrinkSchedule(settings);
            _rings = new Transform[_schedule.RingCount];
            _colliders = new MeshCollider[_schedule.RingCount];
            for (int i = 0; i < _schedule.RingCount; i++)
            {
                Mesh mesh = RingMeshBuilder.Build(_schedule.InnerRadius(i), _schedule.OuterRadius(i), thickness, segments);
                _colliders[i] = CreatePiece("Ring" + i, mesh, ringMaterial);
                _rings[i] = _colliders[i].transform;
            }

            _center = CreatePiece("CenterDisc", RingMeshBuilder.Build(0f, settings.MinRadius, thickness, segments), centerMaterial);
        }

        /// <summary>Ortadaki dairenin çarpışması açık mı?</summary>
        public bool IsCenterSolid => _center.enabled;

        /// <summary>
        /// Platformu oyunun başından geçen süreye göre ayarlar. <paramref name="centerFallTime"/>: ani ölümde ortadaki dairenin
        /// düştüğü an (ItisRingiRules.CenterFallTime); verilmezse daire hiç düşmez.
        /// </summary>
        public void Apply(float elapsed, float centerFallTime = float.PositiveInfinity)
        {
            ApplyCenter(elapsed, centerFallTime);
            int warning = _schedule.WarningRing(elapsed);
            for (int i = 0; i < _rings.Length; i++)
            {
                Transform ring = _rings[i];
                if (_schedule.IsFallen(i, elapsed))
                {
                    float sinceFall = elapsed - _schedule.FallTime(i);
                    _colliders[i].enabled = false;
                    ring.localPosition = new Vector3(0f, -0.5f * fallAcceleration * sinceFall * sinceFall, 0f);
                    ring.gameObject.SetActive(sinceFall < hideAfterSeconds);
                    continue;
                }

                ring.gameObject.SetActive(true);
                _colliders[i].enabled = true;
                ring.localPosition = i == warning ? Shake(elapsed) : Vector3.zero;
            }
        }

        private void ApplyCenter(float elapsed, float fallTime)
        {
            Transform center = _center.transform;
            if (elapsed >= fallTime)
            {
                float sinceFall = elapsed - fallTime;
                _center.enabled = false;
                center.localPosition = new Vector3(0f, -0.5f * fallAcceleration * sinceFall * sinceFall, 0f);
                center.gameObject.SetActive(sinceFall < hideAfterSeconds);
                return;
            }

            center.gameObject.SetActive(true);
            _center.enabled = true;
            bool trembling = elapsed >= fallTime - settings.WarningSeconds;
            center.localPosition = trembling ? Shake(elapsed) : Vector3.zero;
        }

        private Vector3 Shake(float elapsed)
        {
            // Süreye bağlı titreme: aynı an → aynı konum (ağda herkes aynı görür).
            float x = Mathf.Sin(elapsed * 61f) * shakeAmplitude;
            float z = Mathf.Cos(elapsed * 47f) * shakeAmplitude;
            return new Vector3(x, 0f, z);
        }

        private MeshCollider CreatePiece(string pieceName, Mesh mesh, Material material)
        {
            var piece = new GameObject(pieceName);
            piece.transform.SetParent(transform, false);
            int groundLayer = LayerMask.NameToLayer(GameLayers.Ground);
            if (groundLayer >= 0)
            {
                piece.layer = groundLayer;
            }

            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = piece.AddComponent<MeshRenderer>();
            if (material != null)
            {
                meshRenderer.sharedMaterial = material;
            }

            var meshCollider = piece.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = mesh;
            return meshCollider;
        }
    }
}
