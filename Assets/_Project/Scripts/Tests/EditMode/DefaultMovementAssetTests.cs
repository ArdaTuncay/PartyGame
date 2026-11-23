using Kaos.Player;
using NUnit.Framework;
using UnityEditor;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// Oyunun kullandığı hareket ayar dosyasının yerinde olduğunu ve değerlerinin oynanabilir aralıkta kaldığını
    /// denetler (yanlışlıkla sıfırlanan bir sayı karakteri durdurabilir).
    /// </summary>
    public sealed class DefaultMovementAssetTests
    {
        private const string AssetPath = "Assets/_Project/ScriptableObjects/Player/DefaultMovement.asset";

        [Test]
        public void DefaultMovement_ExistsWithPlayableValues()
        {
            var settings = AssetDatabase.LoadAssetAtPath<CharacterMovementSettings>(AssetPath);

            Assert.That(settings, Is.Not.Null, "Ayar dosyası bulunamadı: " + AssetPath);
            Assert.That(settings.MaxSpeed, Is.GreaterThan(0f), "maxSpeed");
            Assert.That(settings.Acceleration, Is.GreaterThan(0f), "acceleration");
            Assert.That(settings.Deceleration, Is.GreaterThan(0f), "deceleration");
            Assert.That(settings.AirControl, Is.InRange(0f, 1f), "airControl");
            Assert.That(settings.TurnSpeed, Is.GreaterThan(0f), "turnSpeed");
        }
    }
}
