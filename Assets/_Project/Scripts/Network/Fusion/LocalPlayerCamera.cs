using Fusion;
using Unity.Cinemachine;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Bu bilgisayardaki oyuncunun karakteri doğunca sahnedeki takip kamerasını ona bağlar.
    /// Diğer oyuncuların karakterleri kamerayı değiştirmez. Mini oyunda kendi karakterin elenince kamera
    /// ayakta kalanları izler (SpectatorTargetGroup; tam izleyici modu Faz 9'da).
    /// </summary>
    public sealed class LocalPlayerCamera : NetworkBehaviour
    {
        [Tooltip("Kameranın bakacağı nokta (boşsa karakterin kökü). Gövde ortası daha iyi kadraj verir.")]
        [SerializeField] private Transform cameraTarget;

        private CinemachineCamera _camera;

        /// <summary>Kameranın bu karakterde bakacağı nokta (izleyici grubu da bunu kullanır).</summary>
        public Transform CameraTarget => cameraTarget != null ? cameraTarget : transform;

        public override void Spawned()
        {
            // Her karakterin başına oyuncu adı etiketi (kendi karakterimiz dahil).
            if (GetComponent<PlayerNameTag>() == null)
            {
                gameObject.AddComponent<PlayerNameTag>();
            }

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

            // Ekran sarsıntısı (F11.3) bu kameraya bir kez eklenir.
            if (_camera.GetComponent<ScreenShakeExtension>() == null)
            {
                _camera.gameObject.AddComponent<ScreenShakeExtension>();
            }

            _camera.Target.TrackingTarget = CameraTarget;
            // Doğduğu yere atla; uzaktan süzülerek gelmesin.
            _camera.PreviousStateIsValid = false;

            // Yerel oyunda (F18) herkes aynı ekranı paylaşır: kamera tek karakteri değil bütün karakterleri birden kadrajlar.
            if (LocalSession.Active)
            {
                SpectatorTargetGroup.Follow(_camera, null);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_camera != null && _camera.Target.TrackingTarget != null &&
                _camera.Target.TrackingTarget.IsChildOf(transform))
            {
                _camera.Target.TrackingTarget = null;

                // Mini oyunda elendik (oturum sürüyor): kalanları izle.
                Match.MatchManager match = Match.MatchManager.Instance;
                if (runner != null && runner.IsRunning && match != null && match.State == Kaos.Match.MatchState.Playing)
                {
                    SpectatorTargetGroup.Follow(_camera, this);
                }
            }
        }
    }
}
