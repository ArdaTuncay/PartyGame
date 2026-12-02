using UnityEngine;
using UnityEngine.InputSystem;

namespace Kaos.Player
{
    /// <summary>
    /// Tek bir cihazdan (gamepad ya da klavye) doğrudan girdi okur (F18 yerel oyun). Yerel oyunda her oyuncunun kendi cihazı vardır;
    /// bu yüzden bir oyuncunun gamepad'i başkasının karakterini oynatmaz (PlayerInput'un "tüm cihazlar" davranışı burada yoktur).
    /// Gamepad: sol çubuk (ya da yön tuşları) hareket, A (alt düğme) zıpla, X (sol düğme) tut. Klavye: WASD ya da oklar, Space, E.
    /// Not: Tuş atama ayarı yalnızca ana oyuncunun klavye/gamepad girdisini etkiler; yerel oyunda varsayılan düzen kullanılır.
    /// Basışlar sahnede her karede mandallanır (Tick(Time.deltaTime)); ağ adımı karelerden seyrek olduğu için kısa basış kaçmaz.
    /// </summary>
    public sealed class LocalDeviceInput : ICharacterInputSource, IBoardButtons
    {
        private readonly InputDevice _device;
        private ButtonLatch _jumpLatch;
        private ButtonLatch _grabLatch;

        public LocalDeviceInput(InputDevice device)
        {
            _device = device ?? throw new System.ArgumentNullException(nameof(device));
        }

        public InputDevice Device => _device;

        bool IBoardButtons.JumpPressedThisFrame => JumpPressedThisFrame();
        bool IBoardButtons.GrabPressedThisFrame => GrabPressedThisFrame();
        Vector2 IBoardButtons.RawMoveValue => RawMove();

        /// <summary>Cihazın adı (ekranda "Gamepad" / "Klavye" ayrımı için).</summary>
        public bool IsKeyboard => _device is Keyboard;

        /// <summary>Her karede çağrılır: kısa basışları mandallar.</summary>
        public void Tick()
        {
            if (JumpPressedThisFrame())
            {
                _jumpLatch.RegisterPress();
            }

            if (GrabPressedThisFrame())
            {
                _grabLatch.RegisterPress();
            }
        }

        public InputFrame ReadFrame()
        {
            return InputFrameBuilder.Build(RawMove(), CameraYaw(), _jumpLatch.Consume(JumpHeld()), _grabLatch.Consume(GrabHeld()));
        }

        /// <summary>Bu cihazda "katıl" tuşuna bu karede basıldı mı (gamepad: A, klavye: Space)?</summary>
        public static bool JoinPressed(InputDevice device)
        {
            switch (device)
            {
                case Gamepad pad:
                    return pad.buttonSouth.wasPressedThisFrame;
                case Keyboard keyboard:
                    return keyboard.spaceKey.wasPressedThisFrame;
                default:
                    return false;
            }
        }

        /// <summary>Bu cihazda "başlat" tuşuna bu karede basıldı mı (gamepad: Start, klavye: Enter)? Katılma tuşundan ayrıdır:
        /// A / Space arayüzün "onayla" tuşu da olduğu için katılırken "Hazırım"a basılmış olmasın.</summary>
        public static bool StartPressed(InputDevice device)
        {
            switch (device)
            {
                case Gamepad pad:
                    return pad.startButton.wasPressedThisFrame;
                case Keyboard keyboard:
                    return keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
                default:
                    return false;
            }
        }

        private Vector2 RawMove()
        {
            switch (_device)
            {
                case Gamepad pad:
                    Vector2 stick = pad.leftStick.ReadValue();
                    return stick.sqrMagnitude > 0.0001f ? stick : pad.dpad.ReadValue();
                case Keyboard keyboard:
                    float x = (Down(keyboard.dKey) || Down(keyboard.rightArrowKey) ? 1f : 0f) - (Down(keyboard.aKey) || Down(keyboard.leftArrowKey) ? 1f : 0f);
                    float y = (Down(keyboard.wKey) || Down(keyboard.upArrowKey) ? 1f : 0f) - (Down(keyboard.sKey) || Down(keyboard.downArrowKey) ? 1f : 0f);
                    return new Vector2(x, y);
                default:
                    return Vector2.zero;
            }
        }

        private bool JumpHeld() => _device is Gamepad pad ? pad.buttonSouth.isPressed : _device is Keyboard k && k.spaceKey.isPressed;

        private bool GrabHeld() => _device is Gamepad pad ? pad.buttonWest.isPressed : _device is Keyboard k && k.eKey.isPressed;

        private bool JumpPressedThisFrame() => _device is Gamepad pad ? pad.buttonSouth.wasPressedThisFrame : _device is Keyboard k && k.spaceKey.wasPressedThisFrame;

        private bool GrabPressedThisFrame() => _device is Gamepad pad ? pad.buttonWest.wasPressedThisFrame : _device is Keyboard k && k.eKey.wasPressedThisFrame;

        private static bool Down(UnityEngine.InputSystem.Controls.KeyControl key) => key.isPressed;

        private static float CameraYaw()
        {
            Camera camera = Camera.main;
            return camera != null ? camera.transform.eulerAngles.y : 0f;
        }
    }
}
