using System.Collections;
using System.Linq;
using Kaos.DevTools;
using Kaos.Minigames.SicakBomba;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Kaos.Tests.PlayMode
{
    /// <summary>
    /// Sıcak Bomba sahnesini ve ağsız önizlemeyi denetler (F07): bomba başta birinin elinde görünür; zaman hızlandırılınca
    /// 4 Kolay botlu tur 3 patlamayla biter ve sıralama doğru çıkar.
    /// </summary>
    public sealed class SicakBombaPreviewTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Minigames/SicakBomba_Preview.unity";

        private SicakBombaPreview _preview;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Bu test sahneyi editör yoluyla açar; yalnızca editörde çalışır.");
#endif
            yield return null;
            _preview = Object.FindFirstObjectByType<SicakBombaPreview>();
            Assert.That(_preview, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator RestoreTime()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Start_BombHeldAndVisibleAboveHolder()
        {
            yield return new WaitForFixedUpdate();
            var rules = _preview.Rules;
            Assert.That(rules, Is.Not.Null, "önizleme başlamalı (ayar bağlantısı?)");
            Assert.That(rules.State, Is.EqualTo(BombState.Held));

            GameObject bomb = GameObject.Find("Bomb (yer tutucu)");
            Transform holder = GameObject.Find("PreviewBot" + rules.Holder).transform;
            Assert.That(bomb.activeSelf, Is.True);
            Assert.That(Vector2.Distance(new Vector2(bomb.transform.position.x, bomb.transform.position.z),
                new Vector2(holder.position.x, holder.position.z)), Is.LessThan(0.01f), "bomba taşıyanın üstünde");
        }

        [UnityTest]
        public IEnumerator FastForward_RoundEndsWithThreeExplosions()
        {
            Time.timeScale = 8f;
            float waited = 0f;
            while (waited < 15f && (_preview.Rules == null || !_preview.Rules.IsFinished))
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            var rules = _preview.Rules;
            Assert.That(rules.IsFinished, Is.True, "tur 2 dakikalık oyun süresinde bitmeli");
            Assert.That(rules.ExplosionCount, Is.EqualTo(3));
            Assert.That(rules.Alive.Count, Is.EqualTo(1));
            var ranking = rules.BuildRanking();
            Assert.That(ranking.Count(p => p.Place == 1), Is.EqualTo(1));
            Assert.That(ranking.Select(p => p.Points).OrderByDescending(p => p), Is.EqualTo(new[] { 3, 2, 1, 0 }));
        }
    }
}
