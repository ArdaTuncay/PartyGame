using System.Collections.Generic;
using Kaos.UI;
using NUnit.Framework;

namespace Kaos.Tests.EditMode
{
    /// <summary>Ekran yığını kurallarını denetler (F09.1).</summary>
    public sealed class ScreenStackTests
    {
        private sealed class Screen { }

        private readonly Screen _menu = new Screen(), _join = new Screen(), _settings = new Screen();

        [Test]
        public void Push_ShowsNewTop_BackReturnsToPrevious()
        {
            var stack = new ScreenStack<Screen>();
            var changes = new List<(Screen, Screen)>();
            stack.TopChanged += (a, b) => changes.Add((a, b));

            stack.Reset(_menu);
            stack.Push(_join);
            Assert.That(stack.Top, Is.SameAs(_join));

            Assert.That(stack.Back(), Is.True);
            Assert.That(stack.Top, Is.SameAs(_menu));
            Assert.That(changes, Is.EqualTo(new[] { ((Screen)null, _menu), (_menu, _join), (_join, _menu) }));
        }

        [Test]
        public void Back_OnRoot_DoesNothing()
        {
            var stack = new ScreenStack<Screen>();
            stack.Reset(_menu);
            Assert.That(stack.Back(), Is.False);
            Assert.That(stack.Top, Is.SameAs(_menu));
        }

        [Test]
        public void Push_ScreenAlreadyInStack_ClosesScreensAboveIt()
        {
            var stack = new ScreenStack<Screen>();
            stack.Reset(_menu);
            stack.Push(_join);
            stack.Push(_settings);

            stack.Push(_join);
            Assert.That(stack.Count, Is.EqualTo(2));
            Assert.That(stack.Top, Is.SameAs(_join));
        }

        [Test]
        public void Reset_Null_ClosesAll()
        {
            var stack = new ScreenStack<Screen>();
            stack.Reset(_menu);
            stack.Push(_join);
            stack.Reset(null);
            Assert.That(stack.Count, Is.Zero);
            Assert.That(stack.Top, Is.Null);
        }
    }
}
