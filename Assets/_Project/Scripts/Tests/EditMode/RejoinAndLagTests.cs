using Kaos.Match;
using Kaos.Player.Grab;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Geliştirme paketi 2. grup: kopan oyuncunun geri dönmesi ve gecikme telafili tutma.</summary>
    public sealed class RejoinAndLagTests
    {
        [Test]
        public void Rejoin_OnlyAwayDeviceAcceptedDuringMatch()
        {
            var registry = new RejoinRegistry();
            registry.Register("cihazA", 2);
            registry.Register("cihazB", 3);
            Assert.That(registry.Accepts("yabanci", inMatch: false), Is.True, "Lobide herkes girer");
            Assert.That(registry.Accepts("yabanci", inMatch: true), Is.False, "Maç sürerken yabancı giremez");
            Assert.That(registry.Accepts("cihazA", inMatch: true), Is.False, "Çıkmamış oyuncu ikinci kez giremez");

            registry.MarkAway(2);
            Assert.That(registry.Accepts("cihazA", inMatch: true), Is.True);
            Assert.That(registry.TryGetReturning("cihazA", out int id), Is.True);
            Assert.That(id, Is.EqualTo(2));

            registry.MarkBack(2);
            Assert.That(registry.Away, Is.Empty);
            Assert.That(registry.Accepts("cihazA", inMatch: true), Is.False);
        }

        [Test]
        public void Rejoin_DroppedOnLobbyReturn()
        {
            var registry = new RejoinRegistry();
            registry.Register("cihazA", 2);
            registry.MarkAway(2);
            registry.DropAway();
            Assert.That(registry.TryGetReturning("cihazA", out _), Is.False);
            registry.MarkAway(2);
            Assert.That(registry.Away, Is.Empty, "Kaydı silinen oyuncu uzakta sayılmaz");
        }

        [Test]
        public void GrabHistory_RewindsToSeenTick_ForgetsOld()
        {
            var history = new GrabHistory();
            for (int t = 0; t < 40; t++)
            {
                history.Record(7, t, new Vector3(t, 0f, 0f));
            }

            Assert.That(history.TrySample(7, 35, out Vector3 p), Is.True);
            Assert.That(p.x, Is.EqualTo(35f));
            Assert.That(history.TrySample(7, 10, out _), Is.False, "Çok eski adım saklanmaz");
            Assert.That(history.TrySample(8, 35, out _), Is.False);
        }

        [Test]
        public void GrabHistory_LagTicks_HalfRttPlusInterpolation_Clamped()
        {
            Assert.That(GrabHistory.LagTicks(0.1, 1f / 64f), Is.EqualTo(Mathf.RoundToInt(0.05f * 64f) + 2));
            Assert.That(GrabHistory.LagTicks(5.0, 1f / 64f), Is.EqualTo(GrabHistory.MaxTicks - 1));
            Assert.That(GrabHistory.LagTicks(0, 1f / 64f), Is.Zero);
        }
    }
}
