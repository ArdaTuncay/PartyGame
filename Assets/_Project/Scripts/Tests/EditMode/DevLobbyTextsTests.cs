using System.Linq;
using Kaos.UI;
using NUnit.Framework;
using UnityEditor.Localization;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Geliştirici menüsünün koddaki her çeviri anahtarının UI tablosunda gerçekten var olduğunu denetler.
    /// </summary>
    public sealed class DevLobbyTextsTests
    {
        [Test]
        public void AllKeys_ExistInUITable()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(DevLobbyTexts.Table);
            Assert.That(collection, Is.Not.Null, "UI tablosu yok");

            var missing = DevLobbyTexts.All.Where(key => collection.SharedData.GetEntry(key) == null).ToList();

            Assert.That(missing, Is.Empty, "Tabloda olmayan anahtarlar: " + string.Join(", ", missing));
        }
    }
}
