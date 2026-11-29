using Kaos.UI;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Duraklatma menüsünün durum geçişleri (F09 Adım 10).</summary>
    public sealed class PauseMenuFlowTests
    {
        [Test]
        public void Back_OpensMenu_ThenClosesIt()
        {
            var flow = new PauseMenuFlow();
            flow.Back();
            Assert.That(flow.State, Is.EqualTo(PauseState.Pause));
            flow.Back();
            Assert.That(flow.State, Is.EqualTo(PauseState.Closed));
        }

        [Test]
        public void AskLeave_FromMenu_Back_ReturnsToMenu()
        {
            var flow = new PauseMenuFlow();
            flow.Back();
            flow.AskLeave();
            Assert.That(flow.State, Is.EqualTo(PauseState.ConfirmLeave));
            flow.Back();
            Assert.That(flow.State, Is.EqualTo(PauseState.Pause));
        }

        [Test]
        public void AskLeave_FromGame_Decline_ClosesEverything()
        {
            var flow = new PauseMenuFlow();
            flow.AskLeave(); // "Ayrıl" düğmesi menüyü atlar.
            Assert.That(flow.State, Is.EqualTo(PauseState.ConfirmLeave));
            flow.DeclineLeave();
            Assert.That(flow.State, Is.EqualTo(PauseState.Closed));
        }

        [Test]
        public void ConfirmLeave_ClosesMenu()
        {
            var flow = new PauseMenuFlow();
            flow.AskLeave();
            flow.ConfirmLeave();
            Assert.That(flow.IsOpen, Is.False);
        }

        [Test]
        public void Changed_FiresOnlyOnRealChanges()
        {
            var flow = new PauseMenuFlow();
            int count = 0;
            flow.Changed += () => count++;
            flow.Resume(); // Zaten kapalı.
            flow.Back();
            flow.AskLeave();
            flow.AskLeave(); // Zaten onayda.
            Assert.That(count, Is.EqualTo(2));
        }
    }
}
