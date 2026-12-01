using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Effects
{
    /// <summary>
    /// Elenme ragdoll'u (Aşama A1): elenen karakterin görüntü kopyası gerçek fizikli eklemli bebeğe dönüşür; verilen hızla savrulur,
    /// yere/duvara çarpar, sonra küçülerek kaybolur. Karakter ağda zaten kaldırılmıştır; bu kopya yalnızca görüntüdür ve
    /// "Ragdoll" katmanında yalnızca zemin ve çevreyle çarpışır (oyuncuları itmez). Hareketi azalt açıksa savrulmadan küçülür.
    /// </summary>
    public sealed class DeathRagdoll : MonoBehaviour
    {
        public const string LayerName = "Ragdoll";
        public const float LifeSeconds = 2.6f;
        private const float ShrinkSeconds = 0.5f;

        // Kemik, ebeveyn kemik (eklem), şekil yarıçapı (model ölçeğinden önce).
        private static readonly (string Bone, string Parent, float Radius)[] Bodies =
        {
            ("hips", null, 0.28f),
            ("chest", "hips", 0.32f),
            ("head", "chest", 0.42f),
            ("upperarm.l", "chest", 0.11f),
            ("lowerarm.l", "upperarm.l", 0.1f),
            ("upperarm.r", "chest", 0.11f),
            ("lowerarm.r", "upperarm.r", 0.1f),
            ("upperleg.l", "hips", 0.13f),
            ("lowerleg.l", "upperleg.l", 0.12f),
            ("upperleg.r", "hips", 0.13f),
            ("lowerleg.r", "upperleg.r", 0.12f),
        };

        private float _startedAt;
        private Vector3 _startScale;
        private Transform _hips;

        /// <summary>Modeli karakterden ayırır ve ragdoll olarak fırlatır.</summary>
        public static void Launch(GameObject model, Vector3 velocity)
        {
            if (model == null)
            {
                return;
            }

            model.transform.SetParent(null, true);
            if (Kaos.Settings.GameSettings.Current.reduceMotion)
            {
                EliminationFlight.Launch(model); // Sakin sürüm: yerinde küçülür.
                return;
            }

            foreach (Animator a in model.GetComponentsInChildren<Animator>())
            {
                a.enabled = false;
            }

            foreach (FlailRig f in model.GetComponentsInChildren<FlailRig>())
            {
                f.enabled = false;
            }

            Build(model, velocity);
            model.AddComponent<DeathRagdoll>();
        }

        /// <summary>Kemiklere fizik gövdesi, şekil ve eklem ekler. Kurulan gövde sayısını döndürür (testli).</summary>
        public static int Build(GameObject model, Vector3 velocity)
        {
            int layer = LayerMask.NameToLayer(LayerName);
            var bones = new Dictionary<string, Transform>();
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (!bones.ContainsKey(t.name))
                {
                    bones.Add(t.name, t);
                }
            }

            float scale = model.transform.lossyScale.y;
            var made = new Dictionary<string, Rigidbody>();
            var spin = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 6f;
            foreach ((string boneName, string parentName, float radius) in Bodies)
            {
                if (!bones.TryGetValue(boneName, out Transform bone))
                {
                    continue;
                }

                if (layer >= 0)
                {
                    bone.gameObject.layer = layer;
                }

                var body = bone.gameObject.AddComponent<Rigidbody>();
                body.mass = boneName == "hips" || boneName == "chest" ? 3f : 1f;
                body.linearDamping = 0.15f;
                body.angularDamping = 0.6f;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.linearVelocity = velocity;
                body.angularVelocity = spin;

                // Şekil: uzuvlarda kemikten çocuğuna uzanan kapsül, kafa ve gövdede küre.
                Transform child = FirstChildBone(bone);
                if (child != null && boneName != "head" && boneName != "hips")
                {
                    var capsule = bone.gameObject.AddComponent<CapsuleCollider>();
                    Vector3 local = bone.InverseTransformPoint(child.position);
                    capsule.direction = MajorAxis(local);
                    capsule.center = local * 0.5f;
                    capsule.height = local.magnitude + radius;
                    capsule.radius = radius;
                }
                else
                {
                    var sphere = bone.gameObject.AddComponent<SphereCollider>();
                    sphere.radius = radius;
                    sphere.center = boneName == "head" ? Vector3.up * radius * 0.8f : Vector3.zero;
                }

                if (parentName != null && made.TryGetValue(parentName, out Rigidbody parent))
                {
                    var joint = bone.gameObject.AddComponent<CharacterJoint>();
                    joint.connectedBody = parent;
                    joint.enablePreprocessing = false;
                    joint.lowTwistLimit = new SoftJointLimit { limit = -40f };
                    joint.highTwistLimit = new SoftJointLimit { limit = 40f };
                    joint.swing1Limit = new SoftJointLimit { limit = boneName.StartsWith("upperarm") ? 80f : 45f };
                    joint.swing2Limit = new SoftJointLimit { limit = 35f };
                }

                made.Add(boneName, body);
            }

            _ = scale; // Yarıçaplar kemiğin yerel ölçeğinde; model ölçeği kemiklere zaten uygulanır.
            return made.Count;
        }

        private static Transform FirstChildBone(Transform bone)
        {
            foreach (Transform c in bone)
            {
                if (c.GetComponent<Renderer>() == null)
                {
                    return c;
                }
            }

            return null;
        }

        private static int MajorAxis(Vector3 v)
        {
            Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
            return a.x > a.y && a.x > a.z ? 0 : (a.y > a.z ? 1 : 2);
        }

        private void Start()
        {
            _startedAt = Time.time;
            foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.updateWhenOffscreen = true; // Kemikler savrulunca sınır kutusu kesilmesin.
            }
        }

        private void Update()
        {
            float t = Time.time - _startedAt;
            float shrinkStart = LifeSeconds - ShrinkSeconds;
            if (t > shrinkStart)
            {
                // Küçülme: gövdeler dondurulur, kalça kemiği (tüm iskeletin kökü) kendi yerinde küçülür.
                if (_hips == null)
                {
                    foreach (Rigidbody body in GetComponentsInChildren<Rigidbody>())
                    {
                        body.isKinematic = true;
                    }

                    foreach (Transform bone in GetComponentsInChildren<Transform>())
                    {
                        if (bone.name == "hips")
                        {
                            _hips = bone;
                            _startScale = bone.localScale;
                            break;
                        }
                    }
                }

                float k = Mathf.Clamp01((t - shrinkStart) / ShrinkSeconds);
                if (_hips != null)
                {
                    _hips.localScale = _startScale * Mathf.Max(0.001f, 1f - k);
                }
            }

            if (t >= LifeSeconds)
            {
                Destroy(gameObject);
            }
        }
    }
}
