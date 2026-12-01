using Kaos.Cosmetics;
using Kaos.Effects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Aşama A: yaylı savrulma, elenme ragdoll'u ve oynak gözler.</summary>
    public sealed class CharacterFeelTests
    {
        private GameObject _parent;

        [TearDown]
        public void Cleanup()
        {
            if (_parent != null)
            {
                Object.DestroyImmediate(_parent);
            }
        }

        private GameObject BuildModel()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>("Assets/_Project/Resources/CosmeticCatalog.asset");
            _parent = new GameObject("FeelTest");
            return CharacterAppearance.Build(catalog, new CharacterLoadout(0, 1, 1, 0, 0), _parent.transform);
        }

        [Test]
        public void Flail_StrongestWhenThrown_CalmOnGround()
        {
            Assert.That(FlailRig.For(true, false, false, true).Weight, Is.EqualTo(1f));
            Assert.That(FlailRig.For(false, true, false, false).Flail, Is.GreaterThan(FlailRig.For(false, false, true, false).Flail));
            Assert.That(FlailRig.For(false, false, false, false).Flail, Is.EqualTo(0f));
            Assert.That(FlailRig.For(false, false, false, false).Weight, Is.LessThan(FlailRig.For(false, false, false, true).Weight));
        }

        [Test]
        public void PupilSpring_MovesTowardTarget_StaysInsideEye()
        {
            Vector2 velocity = Vector2.zero;
            Vector2 offset = Vector2.zero;
            for (int i = 0; i < 120; i++)
            {
                offset = GooglyEyes.Spring(offset, ref velocity, new Vector2(0.5f, 0f), 1f / 60f);
            }

            Assert.That(offset.x, Is.EqualTo(0.5f).Within(0.05f));
            velocity = new Vector2(500f, 500f);
            offset = GooglyEyes.Spring(Vector2.zero, ref velocity, Vector2.zero, 0.1f);
            Assert.That(offset.magnitude, Is.LessThanOrEqualTo(1.0001f), "Gözbebeği göz dışına çıkmaz");
        }

        [Test]
        public void Signature_BigHead_AndGooglyEyes()
        {
            GameObject model = BuildModel();
            Transform head = null;
            foreach (Transform t in model.GetComponentsInChildren<Transform>())
            {
                if (t.name == "head")
                {
                    head = t;
                }
            }

            Assert.That(head.localScale.x, Is.EqualTo(CharacterAppearance.HeadScale).Within(1e-4));
            GooglyEyes eyes = model.GetComponentInChildren<GooglyEyes>();
            Assert.That(eyes, Is.Not.Null);
            Assert.That(eyes.transform.IsChildOf(head), Is.True);
            Assert.That(eyes.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(4), "2 göz akı + 2 gözbebeği");
        }

        [Test]
        public void DeathRagdoll_BuildsJointedBodies_OnRagdollLayer()
        {
            GameObject model = BuildModel();
            int count = DeathRagdoll.Build(model, Vector3.up);
            Assert.That(count, Is.EqualTo(11));
            Assert.That(model.GetComponentsInChildren<CharacterJoint>().Length, Is.EqualTo(10), "Kalça dışında her gövde ebeveynine eklemli");
            int layer = LayerMask.NameToLayer(DeathRagdoll.LayerName);
            Assert.That(layer, Is.GreaterThanOrEqualTo(0), "Ragdoll katmanı tanımlı olmalı");
            foreach (Rigidbody body in model.GetComponentsInChildren<Rigidbody>())
            {
                Assert.That(body.gameObject.layer, Is.EqualTo(layer));
            }

            Assert.That(Physics.GetIgnoreLayerCollision(layer, LayerMask.NameToLayer("Player")), Is.True, "Oyuncuları itmez");
            Assert.That(Physics.GetIgnoreLayerCollision(layer, LayerMask.NameToLayer("Ground")), Is.False, "Zemine düşer");
        }
    }
}
