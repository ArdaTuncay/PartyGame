using System.Collections.Generic;
using Kaos.Player;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Yerel oyun koltuklarını denetler (F18).</summary>
    public sealed class LocalSeatsTests
    {
        [Test]
        public void Join_TakesTheFirstFreeSeat_InOrder()
        {
            var seats = new LocalSeats();
            Assert.That(seats.TryJoin(10, out int a), Is.True);
            Assert.That(seats.TryJoin(11, out int b), Is.True);
            Assert.That(seats.TryJoin(12, out int c), Is.True);
            Assert.That(new[] { a, b, c }, Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(seats.Count, Is.EqualTo(3));
        }

        [Test]
        public void SameDevice_CannotTakeTwoSeats()
        {
            var seats = new LocalSeats();
            seats.TryJoin(5, out _);
            Assert.That(seats.TryJoin(5, out int seat), Is.False);
            Assert.That(seat, Is.EqualTo(LocalSeats.Empty));
            Assert.That(seats.Count, Is.EqualTo(1));
        }

        [Test]
        public void FifthDevice_IsRejected_WhenFull()
        {
            var seats = new LocalSeats();
            for (int i = 0; i < LocalSeats.MaxSeats; i++)
            {
                Assert.That(seats.TryJoin(100 + i, out _), Is.True);
            }

            Assert.That(seats.IsFull, Is.True);
            Assert.That(seats.TryJoin(999, out _), Is.False);
        }

        [Test]
        public void InvalidDeviceId_IsRejected()
        {
            Assert.That(new LocalSeats().TryJoin(-1, out _), Is.False);
        }

        [Test]
        public void Leave_FreesTheSeat_AndLaterJoinTakesIt_OthersKeepTheirs()
        {
            var seats = new LocalSeats();
            seats.TryJoin(1, out _);
            seats.TryJoin(2, out _);
            seats.TryJoin(3, out _);

            Assert.That(seats.Leave(2), Is.True);
            Assert.That(seats.SeatOf(1), Is.EqualTo(0));
            Assert.That(seats.SeatOf(3), Is.EqualTo(2), "diğer oyuncuların koltuğu (ve kimliği) kaymaz");
            Assert.That(seats.IsOccupied(1), Is.False);

            seats.TryJoin(4, out int seat);
            Assert.That(seat, Is.EqualTo(1));
            Assert.That(seats.Leave(77), Is.False);
        }

        [Test]
        public void PlayerIds_FollowSeats()
        {
            var seats = new LocalSeats();
            seats.TryJoin(1, out _);
            seats.TryJoin(2, out _);
            seats.TryJoin(3, out _);
            seats.Leave(2);

            Assert.That(seats.PlayerIds(), Is.EqualTo(new[] { 1, 3 }));
            Assert.That(LocalSeats.PlayerIdOf(0), Is.EqualTo(1));
            Assert.That(LocalSeats.SeatOfPlayer(4), Is.EqualTo(3));
            Assert.That(LocalSeats.SeatOfPlayer(5), Is.EqualTo(LocalSeats.Empty));
            Assert.That(LocalSeats.SeatOfPlayer(1001), Is.EqualTo(LocalSeats.Empty));
        }

        [Test]
        public void Events_FireOnJoinAndLeave()
        {
            var seats = new LocalSeats();
            var log = new List<string>();
            seats.Joined += (seat, device) => log.Add($"J{seat}:{device}");
            seats.Left += (seat, device) => log.Add($"L{seat}:{device}");

            seats.TryJoin(8, out _);
            seats.TryJoin(8, out _); // Tekrar: olay yok.
            seats.Leave(8);

            Assert.That(log, Is.EqualTo(new[] { "J0:8", "L0:8" }));
        }

        [Test]
        public void Clear_EmptiesEverything()
        {
            var seats = new LocalSeats();
            seats.TryJoin(1, out _);
            seats.TryJoin(2, out _);
            seats.Clear();
            Assert.That(seats.Count, Is.EqualTo(0));
            Assert.That(seats.TryJoin(1, out int seat), Is.True);
            Assert.That(seat, Is.EqualTo(0));
        }
    }
}
