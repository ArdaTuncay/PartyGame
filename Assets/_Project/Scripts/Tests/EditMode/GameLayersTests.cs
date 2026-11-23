using Kaos.Core;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Koddaki katman adlarının proje ayarlarında gerçekten tanımlı olduğunu denetler.
    /// </summary>
    public sealed class GameLayersTests
    {
        [TestCase(GameLayers.Ground)]
        [TestCase(GameLayers.Player)]
        [TestCase(GameLayers.Grabbable)]
        public void Layer_IsDefinedInProjectSettings(string layerName)
        {
            Assert.That(LayerMask.NameToLayer(layerName), Is.GreaterThanOrEqualTo(0),
                $"'{layerName}' katmanı Tags and Layers'ta yok");
        }
    }
}
