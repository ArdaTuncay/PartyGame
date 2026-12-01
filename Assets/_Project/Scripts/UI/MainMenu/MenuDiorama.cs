using System.Collections.Generic;
using Kaos.Cosmetics;
using UnityEngine;

namespace Kaos.UI
{
    /// <summary>
    /// Ana menünün sağındaki 3B sahne (F11.7): bir platformun üstünde ortada oyuncunun kendi kostümüyle karakteri, yanlarında
    /// rastgele kostümlü üç karakter. Kostüm dolabında değişiklik yapılınca ortadaki karakter hemen yenilenir. Yalnızca süstür;
    /// ağ ve oynanışla ilgisi yoktur. Kamera menüde sabittir; sahne kameranın önüne kurulur.
    /// </summary>
    public sealed class MenuDiorama : MonoBehaviour
    {
        [Tooltip("Karakterlerin animasyonu (durma ve kutlama).")]
        [SerializeField] private RuntimeAnimatorController animator;

        [Tooltip("Karakterlerin durduğu platform modeli (isteğe bağlı).")]
        [SerializeField] private GameObject platform;

        [Tooltip("Platformun ölçeği.")]
        [SerializeField] private Vector3 platformScale = new Vector3(1.2f, 0.6f, 0.9f);

        [Tooltip("Sahnenin kameraya göre yeri: sağa, aşağı, ileri (metre).")]
        [SerializeField] private Vector3 offset = new Vector3(3.4f, -1.9f, 8.5f);

        [Min(0.1f)] [SerializeField] private float characterScale = 0.8f;

        [Tooltip("Menüdeki oyun adı yazısı: büyük, konturlu logo olarak gösterilir.")]
        [SerializeField] private TMPro.TMP_Text logo;

        [SerializeField] private float logoSize = 120f;

        private static readonly int StateId = Animator.StringToHash("State");

        private readonly List<Animator> _animators = new List<Animator>();
        private Transform _root;
        private GameObject _hero;
        private float _nextCheer;
        private int _cheering = -1;

        private void StyleLogo()
        {
            if (logo == null)
            {
                return;
            }

            logo.fontSize = logoSize;
            logo.enableAutoSizing = false;
            logo.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            logo.color = new Color(1f, 0.85f, 0.3f);
            logo.outlineWidth = 0.28f;
            logo.outlineColor = TextStyle.OutlineColor;
            TextStyle.AddShadow(logo.fontMaterial, 1f);
            var rect = (RectTransform)logo.transform;
            rect.sizeDelta = new Vector2(Mathf.Max(rect.sizeDelta.x, 620f), Mathf.Max(rect.sizeDelta.y, 160f));
        }

        private void Start()
        {
            StyleLogo();
            CosmeticCatalog catalog = CosmeticService.Catalog;
            Camera cam = Camera.main;
            if (catalog == null || cam == null)
            {
                return;
            }

            _root = new GameObject("MenuDioramaRoot").transform;
            _root.SetParent(transform, false);
            _root.position = cam.transform.TransformPoint(offset);
            _root.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y + 180f, 0f); // Karakterler kameraya baksın.

            if (platform != null)
            {
                GameObject p = Instantiate(platform, _root, false);
                p.transform.localPosition = new Vector3(0f, -0.02f, 0f);
                p.transform.localScale = platformScale;
                p.transform.localPosition -= Vector3.up * BoundsHeight(p);
                foreach (Collider c in p.GetComponentsInChildren<Collider>(true))
                {
                    Destroy(c);
                }
            }

            var random = new System.Random(System.Guid.NewGuid().GetHashCode());

            // Yandakiler birbirinden farklı karakterler olsun: karakter sıraları karıştırılıp sırayla dağıtılır.
            int bodyCount = catalog.ItemsOf(CosmeticSlot.Body).Count;
            var bodies = new List<int>();
            for (int b = 0; b < bodyCount; b++)
            {
                bodies.Insert(random.Next(bodies.Count + 1), b);
            }

            float[] xs = { -2.1f, -0.7f, 0.7f, 2.1f };
            for (int i = 0; i < xs.Length; i++)
            {
                bool hero = i == 1;
                CharacterLoadout loadout = hero && CosmeticService.TryGetCurrent(out CharacterLoadout mine)
                    ? mine
                    : CosmeticService.RandomFor(catalog, random).With(CosmeticSlot.Body, bodyCount > 0 ? bodies[i % bodyCount] : 0);
                GameObject model = Spawn(catalog, loadout, new Vector3(xs[i], 0f, hero ? -0.4f : 0f), (i - 1.5f) * -8f);
                if (hero)
                {
                    _hero = model;
                }
            }

            CosmeticService.LoadoutChanged += OnLoadoutChanged;
            _nextCheer = Time.unscaledTime + 2f;
        }

        private void OnDestroy()
        {
            CosmeticService.LoadoutChanged -= OnLoadoutChanged;
        }

        private GameObject Spawn(CosmeticCatalog catalog, CharacterLoadout loadout, Vector3 localPosition, float yaw)
        {
            var holder = new GameObject("Character");
            holder.transform.SetParent(_root, false);
            holder.transform.localPosition = localPosition;
            holder.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            GameObject model = CharacterAppearance.Build(catalog, loadout, holder.transform);
            if (model == null)
            {
                return null;
            }

            model.transform.localScale = Vector3.one * characterScale;
            Animator a = model.GetComponent<Animator>();
            if (a == null)
            {
                a = model.AddComponent<Animator>();
            }

            a.runtimeAnimatorController = animator;
            a.applyRootMotion = false;
            _animators.Add(a);
            return model;
        }

        private void OnLoadoutChanged(CharacterLoadout loadout)
        {
            if (_hero == null)
            {
                return;
            }

            Transform holder = _hero.transform.parent;
            _animators.Remove(_hero.GetComponent<Animator>());
            Destroy(_hero);
            _hero = null;
            GameObject model = CharacterAppearance.Build(CosmeticService.Catalog, loadout, holder);
            if (model == null)
            {
                return;
            }

            model.transform.localScale = Vector3.one * characterScale;
            Animator a = model.GetComponent<Animator>();
            if (a == null)
            {
                a = model.AddComponent<Animator>();
            }

            a.runtimeAnimatorController = animator;
            _animators.Add(a);
            _hero = model;
        }

        private void Update()
        {
            if (logo != null && !Kaos.Settings.GameSettings.Current.reduceMotion)
            {
                float s = 1f + 0.025f * Mathf.Sin(Time.unscaledTime * 2.2f); // Logo hafifçe "nefes alır".
                logo.transform.localScale = new Vector3(s, s, 1f);
            }

            // Ara sıra karakterlerden biri sevinç dansı yapar (sahne canlı görünsün).
            if (_animators.Count == 0 || Time.unscaledTime < _nextCheer)
            {
                return;
            }

            if (_cheering >= 0 && _cheering < _animators.Count && _animators[_cheering] != null)
            {
                _animators[_cheering].SetInteger(StateId, 0);
                _cheering = -1;
                _nextCheer = Time.unscaledTime + Random.Range(2f, 4f);
                return;
            }

            _cheering = Random.Range(0, _animators.Count);
            if (_animators[_cheering] != null)
            {
                _animators[_cheering].SetInteger(StateId, 5);
            }

            _nextCheer = Time.unscaledTime + 2.2f;
        }

        private static float BoundsHeight(GameObject go)
        {
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            bool any = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (!any)
                {
                    bounds = r.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }

            return any ? bounds.max.y - go.transform.position.y : 0f;
        }
    }
}
