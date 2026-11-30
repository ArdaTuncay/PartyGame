using System.Linq;
using Kaos.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace Kaos.Tests.EditMode
{
    /// <summary>
    /// KaosControls girdi dosyasının vizyon Bölüm 6'daki tuş tablosuna uyduğunu denetler.
    /// </summary>
    public sealed class KaosControlsTests
    {
        private const string AssetPath = "Assets/_Project/ScriptableObjects/Input/KaosControls.inputactions";

        private InputActionAsset _asset;

        [SetUp]
        public void LoadAsset()
        {
            _asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
            Assert.That(_asset, Is.Not.Null, "KaosControls bulunamadı: " + AssetPath);
        }

        [Test]
        public void GameplayMap_HasMoveJumpGrab_WithExpectedTypes()
        {
            var map = _asset.FindActionMap(InputActionNames.GameplayMap, throwIfNotFound: true);

            var move = map.FindAction(InputActionNames.Move, throwIfNotFound: true);
            Assert.That(move.type, Is.EqualTo(InputActionType.Value));
            Assert.That(move.expectedControlType, Is.EqualTo("Vector2"));

            Assert.That(map.FindAction(InputActionNames.Jump, true).type, Is.EqualTo(InputActionType.Button));
            Assert.That(map.FindAction(InputActionNames.Grab, true).type, Is.EqualTo(InputActionType.Button));
        }

        // Vizyon Bölüm 6: Hareket WASD / sol analog, Zıpla Space / A, Tut-Fırlat E veya sol tık / X.
        [TestCase(InputActionNames.Move, "<Keyboard>/w")]
        [TestCase(InputActionNames.Move, "<Keyboard>/a")]
        [TestCase(InputActionNames.Move, "<Keyboard>/s")]
        [TestCase(InputActionNames.Move, "<Keyboard>/d")]
        [TestCase(InputActionNames.Move, "<Gamepad>/leftStick")]
        [TestCase(InputActionNames.Jump, "<Keyboard>/space")]
        [TestCase(InputActionNames.Jump, "<Gamepad>/buttonSouth")]
        [TestCase(InputActionNames.Grab, "<Keyboard>/e")]
        [TestCase(InputActionNames.Grab, "<Mouse>/leftButton")]
        [TestCase(InputActionNames.Grab, "<Gamepad>/buttonWest")]
        [TestCase(InputActionNames.SpectatePrevious, "<Keyboard>/leftArrow")]
        [TestCase(InputActionNames.SpectatePrevious, "<Gamepad>/leftShoulder")]
        [TestCase(InputActionNames.SpectateNext, "<Keyboard>/rightArrow")]
        [TestCase(InputActionNames.SpectateNext, "<Gamepad>/rightShoulder")]
        [TestCase(InputActionNames.SpectateOverview, "<Keyboard>/upArrow")]
        [TestCase(InputActionNames.SpectateOverview, "<Gamepad>/dpad/up")]
        public void GameplayAction_HasVisionBinding(string actionName, string bindingPath)
        {
            var action = _asset.FindActionMap(InputActionNames.GameplayMap, true).FindAction(actionName, true);

            Assert.That(action.bindings.Any(b => b.path == bindingPath), Is.True,
                $"{actionName} eyleminde {bindingPath} bağı yok");
        }

        [Test]
        public void Asset_HasKeyboardMouseAndGamepadSchemes()
        {
            Assert.That(_asset.FindControlSchemeIndex("Keyboard&Mouse"), Is.GreaterThanOrEqualTo(0));
            Assert.That(_asset.FindControlSchemeIndex("Gamepad"), Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void UIMap_HasNavigationActions()
        {
            var ui = _asset.FindActionMap(InputActionNames.UIMap, throwIfNotFound: true);

            Assert.That(ui.FindAction("Navigate"), Is.Not.Null);
            Assert.That(ui.FindAction("Submit"), Is.Not.Null);
            Assert.That(ui.FindAction("Cancel"), Is.Not.Null);
        }

        // CLAUDE.md: girdi oyuncu başına kurulur; projede tek, ortak (project-wide) bir girdi dosyası olmamalı.
        [Test]
        public void Project_HasNoProjectWideActions()
        {
            Assert.That(InputSystem.actions, Is.Null);
        }
    }
}
