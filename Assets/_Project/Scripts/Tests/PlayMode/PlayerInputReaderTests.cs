using System.Collections;
using System.Collections.Generic;
using Kaos.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Kaos.Tests.PlayMode
{
    /// <summary>
    /// PlayerInputReader'ın gerçek PlayerInput bileşeniyle ve sanal cihazlarla çalıştığını,
    /// özellikle her oyuncunun yalnızca kendi cihazını okuduğunu denetler (girdi oyuncu başına).
    /// </summary>
    public sealed class PlayerInputReaderTests : InputTestFixture
    {
        private const string ControlsPath = "Assets/_Project/ScriptableObjects/Input/KaosControls.inputactions";
        private const float Tolerance = 1e-3f;

        private readonly List<Object> _created = new List<Object>();
        private GameObject _template;

        public override void Setup()
        {
            base.Setup();
            _template = CreatePlayerTemplate();
        }

        public override void TearDown()
        {
            // Sanal cihazlar kaldırılmadan önce, oluşturulma sırasının tersine ve hemen silinir
            // (önce oyuncular, sonra şablon, en son girdi kopyası).
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator KeyboardPlayer_PressingW_MovesForward()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            PlayerInputReader reader = SpawnPlayer("Keyboard&Mouse", keyboard, mouse);
            yield return null;

            Press(keyboard.wKey);
            yield return null;

            InputFrame frame = reader.ReadFrame();
            Assert.That(frame.Move.x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(frame.Move.y, Is.EqualTo(1f).Within(Tolerance));
        }

        [UnityTest]
        public IEnumerator KeyboardPlayer_SpaceAndE_SetJumpAndGrab()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            PlayerInputReader reader = SpawnPlayer("Keyboard&Mouse", keyboard, mouse);
            yield return null;

            Press(keyboard.spaceKey);
            Press(keyboard.eKey);
            yield return null;

            InputFrame frame = reader.ReadFrame();
            Assert.That(frame.JumpHeld, Is.True, "Space -> Jump");
            Assert.That(frame.GrabHeld, Is.True, "E -> Grab");
        }

        [UnityTest]
        public IEnumerator GamepadPlayer_StickAndButtons_AreRead()
        {
            var gamepad = InputSystem.AddDevice<Gamepad>();
            PlayerInputReader reader = SpawnPlayer("Gamepad", gamepad);
            yield return null;

            Set(gamepad.leftStick, new Vector2(1f, 0f));
            Press(gamepad.buttonSouth);
            Press(gamepad.buttonWest);
            yield return null;

            InputFrame frame = reader.ReadFrame();
            Assert.That(frame.Move.x, Is.EqualTo(1f).Within(Tolerance), "sol analog sağa");
            Assert.That(frame.JumpHeld, Is.True, "A / Çarpı -> Jump");
            Assert.That(frame.GrabHeld, Is.True, "X / Kare -> Grab");
        }

        [UnityTest]
        public IEnumerator TwoPlayers_EachReadsOnlyTheirOwnDevice()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            PlayerInputReader keyboardPlayer = SpawnPlayer("Keyboard&Mouse", keyboard, mouse);
            PlayerInputReader gamepadPlayer = SpawnPlayer("Gamepad", gamepad);
            yield return null;

            Press(keyboard.wKey);
            Press(keyboard.spaceKey);
            yield return null;

            InputFrame keyboardFrame = keyboardPlayer.ReadFrame();
            InputFrame gamepadFrame = gamepadPlayer.ReadFrame();
            Assert.That(keyboardFrame.Move.y, Is.EqualTo(1f).Within(Tolerance), "klavye oyuncusu W'yi görür");
            Assert.That(keyboardFrame.JumpHeld, Is.True);
            Assert.That(gamepadFrame.Move.magnitude, Is.EqualTo(0f).Within(Tolerance), "gamepad oyuncusu klavyeyi görmez");
            Assert.That(gamepadFrame.JumpHeld, Is.False, "gamepad oyuncusu Space'i görmez");

            Set(gamepad.leftStick, new Vector2(1f, 0f));
            yield return null;

            Assert.That(gamepadPlayer.ReadFrame().Move.x, Is.EqualTo(1f).Within(Tolerance), "gamepad oyuncusu çubuğu görür");
            Assert.That(keyboardPlayer.ReadFrame().Move.x, Is.EqualTo(0f).Within(Tolerance), "klavye oyuncusu çubuğu görmez");
        }

        private PlayerInputReader SpawnPlayer(string controlScheme, params InputDevice[] devices)
        {
            PlayerInput player = PlayerInput.Instantiate(_template, controlScheme: controlScheme, pairWithDevices: devices);
            _created.Add(player.gameObject);
            return player.GetComponent<PlayerInputReader>();
        }

        private GameObject CreatePlayerTemplate()
        {
            InputActionAsset controls = null;
#if UNITY_EDITOR
            controls = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
#endif
            Assert.That(controls, Is.Not.Null, "KaosControls bulunamadı: " + ControlsPath);

            // Proje dosyasının kendisi değil, bir kopyası kullanılır; test, asset'in çalışma durumunu değiştirmesin.
            InputActionAsset copy = Object.Instantiate(controls);
            _created.Add(copy);

            var template = new GameObject("PlayerTemplate");
            template.SetActive(false);
            var playerInput = template.AddComponent<PlayerInput>();
            playerInput.actions = copy;
            playerInput.defaultActionMap = InputActionNames.GameplayMap;
            playerInput.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;
            template.AddComponent<PlayerInputReader>();
            _created.Add(template);
            return template;
        }
    }
}
