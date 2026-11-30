using Kaos.Match;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    public sealed class SpectatorSelectorTests
    {
        [Test]
        public void Starts_InOverview()
        {
            var selector = new SpectatorSelector();
            selector.SetAlive(new[] { 1, 2 });
            Assert.That(selector.IsOverview, Is.True);
        }

        [Test]
        public void Next_FromOverview_PicksFirst_AndWrapsAround()
        {
            var selector = new SpectatorSelector();
            selector.SetAlive(new[] { 3, 1, 2 });
            selector.Next();
            Assert.That(selector.Selected, Is.EqualTo(1));
            selector.Next();
            selector.Next();
            Assert.That(selector.Selected, Is.EqualTo(3));
            selector.Next();
            Assert.That(selector.Selected, Is.EqualTo(1), "başa sarar");
        }

        [Test]
        public void Previous_FromOverview_PicksLast()
        {
            var selector = new SpectatorSelector();
            selector.SetAlive(new[] { 1, 2, 3 });
            selector.Previous();
            Assert.That(selector.Selected, Is.EqualTo(3));
            selector.Previous();
            Assert.That(selector.Selected, Is.EqualTo(2));
        }

        [Test]
        public void SelectedPlayerEliminated_FallsBackToOverview()
        {
            var selector = new SpectatorSelector();
            selector.SetAlive(new[] { 1, 2 });
            selector.Next();
            Assert.That(selector.Selected, Is.EqualTo(1));
            selector.SetAlive(new[] { 2 });
            Assert.That(selector.IsOverview, Is.True);
        }

        [Test]
        public void NobodyAlive_StaysInOverview()
        {
            var selector = new SpectatorSelector();
            selector.SetAlive(new int[0]);
            selector.Next();
            Assert.That(selector.IsOverview, Is.True);
        }

        [Test]
        public void ShowOverview_ReturnsFromSelection()
        {
            var selector = new SpectatorSelector();
            selector.SetAlive(new[] { 1, 2 });
            selector.Next();
            selector.ShowOverview();
            Assert.That(selector.IsOverview, Is.True);
        }
    }
}
