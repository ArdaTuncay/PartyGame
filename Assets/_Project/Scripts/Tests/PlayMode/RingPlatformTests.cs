using System.Collections;
using Kaos.DevTools;
using Kaos.Minigames.ItisRingi;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Kaos.Tests.PlayMode
{
    /// <summary>
    /// İtiş Ringi sahnesindeki platformu denetler (F05): halkalar süreye göre titrer ve düşer, düşen halkanın
    /// çarpışması kapanır, ortadaki daire hep kalır. Önizleme aracı kapatılır ki süreyi yalnızca test sürsün.
    /// </summary>
    public sealed class RingPlatformTests
    {
        // ItisRingi.unity artık ağ sahnesi (F05); eski önizlemeli hali testler için ayrı sahnede (önizleme silinince bu da gider).
        private const string ScenePath = "Assets/_Project/Scenes/Minigames/ItisRingi_Preview.unity";

        private RingPlatform _platform;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Bu test sahneyi editör yoluyla açar; yalnızca editörde çalışır.");
#endif
            Object.FindFirstObjectByType<ItisRingiPreview>().enabled = false;
            yield return null;
            _platform = Object.FindFirstObjectByType<RingPlatform>();
            Assert.That(_platform, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator AtStart_AllRingsSolid_CenterExists()
        {
            _platform.Apply(0f);
            for (int i = 0; i < _platform.Schedule.RingCount; i++)
            {
                Assert.That(_platform.IsSolid(i), Is.True, $"halka {i}");
                Assert.That(_platform.Ring(i).localPosition, Is.EqualTo(Vector3.zero));
            }

            Assert.That(GameObject.Find("CenterDisc"), Is.Not.Null);
            yield break;
        }

        [UnityTest]
        public IEnumerator BeforeFall_OuterRingTrembles_StillSolid()
        {
            _platform.Apply(19f);

            Assert.That(_platform.IsSolid(0), Is.True, "titrerken üstünde durulabilir");
            Assert.That(_platform.Ring(0).localPosition, Is.Not.EqualTo(Vector3.zero), "titremeli");
            Assert.That(_platform.Ring(1).localPosition, Is.EqualTo(Vector3.zero));
            yield break;
        }

        [UnityTest]
        public IEnumerator AfterFall_RingNotSolid_DropsThenHides()
        {
            _platform.Apply(21f);
            Assert.That(_platform.IsSolid(0), Is.False, "düşen halkanın çarpışması hemen kapanmalı");
            Assert.That(_platform.Ring(0).localPosition.y, Is.LessThan(0f));
            Assert.That(_platform.IsSolid(1), Is.True);

            _platform.Apply(30f);
            Assert.That(_platform.Ring(0).gameObject.activeSelf, Is.False, "bir süre sonra gizlenmeli");
            yield break;
        }

        [UnityTest]
        public IEnumerator SuddenDeath_CenterTremblesThenFalls()
        {
            _platform.Apply(89f, centerFallTime: 90f);
            Assert.That(_platform.IsCenterSolid, Is.True);
            Assert.That(GameObject.Find("CenterDisc").transform.localPosition, Is.Not.EqualTo(Vector3.zero), "titremeli");

            _platform.Apply(90.5f, centerFallTime: 90f);
            Assert.That(_platform.IsCenterSolid, Is.False, "ani ölümde orta da düşer");
            yield break;
        }

        [UnityTest]
        public IEnumerator SupportsPlayer_UntilRingFalls()
        {
            // Dış halkanın üstüne bırakılan bir küre önce durur, halka düşünce aşağı düşer (çarpışma gerçekten kapanıyor mu?).
            _platform.Apply(0f);
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.position = new Vector3(7.2f, 1f, 0f);
            ball.AddComponent<Rigidbody>();

            yield return new WaitForSeconds(1f);
            Assert.That(ball.transform.position.y, Is.GreaterThan(0f), "halkanın üstünde durmalı");

            _platform.Apply(21f);
            yield return new WaitForSeconds(1f);
            Assert.That(ball.transform.position.y, Is.LessThan(-1f), "halka düşünce aşağı düşmeli");
            Object.Destroy(ball);
        }

        [UnityTest]
        public IEnumerator Preview_KeepsBotsOnPlatform_ForFirstSeconds()
        {
            var preview = Object.FindFirstObjectByType<ItisRingiPreview>();
            preview.enabled = true;
            // Start, enabled=false iken çalışmadı; bileşen yeniden açılınca bir sonraki karede çalışır.
            yield return new WaitForSeconds(1f);

            Assert.That(preview.Rules, Is.Not.Null);
            Assert.That(preview.Rules.Alive.Count, Is.EqualTo(4), "ilk saniyelerde kimse kendiliğinden düşmemeli");
        }
    }
}
