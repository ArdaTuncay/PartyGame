using System.Linq;
using Kaos.Minigames;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Arena korkuluğu ve kurtarma zıplaması kuralları (2026-12-02).</summary>
    public sealed class ArenaRulesTests
    {
        [Test]
        public void BreakTimes_SpreadOverWindow_SameForEveryone_NeverForWalls()
        {
            float[] times = Enumerable.Range(0, 20).Select(i => ArenaRules.BreakTime(i, 20, 20f, 45f, 1234)).ToArray();
            Assert.That(times.Min(), Is.EqualTo(20f).Within(1e-4));
            Assert.That(times.Max(), Is.EqualTo(45f).Within(1e-4));
            Assert.That(times.Distinct().Count(), Is.EqualTo(20), "Her parça farklı anda yıkılır");
            Assert.That(ArenaRules.BreakTime(7, 20, 20f, 45f, 1234), Is.EqualTo(times[7]), "Aynı tohum aynı sıra (ağda herkeste)");
            Assert.That(ArenaRules.BreakTime(3, 20, -1f, 45f, 1234), Is.EqualTo(float.PositiveInfinity), "Duvar yıkılmaz");
        }

        [Test]
        public void EdgeDistance_AndInward_ForCircleAndSquare()
        {
            Assert.That(ArenaRules.EdgeDistance(new Vector2(13f, 0f), Vector2.zero, ArenaShape.Circle, 12f), Is.EqualTo(1f).Within(1e-4));
            Assert.That(ArenaRules.EdgeDistance(new Vector2(5f, 11f), Vector2.zero, ArenaShape.Square, 10f), Is.EqualTo(1f).Within(1e-4));
            Assert.That(ArenaRules.InwardDirection(new Vector2(13f, 0f), Vector2.zero, ArenaShape.Circle), Is.EqualTo(Vector2.left));
            Assert.That(ArenaRules.InwardDirection(new Vector2(4f, 11f), Vector2.zero, ArenaShape.Square), Is.EqualTo(Vector2.down));
        }

        [Test]
        public void Recovery_OnlyJustOutsideEdge_AndJustBelowFloor_WhileFalling()
        {
            Assert.That(ArenaRules.CanRecover(new Vector3(13f, -1f, 0f), -5f, Vector2.zero, ArenaShape.Circle, 12f, 0f), Is.True);
            Assert.That(ArenaRules.CanRecover(new Vector3(13f, -1f, 0f), 5f, Vector2.zero, ArenaShape.Circle, 12f, 0f), Is.False, "Yükselirken değil");
            Assert.That(ArenaRules.CanRecover(new Vector3(18f, -1f, 0f), -5f, Vector2.zero, ArenaShape.Circle, 12f, 0f), Is.False, "Çok uzakta");
            Assert.That(ArenaRules.CanRecover(new Vector3(13f, -4f, 0f), -5f, Vector2.zero, ArenaShape.Circle, 12f, 0f), Is.False, "Çok derinde");
            Assert.That(ArenaRules.CanRecover(new Vector3(5f, 1f, 0f), -5f, Vector2.zero, ArenaShape.Circle, 12f, 0f), Is.False, "Arenanın üstünde");
        }
    }
}
