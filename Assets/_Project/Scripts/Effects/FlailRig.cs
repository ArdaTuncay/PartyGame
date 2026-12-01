using UnityEngine;

namespace Kaos.Effects
{
    /// <summary>
    /// "Yaylı ragdoll" (Aşama A1): animasyonun üstüne kol, bacak, kafa ve gövdeye yay-sönüm hareketi ekler. Karakter hızlanınca,
    /// savrulunca ya da tutulunca uzuvlar geriden gelir, sallanır, çırpınır. Gerçek fizik nesnesi kullanmaz: yalnızca görüntüdür,
    /// her bilgisayarda kendi karesinde hesaplanır, ağ ve oynanış etkilenmez. Animator pozu yazdıktan sonra (LateUpdate) çalışır.
    /// Ağırlık 0 = saf animasyon, 1 = tam çırpınma. "Hareketi azalt" açıksa ağırlık yarıya iner.
    /// </summary>
    public sealed class FlailRig : MonoBehaviour
    {
        private struct Limb
        {
            public Transform Bone;
            public float Gain;      // Ataletle ne kadar geriden gelir.
            public float Flail;     // Rastgele çırpınma payı.
            public float Stiffness; // Yay sertliği (büyük = çabuk toparlanır).
            public Vector3 Angle;   // Şu anki ek dönüş (derece, kemiğin yerel ekseninde).
            public Vector3 Velocity;
            public float Seed;
        }

        private static readonly (string Bone, float Gain, float Flail, float Stiffness)[] Layout =
        {
            ("spine", 0.6f, 6f, 90f),
            ("head", 1.4f, 14f, 70f),
            ("upperarm.l", 2.2f, 55f, 45f),
            ("upperarm.r", 2.2f, 55f, 45f),
            ("lowerarm.l", 1.6f, 40f, 55f),
            ("lowerarm.r", 1.6f, 40f, 55f),
            ("upperleg.l", 1.4f, 38f, 60f),
            ("upperleg.r", 1.4f, 38f, 60f),
            ("lowerleg.l", 1.0f, 30f, 70f),
            ("lowerleg.r", 1.0f, 30f, 70f),
        };

        private const float Damping = 9f;
        private const float MaxAngle = 75f;

        private Limb[] _limbs;
        private Vector3 _lastPosition;
        private Vector3 _lastVelocity;
        private float _weight;
        private float _targetWeight;
        private float _flailAmount;
        private bool _initialized;

        /// <summary>Hedef çırpınma: <paramref name="weight"/> ne kadar etkili, <paramref name="flail"/> ne kadar rastgele çırpınır (0-1).</summary>
        public void SetTarget(float weight, float flail)
        {
            _targetWeight = Mathf.Clamp01(weight);
            _flailAmount = Mathf.Clamp01(flail);
        }

        /// <summary>Durum adına göre ağırlık ve çırpınma (testli).</summary>
        public static (float Weight, float Flail) For(bool thrown, bool held, bool stunned, bool airborne)
        {
            if (thrown)
            {
                return (1f, 1f);
            }

            if (held)
            {
                return (0.9f, 0.55f);
            }

            if (stunned)
            {
                return (0.6f, 0.25f);
            }

            return airborne ? (0.45f, 0.1f) : (0.3f, 0f);
        }

        private void Initialize()
        {
            _initialized = true;
            var found = new System.Collections.Generic.List<Limb>();
            foreach ((string boneName, float gain, float flail, float stiffness) in Layout)
            {
                Transform bone = FindDeep(transform, boneName);
                if (bone != null)
                {
                    found.Add(new Limb { Bone = bone, Gain = gain, Flail = flail, Stiffness = stiffness, Seed = Random.value * 100f });
                }
            }

            _limbs = found.ToArray();
            _lastPosition = transform.position;
        }

        private void LateUpdate()
        {
            if (!_initialized)
            {
                Initialize();
            }

            float dt = Time.deltaTime;
            if (dt <= 0f || _limbs.Length == 0)
            {
                return;
            }

            float reduce = Kaos.Settings.GameSettings.Current.reduceMotion ? 0.5f : 1f;
            _weight = Mathf.MoveTowards(_weight, _targetWeight * reduce, dt * 4f);

            Vector3 velocity = (transform.position - _lastPosition) / dt;
            Vector3 acceleration = Vector3.ClampMagnitude((velocity - _lastVelocity) / dt, 80f);
            _lastPosition = transform.position;
            _lastVelocity = velocity;

            float time = Time.time;
            for (int i = 0; i < _limbs.Length; i++)
            {
                ref Limb limb = ref _limbs[i];
                if (limb.Bone == null)
                {
                    continue;
                }

                // Atalet: gövde hızlanınca uzuv ters yöne savrulur (kemiğin yerel eksenine çevrilir).
                Vector3 localAcc = limb.Bone.InverseTransformDirection(-acceleration);
                Vector3 inertia = new Vector3(localAcc.z, 0f, -localAcc.x) * limb.Gain;

                // Çırpınma: her uzuv kendi ritminde (tohumlu dalga) sallanır.
                float s = limb.Seed;
                Vector3 flail = new Vector3(
                    Mathf.Sin(time * 13f + s) + 0.5f * Mathf.Sin(time * 21f + s * 2f),
                    Mathf.Sin(time * 9f + s * 3f) * 0.5f,
                    Mathf.Cos(time * 11f + s)) * (limb.Flail * _flailAmount);

                Vector3 target = Vector3.ClampMagnitude(inertia + flail, MaxAngle);
                Vector3 force = (target - limb.Angle) * limb.Stiffness - limb.Velocity * Damping;
                limb.Velocity += force * dt;
                limb.Angle += limb.Velocity * dt;
                limb.Angle = Vector3.ClampMagnitude(limb.Angle, MaxAngle);

                limb.Bone.localRotation *= Quaternion.Euler(limb.Angle * _weight);
            }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            return null;
        }
    }
}
