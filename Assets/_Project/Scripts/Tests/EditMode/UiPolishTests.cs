using Kaos.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Arayüz cilası (F11.7): sahne geçişi kararması, krediler dosyası.</summary>
    public sealed class UiPolishTests
    {
        [Test]
        public void SceneFade_StartsDark_EndsClear()
        {
            Assert.That(SceneFader.AlphaAt(0f), Is.EqualTo(1f));
            Assert.That(SceneFader.AlphaAt(0.2f), Is.InRange(0.01f, 0.99f));
            Assert.That(SceneFader.AlphaAt(5f), Is.EqualTo(0f));
            Assert.That(SceneFader.AlphaAt(0.1f), Is.GreaterThan(SceneFader.AlphaAt(0.3f)));
        }

        [Test]
        public void Credits_ListEveryThirdPartySource()
        {
            var credits = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Resources/Credits.txt");
            Assert.That(credits, Is.Not.Null);
            foreach (string name in new[] { "Kay Lousberg", "Kenney", "Cleyton Kauffman", "MintoDog", "TAD", "Zane Little", "TinyWorlds", "Nunito" })
            {
                Assert.That(credits.text, Does.Contain(name), name);
            }
        }
    }
}
