using System.Collections;
using Kaos.DevTools;
using Kaos.Minigames.CokenZemin;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Kaos.Tests.PlayMode
{
    /// <summary>
    /// Çöken Zemin sahnesindeki karo görünümünü denetler (F06): karo sayısı, titreme, çökünce çarpışmanın kapanması
    /// ve gerçek fizikle düşme. Önizleme aracı kapatılır ki ızgarayı yalnızca test sürsün.
    /// </summary>
    public sealed class TileFloorTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Minigames/CokenZemin_Preview.unity";

        private TileFloor _floor;
        private TileGrid _grid;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Bu test sahneyi editör yoluyla açar; yalnızca editörde çalışır.");
#endif
            Object.FindFirstObjectByType<CokenZeminPreview>().enabled = false;
            yield return null;
            _floor = Object.FindFirstObjectByType<TileFloor>();
            Assert.That(_floor, Is.Not.Null);
            _grid = new TileGrid(_floor.Settings, Time.fixedDeltaTime);
        }

        [UnityTest]
        public IEnumerator BuildsEveryTile_AllSolid()
        {
            Assert.That(_floor.transform.childCount, Is.EqualTo(_grid.TileCount), "2 kat × 144 karo");
            _floor.Apply(_grid, 0);
            Assert.That(_floor.IsSolid(0) && _floor.IsSolid(_grid.TileCount - 1), Is.True);
            yield break;
        }

        [UnityTest]
        public IEnumerator TilePositions_MatchGridMath()
        {
            // Izgara matematiği ile sahnedeki küp aynı yerde olmalı (host hesabı = görüntü).
            for (int tile = 0; tile < _grid.TileCount; tile += 37)
            {
                Vector2 center = _grid.TileCenter(tile, out int floor);
                Vector3 position = _floor.Tile(tile).position;
                Assert.That(Vector2.Distance(new Vector2(position.x, position.z), center), Is.LessThan(1e-3f), $"karo {tile}");
                Assert.That(_grid.FloorAt(position.y + 0.3f), Is.EqualTo(floor));
            }

            yield break;
        }

        [UnityTest]
        public IEnumerator SteppedTile_Trembles_ThenCollapses_ColliderOff()
        {
            int tile = _grid.TileAt(1, Vector2.zero);
            _grid.StepOn(tile, 10);
            _grid.Advance(20);
            _floor.Apply(_grid, 20);
            Assert.That(_floor.IsSolid(tile), Is.True, "titrerken üstünde durulur");

            int collapseTick = 10 + _grid.CollapseTicks;
            _grid.Advance(collapseTick);
            _floor.Apply(_grid, collapseTick + 5);
            Assert.That(_floor.IsSolid(tile), Is.False, "çökünce çarpışma kapanır");
            Assert.That(_floor.Tile(tile).position.y, Is.LessThan(_floor.Settings.FloorHeight(1) - 0.3f), "aşağı düşer");
            yield break;
        }

        [UnityTest]
        public IEnumerator BallOnCollapsedTile_FallsToLowerFloor()
        {
            int tile = _grid.TileAt(1, new Vector2(0.75f, 0.75f));
            _floor.Apply(_grid, 0);
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.transform.position = new Vector3(0.75f, 7f, 0.75f);
            ball.AddComponent<Rigidbody>();
            yield return new WaitForSeconds(0.8f);
            Assert.That(ball.transform.position.y, Is.GreaterThan(5.9f), "üst katta durmalı");

            _grid.StepOn(tile, 0);
            _grid.Advance(_grid.CollapseTicks);
            _floor.Apply(_grid, _grid.CollapseTicks);
            yield return new WaitForSeconds(1.2f);

            Assert.That(ball.transform.position.y, Is.LessThan(1f).And.GreaterThan(0f), "alt kata inmeli");
            Object.Destroy(ball);
        }
    }
}
