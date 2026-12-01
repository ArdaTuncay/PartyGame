using System.Collections.Generic;
using Kaos.Minigames;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Arena korkuluğu ve sınırı (2026-12-02, "fırlatıp hemen elenme" sorununa çözüm). Sahneye konur, çalışınca korkuluğu koddan kurar:
    /// - Düşürme oyunlarında alçak korkuluk: zayıf atışlar çarpıp içeride kalır; yalnızca güçlü (yüksek) atış aşar.
    ///   Tur ilerledikçe parçalar tohumlu karışık sırayla yıkılır (oyun süresi ağdan geldiği için herkeste aynı an).
    /// - Düşmenin amaç olmadığı oyunlarda yüksek duvar, hiç yıkılmaz.
    /// Ayrıca karakterin "kurtarma zıplaması" için arena kenarını bildirir (<see cref="Current"/>).
    /// Çarpışmalar Default katmanında: karakter kapsülleri çarpar.
    /// </summary>
    public sealed class ArenaBarrier : MonoBehaviour
    {
        [SerializeField] private ArenaShape shape = ArenaShape.Circle;

        [Tooltip("Yuvarlakta yarıçap, karede yarı kenar uzunluğu (m): korkuluğun konduğu kenar.")]
        [Min(1f)] [SerializeField] private float size = 12f;

        [Tooltip("Zemin yüzeyinin yüksekliği (dünya Y).")]
        [SerializeField] private float topY = 0f;

        [Tooltip("Korkuluk yüksekliği (m). Alçak ≈ 1,2: zayıf atış çarpar, güçlü atış aşar. Duvar ≈ 3.")]
        [Min(0.3f)] [SerializeField] private float height = 1.2f;

        [Min(0.1f)] [SerializeField] private float thickness = 0.35f;

        [Tooltip("Parça sayısı (yıkılma birimi).")]
        [Range(4, 64)] [SerializeField] private int segments = 28;

        [Tooltip("Yıkılmaya başladığı an (oyun başından sn). Negatif = hiç yıkılmaz (duvar).")]
        [SerializeField] private float breakStart = 20f;

        [Tooltip("Son parçanın yıkıldığı an (sn).")]
        [SerializeField] private float breakEnd = 45f;

        [Tooltip("Görünüm malzemesi (boşsa düz renk).")]
        [SerializeField] private Material material;

        [SerializeField] private Color color = new Color(1f, 0.85f, 0.35f);

        [Tooltip("Kurtarma zıplaması bu arenada kullanılabilir mi?")]
        [SerializeField] private bool allowRecovery = true;

        private readonly List<Transform> _pieces = new List<Transform>();
        private readonly List<Collider> _colliders = new List<Collider>();
        private readonly List<Vector3> _rest = new List<Vector3>();
        private int _seed;

        private static readonly List<ArenaBarrier> Active = new List<ArenaBarrier>();

        /// <summary>
        /// Kurtarma zıplaması için uygun arena: karakterin hemen üstünde zemini olan (birden çok kat varsa en yakını). Yoksa null.
        /// </summary>
        public static ArenaBarrier For(Vector3 position)
        {
            ArenaBarrier best = null;
            float bestGap = float.MaxValue;
            foreach (ArenaBarrier arena in Active)
            {
                float gap = arena.topY - position.y;
                if (arena.allowRecovery && gap > 0f && gap < bestGap)
                {
                    best = arena;
                    bestGap = gap;
                }
            }

            return best;
        }

        public ArenaShape Shape => shape;
        public float Size => size;
        public float TopY => topY;
        public bool AllowRecovery => allowRecovery;
        public Vector2 Center => new Vector2(transform.position.x, transform.position.z);

        private void OnEnable()
        {
            Active.Add(this);
            if (_pieces.Count == 0)
            {
                Build();
            }
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        private void Build()
        {
            _seed = gameObject.scene.name.GetHashCode() ^ segments;
            Material mat = material;
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader != null)
                {
                    mat = new Material(shader) { color = color };
                }
            }

            Material outline = Resources.Load<Material>("KaosOutline");
            for (int i = 0; i < segments; i++)
            {
                (Vector3 position, Quaternion rotation, float length) = Segment(i);
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Barrier_" + i;
                piece.transform.SetParent(transform, false);
                piece.transform.localPosition = position;
                piece.transform.localRotation = rotation;
                piece.transform.localScale = new Vector3(length, height, thickness);
                var renderer = piece.GetComponent<Renderer>();
                if (mat != null)
                {
                    renderer.sharedMaterials = outline != null ? new[] { mat, outline } : new[] { mat };
                }

                _pieces.Add(piece.transform);
                _colliders.Add(piece.GetComponent<Collider>());
                _rest.Add(position);
            }
        }

        /// <summary>Parçanın yerel konumu, dönüşü ve uzunluğu.</summary>
        private (Vector3, Quaternion, float) Segment(int i)
        {
            float y = topY - transform.position.y + height * 0.5f;
            if (shape == ArenaShape.Circle)
            {
                float step = 360f / segments;
                float angle = (i + 0.5f) * step * Mathf.Deg2Rad;
                float r = size + thickness * 0.5f;
                var position = new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
                float length = 2f * Mathf.PI * r / segments + 0.05f;
                return (position, Quaternion.LookRotation(new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)), Vector3.up) * Quaternion.Euler(0f, 90f, 0f), length);
            }

            // Kare: dört kenara eşit dağıtılır.
            int perSide = Mathf.Max(1, segments / 4);
            int side = Mathf.Min(3, i / perSide);
            int k = i - side * perSide;
            float half = size + thickness * 0.5f;
            float len = 2f * half / perSide;
            float along = -half + len * (k + 0.5f);
            Vector3 p;
            Quaternion rot;
            switch (side)
            {
                case 0: p = new Vector3(along, y, half); rot = Quaternion.identity; break;
                case 1: p = new Vector3(half, y, -along); rot = Quaternion.Euler(0f, 90f, 0f); break;
                case 2: p = new Vector3(-along, y, -half); rot = Quaternion.identity; break;
                default: p = new Vector3(-half, y, along); rot = Quaternion.Euler(0f, 90f, 0f); break;
            }

            return (p, rot, len + thickness);
        }

        private void Update()
        {
            if (breakStart < 0f || _pieces.Count == 0)
            {
                return;
            }

            MinigameBase minigame = MatchManager.ActiveMinigame;
            MatchManager match = MatchManager.Instance;
            float elapsed = minigame != null && match != null && match.State == Kaos.Match.MatchState.Playing ? minigame.PlayElapsed : 0f;
            for (int i = 0; i < _pieces.Count; i++)
            {
                float since = elapsed - ArenaRules.BreakTime(i, _pieces.Count, breakStart, breakEnd, _seed);
                bool broken = since >= 0f;
                if (_colliders[i].enabled == broken)
                {
                    _colliders[i].enabled = !broken;
                    if (broken)
                    {
                        Kaos.Effects.VfxService.Play(Kaos.Effects.VfxId.Crumble, _pieces[i].position);
                    }
                }

                // Yıkılan parça aşağı düşüp kaybolur; yeni turda (süre sıfırlanınca) yerine döner.
                _pieces[i].localPosition = broken ? _rest[i] + Vector3.down * (9f * since * since) : _rest[i];
                _pieces[i].gameObject.SetActive(!broken || since < 1.5f);
            }
        }
    }
}
