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
    public sealed class PlayerInputReader : MonoBehaviour, ICharacterInputSource
    {
        [Tooltip("Hareket yönünün göreceği kamera. Boş bırakılırsa sahnedeki ana kamera (MainCamera) kullanılır.")]
        [SerializeField] private Transform cameraTransform;

        private InputAction _move;
        private InputAction _jump;
        private InputAction _grab;
        private ButtonLatch _jumpLatch;
        private ButtonLatch _grabLatch;

        private void OnEnable()
        {
            // PlayerInput.actions okunduğu anda bu oyuncuya ait kopya hazırlanır; o kopyanın eylemleri alınır.
            InputActionMap map = GetComponent<PlayerInput>().actions
                .FindActionMap(InputActionNames.GameplayMap, throwIfNotFound: true);

            _move = map.FindAction(InputActionNames.Move, throwIfNotFound: true);
            _jump = map.FindAction(InputActionNames.Jump, throwIfNotFound: true);
            _grab = map.FindAction(InputActionNames.Grab, throwIfNotFound: true);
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
            return InputFrameBuilder.Build(
                _move.ReadValue<Vector2>(),
                CameraYaw(),
                _jumpLatch.Consume(_jump.IsPressed()),
                _grabLatch.Consume(_grab.IsPressed()));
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
