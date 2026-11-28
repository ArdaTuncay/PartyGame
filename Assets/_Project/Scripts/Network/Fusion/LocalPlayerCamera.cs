using Fusion;
using Unity.Cinemachine;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Bu bilgisayardaki oyuncunun karakteri doğunca sahnedeki takip kamerasını ona bağlar.
    /// Diğer oyuncuların karakterleri kamerayı değiştirmez. Faz 4/5'te mini oyunlarda Target Group (herkesi gösteren kamera) gelecek.
    /// </summary>
    public sealed class LocalPlayerCamera : NetworkBehaviour
    {
        [Tooltip("Kameranın bakacağı nokta (boşsa karakterin kökü). Gövde ortası daha iyi kadraj verir.")]
        [SerializeField] private Transform cameraTarget;

        private CinemachineCamera _camera;

        public override void Spawned()
        {
            if (!HasInputAuthority)
            {
                return;
            }

            _camera = FindFirstObjectByType<CinemachineCamera>();
            if (_camera == null)
            {
                Debug.LogWarning("LocalPlayerCamera: sahnede CinemachineCamera yok; kamera karakteri takip etmeyecek.", this);
                return;
            }

            _camera.Target.TrackingTarget = cameraTarget != null ? cameraTarget : transform;
            // Doğduğu yere atla; uzaktan süzülerek gelmesin.
            _camera.PreviousStateIsValid = false;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_camera != null && _camera.Target.TrackingTarget != null &&
                _camera.Target.TrackingTarget.IsChildOf(transform))
            {
                _camera.Target.TrackingTarget = null;
            }
        }
    }
}
