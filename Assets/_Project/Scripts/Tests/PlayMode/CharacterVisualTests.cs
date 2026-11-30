using System.Collections;
using Kaos.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kaos.Tests.PlayMode
{
    /// <summary>
    /// CharacterVisual bileşeninin hareket kaynağını okuyup yalnızca görsel alt nesneyi değiştirdiğini denetler.
    /// Gerçek karakter gövdesi Fusion ile yazılacağı için burada sahte bir hareket kaynağı kullanılır.
    /// </summary>
    public sealed class CharacterVisualTests
    {
        /// <summary>Testte hızı elle ayarlanan sahte hareket kaynağı.</summary>
        private sealed class FakeMotionSource : MonoBehaviour, ICharacterMotionSource
        {
            public Vector3 Velocity { get; set; }
            public bool IsGrounded { get; set; } = true;
            public float MaxSpeed => 7f;
        }

        private GameObject _root;
        private FakeMotionSource _source;
        private Transform _visual;

        [SetUp]
        public void Create()
        {
            _root = new GameObject("TestCharacter");
            _source = _root.AddComponent<FakeMotionSource>();
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(_root.transform, false);
            _visual.gameObject.AddComponent<CharacterVisual>();
        }

        [TearDown]
        public void Destroy()
        {
            Object.Destroy(_root);
        }

        [UnityTest]
        public IEnumerator Rising_StretchesOnlyTheVisual()
        {
            _source.IsGrounded = false;
            _source.Velocity = new Vector3(0f, 10f, 0f);
            yield return null;
            yield return null;

            Assert.That(_visual.localScale.y, Is.GreaterThan(1.05f), "görsel uzamalı");
            Assert.That(_root.transform.localScale, Is.EqualTo(Vector3.one), "kök (çarpışma) değişmemeli");
        }

        [UnityTest]
        public IEnumerator Landing_SquashesTheVisual()
        {
            _source.IsGrounded = false;
            _source.Velocity = new Vector3(0f, -12f, 0f);
            yield return null;

            _source.IsGrounded = true;
            _source.Velocity = Vector3.zero;
            yield return null;

            Assert.That(_visual.localScale.y, Is.LessThan(0.95f), "inişte basılmalı");
        }
    }
}
