using System;
using System.Text;
using Kaos.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace Kaos.Player
{
    /// <summary>Oyuncunun en son kullandığı girdi cihazı türü (kontrol simgeleri buna göre yazılır).</summary>
    public enum DeviceKind
    {
        Keyboard = 0,
        Xbox = 1,
        PlayStation = 2,
    }

    /// <summary>
    /// Cihaza göre kontrol adları (F17.2): tanıtım ekranındaki "Hareket: {0}. Zıpla: {1}. Tut: {2}" yer tutucuları için.
    /// Oyuncu klavyede ise gerçek tuşlar (tuş atamasına uyar), gamepadde ise düğme adları (Xbox: A/X, PlayStation: Çarpı/Kare) yazılır.
    /// Son kullanılan cihaz kendiliğinden izlenir. Girdi eylemlerini en az bir PlayerInputReader kaydeder.
    /// </summary>
    public static class ControlGlyphs
    {
        private static InputActionAsset _actions;

        /// <summary>En son kullanılan cihaz türü (gamepad bağlı değilse hep klavye).</summary>
        public static DeviceKind Kind { get; private set; } = DeviceKind.Keyboard;

        public static string Move => Describe(InputActionNames.Move);

        public static string Jump => Describe(InputActionNames.Jump);

        public static string Grab => Describe(InputActionNames.Grab);

        /// <summary>Bir oyuncunun girdi eylemleri hazır olunca (PlayerInputReader) çağrılır.</summary>
        public static void Register(InputActionAsset actions) => _actions = actions;

        /// <summary>Girdi cihazını inceler; her karede çağrılır (Tracker).</summary>
        public static void Poll()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null && pad.wasUpdatedThisFrame && PadActive(pad))
            {
                Kind = pad is DualShockGamepad ? DeviceKind.PlayStation : DeviceKind.Xbox;
            }
            else if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                Kind = DeviceKind.Keyboard;
            }
        }

        private static bool PadActive(Gamepad pad)
        {
            // Tetik/çubuk gürültüsü cihazı değiştirmesin: bir düğmeye basılmış ya da çubuk belirgin oynamış olmalı.
            return pad.buttonSouth.isPressed || pad.buttonWest.isPressed || pad.buttonEast.isPressed || pad.buttonNorth.isPressed ||
                   pad.leftStick.ReadValue().sqrMagnitude > 0.25f || pad.startButton.isPressed;
        }

        private static string Describe(string actionName)
        {
            if (Kind == DeviceKind.Keyboard)
            {
                return KeyboardName(actionName);
            }

            return GamepadName(actionName, Kind == DeviceKind.PlayStation);
        }

        // ---------------- Klavye ----------------

        private static string KeyboardName(string actionName)
        {
            InputAction action = _actions != null ? _actions.FindAction(actionName) : null;
            if (action == null)
            {
                return DefaultKeyboard(actionName);
            }

            if (actionName == InputActionNames.Move)
            {
                // Yukarı/sol/aşağı/sağ tuşları: hepsi tek harfse "WASD", değilse "W/A/S/D" gibi.
                var parts = new StringBuilder();
                bool allSingle = true;
                var names = new string[4];
                int found = 0;
                foreach (string part in new[] { "up", "left", "down", "right" })
                {
                    int index = FindCompositePart(action, part, "Keyboard");
                    if (index < 0)
                    {
                        return DefaultKeyboard(actionName);
                    }

                    string display = action.GetBindingDisplayString(index);
                    names[found++] = display;
                    allSingle &= display.Length == 1;
                }

                if (allSingle)
                {
                    return string.Concat(names);
                }

                return string.Join("/", names);
            }

            int bindingIndex = FindButton(action, "Keyboard");
            return bindingIndex >= 0 ? action.GetBindingDisplayString(bindingIndex) : DefaultKeyboard(actionName);
        }

        private static string DefaultKeyboard(string actionName)
        {
            switch (actionName)
            {
                case InputActionNames.Move: return "WASD";
                case InputActionNames.Jump: return "Space";
                default: return "E";
            }
        }

        // ---------------- Gamepad ----------------

        private static string GamepadName(string actionName, bool playStation)
        {
            if (actionName == InputActionNames.Move)
            {
                return UiText.Get(GlyphTexts.LeftStick);
            }

            InputAction action = _actions != null ? _actions.FindAction(actionName) : null;
            int index = action != null ? FindButton(action, "Gamepad") : -1;
            string path = index >= 0 ? action.bindings[index].effectivePath : null;
            if (path == null)
            {
                path = actionName == InputActionNames.Jump ? "<Gamepad>/buttonSouth" : "<Gamepad>/buttonWest";
            }

            return ButtonName(path, playStation);
        }

        /// <summary>Gamepad düğme yolunun (ör. "&lt;Gamepad&gt;/buttonSouth") cihaza uygun adı.</summary>
        public static string ButtonName(string path, bool playStation)
        {
            string control = path.Substring(path.LastIndexOf('/') + 1);
            switch (control)
            {
                case "buttonSouth": return playStation ? UiText.Get(GlyphTexts.Cross) : "A";
                case "buttonWest": return playStation ? UiText.Get(GlyphTexts.Square) : "X";
                case "buttonEast": return playStation ? UiText.Get(GlyphTexts.Circle) : "B";
                case "buttonNorth": return playStation ? UiText.Get(GlyphTexts.Triangle) : "Y";
                case "leftShoulder": return playStation ? "L1" : "LB";
                case "rightShoulder": return playStation ? "R1" : "RB";
                case "leftTrigger": return playStation ? "L2" : "LT";
                case "rightTrigger": return playStation ? "R2" : "RT";
                default: return control;
            }
        }

        // ---------------- Eylem içi arama ----------------

        private static int FindCompositePart(InputAction action, string part, string group)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding b = action.bindings[i];
                if (b.isPartOfComposite && string.Equals(b.name, part, StringComparison.Ordinal) && b.groups != null && b.groups.Contains(group))
                {
                    return i;
                }
            }

            return -1;
        }

        private static int FindButton(InputAction action, string group)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding b = action.bindings[i];
                if (!b.isComposite && !b.isPartOfComposite && b.groups != null && b.groups.Contains(group) && b.effectivePath.Length > 0)
                {
                    return i;
                }
            }

            return -1;
        }
    }

    /// <summary>Kontrol simgelerinin çeviri anahtarları (UI tablosu).</summary>
    public static class GlyphTexts
    {
        public const string LeftStick = "glyph.left_stick";
        public const string Cross = "glyph.cross";
        public const string Square = "glyph.square";
        public const string Circle = "glyph.circle";
        public const string Triangle = "glyph.triangle";

        public static readonly string[] All = { LeftStick, Cross, Square, Circle, Triangle };
    }

    /// <summary>Son kullanılan girdi cihazını her karede izleyen kalıcı nesne (kendiliğinden kurulur).</summary>
    public sealed class ControlGlyphTracker : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            var go = new GameObject("ControlGlyphTracker") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<ControlGlyphTracker>();
        }

        private void Update() => ControlGlyphs.Poll();
    }
}
