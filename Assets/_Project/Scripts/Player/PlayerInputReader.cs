using Kaos.Settings;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kaos.Player
{
    /// <summary>
    /// Bir oyuncunun cihazından (klavye/fare ya da gamepad) girdiyi okuyup InputFrame üretir.
    /// Her oyuncu nesnesinde ayrı bir PlayerInput bulunur; PlayerInput her oyuncuya kendi girdi kopyasını
    /// ve kendi cihazlarını verir. Ortak/global girdi kullanılmaz (ileride aynı ekranda yerel oyun için).
    /// </summary>
    [RequireComponent(typeof(PlayerInput))]
    public sealed class PlayerInputReader : MonoBehaviour, ICharacterInputSource, IBoardButtons
    {
        [Tooltip("Hareket yönünün göreceği kamera. Boş bırakılırsa sahnedeki ana kamera (MainCamera) kullanılır.")]
        [SerializeField] private Transform cameraTransform;

        private InputAction _move;
        private InputAction _jump;
        private InputAction _grab;
        private InputAction _spectatePrevious;
        private InputAction _spectateNext;
        private InputAction _spectateOverview;
        private ButtonLatch _jumpLatch;
        private ButtonLatch _grabLatch;

        private void OnEnable()
        {
            // PlayerInput.actions okunduğu anda bu oyuncuya ait kopya hazırlanır; o kopyanın eylemleri alınır.
            InputActionAsset actions = GetComponent<PlayerInput>().actions;
            ApplyBindingOverrides(actions);
            ControlGlyphs.Register(actions); // Tanıtım ekranındaki kontrol adları bu tuş atamalarından okunur.
            GameSettings.Changed += OnSettingsChanged;

            InputActionMap map = actions
                .FindActionMap(InputActionNames.GameplayMap, throwIfNotFound: true);

            _move = map.FindAction(InputActionNames.Move, throwIfNotFound: true);
            _jump = map.FindAction(InputActionNames.Jump, throwIfNotFound: true);
            _grab = map.FindAction(InputActionNames.Grab, throwIfNotFound: true);
            _spectatePrevious = map.FindAction(InputActionNames.SpectatePrevious, throwIfNotFound: true);
            _spectateNext = map.FindAction(InputActionNames.SpectateNext, throwIfNotFound: true);
            _spectateOverview = map.FindAction(InputActionNames.SpectateOverview, throwIfNotFound: true);
            _emoteWave = map.FindAction(InputActionNames.EmoteWave, throwIfNotFound: false);
            _emoteCheer = map.FindAction(InputActionNames.EmoteCheer, throwIfNotFound: false);
        }

        /// <summary>İzleyici modu: bu karede "önceki oyuncu" basıldı mı.</summary>
        public bool SpectatePreviousPressed => _spectatePrevious != null && _spectatePrevious.WasPressedThisFrame();

        /// <summary>İzleyici modu: bu karede "sonraki oyuncu" basıldı mı.</summary>
        public bool SpectateNextPressed => _spectateNext != null && _spectateNext.WasPressedThisFrame();

        /// <summary>İzleyici modu: bu karede "ortak görünüm" basıldı mı.</summary>
        private UnityEngine.InputSystem.InputAction _emoteWave;
        private UnityEngine.InputSystem.InputAction _emoteCheer;

        /// <summary>Selam emote tuşu basılı mı (1 / D-pad sol).</summary>
        public bool EmoteWaveHeld => _emoteWave != null && _emoteWave.IsPressed();

        /// <summary>Sevinç emote tuşu basılı mı (2 / D-pad aşağı).</summary>
        public bool EmoteCheerHeld => _emoteCheer != null && _emoteCheer.IsPressed();

        public bool SpectateOverviewPressed => _spectateOverview != null && _spectateOverview.WasPressedThisFrame();

        /// <summary>Masa ekranı: Zıpla bu karede basıldı mı (karakter girdisinin mandalını tüketmez).</summary>
        public bool JumpPressedThisFrame => _jump != null && _jump.WasPressedThisFrame();

        /// <summary>Masa ekranı: Tut bu karede basıldı mı.</summary>
        public bool GrabPressedThisFrame => _grab != null && _grab.WasPressedThisFrame();

        public Vector2 RawMoveValue => _move != null ? _move.ReadValue<Vector2>() : Vector2.zero;

        private void OnDisable()
        {
            GameSettings.Changed -= OnSettingsChanged;
        }

        private void OnSettingsChanged() => ApplyBindingOverrides(GetComponent<PlayerInput>().actions);

        /// <summary>Ayar dosyasındaki tuş atamalarını bu oyuncunun girdi kopyasına uygular (boşsa varsayılan tuşlar).</summary>
        private static void ApplyBindingOverrides(InputActionAsset actions)
        {
            actions.RemoveAllBindingOverrides();
            string json = GameSettings.Current.bindingOverrides;
            if (!string.IsNullOrEmpty(json))
            {
                actions.LoadBindingOverridesFromJson(json);
            }
        }

        private void Update()
        {
            if (_jump.WasPressedThisFrame()) _jumpLatch.RegisterPress();
            if (_grab.WasPressedThisFrame()) _grabLatch.RegisterPress();
        }

        /// <summary>
        /// Şu ana kadarki girdiyi okur. Simülasyon adımı başına bir kez çağrılır
        /// (Fusion gelince ağ girdisi toplanırken).
        /// </summary>
        public InputFrame ReadFrame()
        {
            InputFrame frame = InputFrameBuilder.Build(
                _move.ReadValue<Vector2>(),
                CameraYaw(),
                _jumpLatch.Consume(_jump.IsPressed()),
                _grabLatch.Consume(_grab.IsPressed()));
            frame.EmoteWaveHeld = EmoteWaveHeld;
            frame.EmoteCheerHeld = EmoteCheerHeld;
            frame.EmoteRequest = Kaos.UI.EmoteWheel.ConsumeRequest(); // Çark ya da 3-6 tuşları (yalnızca bu oyuncunun klavyesi).
            return frame;
        }

        private float CameraYaw()
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            return cameraTransform != null ? cameraTransform.eulerAngles.y : 0f;
        }
    }
}
