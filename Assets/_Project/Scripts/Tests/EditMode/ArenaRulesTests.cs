using System.Linq;
using Kaos.Minigames;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Arena korkuluğu kuralları (2026-12-02).</summary>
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
    }
}
