using UnityEngine;

namespace Kaos.Effects
{
    /// <summary>Göz ifadesi (karakterin durumuna göre).</summary>
    public enum EyeMood
    {
        Normal,
        Wide,     // Fırlatılınca / tutulunca: fal taşı gibi.
        Dizzy,    // Sersemleyince: gözbebekleri fırıl fırıl döner.
        Happy,    // Sevinç / kutlama: kısık "^^".
    }

    /// <summary>
    /// Oynak gözler (Aşama A2, KAOS'un görsel imzası): kafa kemiğine iki beyaz göz ve siyah gözbebeği takılır. Gözbebekleri kafanın
    /// hareketine göre yaylanır (geriden gelir, sallanır, yer çekimiyle aşağı düşer); ifade duruma göre değişir. Yalnızca görüntüdür.
    /// Malzemeler ve kafa kemiği bulunamazsa hiçbir şey yapmaz.
    /// </summary>
    public sealed class GooglyEyes : MonoBehaviour
    {
        // Kafa kemiğine göre yerleşim (model ölçeği 1; KayKit Rig_Medium kafası). 2026-12-03: altı KayKit modelinin kendi (dokudaki)
        // gözleri ölçüldü (merkez ±0.185, kafadan 0.355 yukarıda, ~0.085 × 0.12 dikey oval). Oynak göz tam onların üstüne oturur ve
        // onları örter; gözbebeği modelin kendi gözü gibi siyah dikey ovaldir. Böylece göz "yapıştırılmış" değil, karakterin kendi gözü gibi durur.
        private const float EyeHeight = 0.378f;
        private const float EyeForward = 0.6f;
        private const float EyeSpacing = 0.185f;
        private const float EyeSize = 0.215f;        // Göz akının yüksekliği.
        private const float EyeWidthRatio = 0.84f;   // Göz akı dikey oval (genişlik / yükseklik).
        private const float PupilSize = 0.6f;        // Gözbebeği yüksekliği (göz akına göre).
        private const float PupilWidthRatio = 0.75f; // Gözbebeği de dikey oval (modelin gözü gibi).
        private const float PupilTravel = 0.18f;     // Gözbebeğinin göz içinde gidebileceği en uzak mesafe (göz akına göre).

        // Yüz maskesi (ör. Kukuletalı Haydut maskesi, kostümle başka karakterlere de takılır) gözün altını örter: maskenin üst
        // kenarı kafadan 0.324 yukarıda (ölçüldü). Maske takılıyken göz yukarı alınır ve küçülür; alt kenarı maskenin hemen üstünde kalır.
        private const float MaskedEyeHeight = 0.41f;
        private const float MaskedEyeSize = 0.165f;

        private static Material _white;
        private static Material _black;
        private static Mesh _disc;

        private Transform[] _eyes;
        private Transform[] _pupils;
        private Vector3[] _localNormal;   // Gözlerin kafaya göre yeri: maskesiz / maskeli.
        private Vector3[] _localMasked;
        private float _sizeNormal;
        private float _sizeMasked;
        private Renderer[] _masks = new Renderer[0];
        private bool _masked;
        private Vector2 _offset;      // Gözbebeğinin göz içindeki konumu (-1..1).
        private Vector2 _offsetVelocity;
        private Vector3 _lastPosition;
        private Vector3 _lastVelocity;
        private EyeMood _mood;
        private float _blinkAt;
        private float _blinkUntil;
        private float _baseSize = 1f;
        private float _width = 1f;
        private float _open = 1f;

        public EyeMood Mood => _mood;

        /// <summary>Modelin kafasına gözleri takar (kafa kemiği yoksa null).</summary>
        public static GooglyEyes Attach(GameObject model)
        {
            Transform head = null;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "head")
                {
                    head = t;
                    break;
                }
            }

            if (head == null || !EnsureAssets())
            {
                return null;
            }

            var root = new GameObject("GooglyEyes");
            root.transform.SetParent(head, false);
            var eyes = root.AddComponent<GooglyEyes>();
            eyes.Build(model.transform, head);
            return eyes;
        }

        public void SetMood(EyeMood mood) => _mood = mood;

        /// <summary>Gözbebeği yayı (testli): hedefe doğru yay-sönüm adımı, göz dışına taşmaz.</summary>
        public static Vector2 Spring(Vector2 offset, ref Vector2 velocity, Vector2 target, float dt)
        {
            Vector2 force = (target - offset) * 90f - velocity * 7f;
            velocity += force * dt;
            offset += velocity * dt;
            if (offset.sqrMagnitude > 1f)
            {
                offset = offset.normalized;
                velocity *= -0.4f; // Göz kenarından seker.
            }

            return offset;
        }

        private static bool EnsureAssets()
        {
            if (_disc != null && _white != null)
            {
                return true;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                return false;
            }

            _white = new Material(shader) { name = "GooglyWhite", color = new Color(1f, 1f, 0.97f) };
            _black = new Material(shader) { name = "GooglyBlack", color = new Color(0.06f, 0.05f, 0.08f) };
            foreach (Material m in new[] { _white, _black })
            {
                m.SetFloat("_Cull", 0f); // İki yüz de görünür.
                m.renderQueue = 2010;
            }
            _disc = BuildDisc(24);
            return true;
        }

        private static Mesh BuildDisc(int segments)
        {
            var vertices = new Vector3[segments + 1];
            var triangles = new int[segments * 3];
            vertices[0] = Vector3.zero;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                vertices[i + 1] = new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, 0f);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = 1 + (i + 1) % segments;
                triangles[i * 3 + 2] = 1 + i;
            }

            var mesh = new Mesh { name = "GooglyDisc", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void Build(Transform model, Transform head)
        {
            // Yerleşim modelin kendi eksenlerinde hesaplanır (kafa kemiğinin ekseni farklı olabilir), sonra kafaya bağlanır.
            Vector3 up = model.up;
            Vector3 forward = model.forward;
            Vector3 right = model.right;
            float scale = model.lossyScale.y;
            Vector3 center = head.position + (up * EyeHeight + forward * EyeForward) * scale;
            Vector3 maskedCenter = head.position + (up * MaskedEyeHeight + forward * EyeForward) * scale;

            var masks = new System.Collections.Generic.List<Renderer>();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.EndsWith("_Mask", System.StringComparison.Ordinal))
                {
                    masks.Add(r);
                }
            }

            _masks = masks.ToArray();
            _eyes = new Transform[2];
            _pupils = new Transform[2];
            _localNormal = new Vector3[2];
            _localMasked = new Vector3[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var eye = new GameObject(i == 0 ? "EyeL" : "EyeR");
                eye.transform.SetParent(transform, false);
                eye.transform.position = maskedCenter + right * side * EyeSpacing * scale;
                _localMasked[i] = eye.transform.localPosition;
                eye.transform.position = center + right * side * EyeSpacing * scale;
                _localNormal[i] = eye.transform.localPosition;
                eye.transform.rotation = Quaternion.LookRotation(-forward, up); // Disk yüzü öne baksın.
                _sizeNormal = EyeSize * scale / Mathf.Max(0.0001f, transform.lossyScale.x);
                _sizeMasked = MaskedEyeSize * scale / Mathf.Max(0.0001f, transform.lossyScale.x);
                _baseSize = _sizeNormal;
                eye.transform.localScale = Vector3.one * _baseSize;
                eye.AddComponent<MeshFilter>().sharedMesh = _disc;
                eye.AddComponent<MeshRenderer>().sharedMaterial = _white;

                var pupil = new GameObject("Pupil");
                pupil.transform.SetParent(eye.transform, false);
                pupil.transform.localPosition = new Vector3(0f, 0f, -0.02f);
                pupil.transform.localScale = new Vector3(PupilSize * PupilWidthRatio, PupilSize, 1f);
                pupil.AddComponent<MeshFilter>().sharedMesh = _disc;
                pupil.AddComponent<MeshRenderer>().sharedMaterial = _black;

                _eyes[i] = eye.transform;
                _pupils[i] = pupil.transform;
            }

            _lastPosition = head.position;
            _blinkAt = Time.time + Random.Range(2f, 5f);
            ApplyMaskLayout(HasMask(), true);
        }

        private bool HasMask()
        {
            foreach (Renderer r in _masks)
            {
                if (r != null && r.enabled && r.gameObject.activeInHierarchy)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Maske takılıysa gözler yukarı ve küçük, değilse modelin kendi gözlerinin üstünde.</summary>
        private void ApplyMaskLayout(bool masked, bool force)
        {
            if (!force && masked == _masked)
            {
                return;
            }

            _masked = masked;
            _baseSize = masked ? _sizeMasked : _sizeNormal;
            for (int i = 0; i < 2; i++)
            {
                _eyes[i].localPosition = masked ? _localMasked[i] : _localNormal[i];
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _eyes == null)
            {
                return;
            }

            ApplyMaskLayout(HasMask(), false); // Kostüm sonradan değişebilir (dolapta maske takılıp çıkarılır).

            // Kafanın hızlanmasının tersine, bir de yer çekimine doğru: gözbebeği geriden gelir ve aşağı sarkar.
            Vector3 velocity = (transform.position - _lastPosition) / dt;
            Vector3 acceleration = Vector3.ClampMagnitude((velocity - _lastVelocity) / dt, 60f);
            _lastPosition = transform.position;
            _lastVelocity = velocity;
            Transform eye = _eyes[0];
            Vector3 pull = (-acceleration + Physics.gravity * 0.6f) * 0.03f;
            var target = new Vector2(Vector3.Dot(pull, -eye.right), Vector3.Dot(pull, eye.up));
            if (_mood == EyeMood.Dizzy)
            {
                float a = Time.time * 14f;
                target = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.9f;
            }

            _offset = Spring(_offset, ref _offsetVelocity, Vector2.ClampMagnitude(target, 1f), dt);

            // Göz kırpma (ara sıra) ve ifade: göz akının dikey ölçeği ve gözbebeği boyu.
            if (Time.time >= _blinkAt)
            {
                _blinkUntil = Time.time + 0.12f;
                _blinkAt = Time.time + Random.Range(2.5f, 6f);
            }

            float open = _mood == EyeMood.Happy ? 0.3f : (Time.time < _blinkUntil && _mood == EyeMood.Normal ? 0.15f : 1f);
            float eyeScale = _mood == EyeMood.Wide ? 1.3f : 1f;
            float pupilScale = _mood == EyeMood.Wide ? 0.45f : PupilSize;
            _width = Mathf.MoveTowards(_width, eyeScale, dt * 6f);
            _open = Mathf.MoveTowards(_open, open, dt * 12f);
            for (int i = 0; i < 2; i++)
            {
                float w = _baseSize * _width;
                _eyes[i].localScale = new Vector3(w * EyeWidthRatio, w * _open, w);
                _pupils[i].localPosition = new Vector3(-_offset.x * PupilTravel, _offset.y * PupilTravel, -0.02f);
                float ph = Mathf.MoveTowards(_pupils[i].localScale.y, pupilScale, dt * 3f);
                _pupils[i].localScale = new Vector3(ph * PupilWidthRatio, ph, 1f);
            }
        }
    }
}
