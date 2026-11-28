using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// İzleyici kamerası (temel, F05 Adım 3): elenen oyuncunun kamerası ayakta kalan karakterlerin ortasını izler.
    /// Sahnede tek bir Cinemachine Target Group tutar; üyeleri her yarım saniyede canlı karakterlerle günceller.
    /// Sahne değişince grup da sahneyle birlikte silinir.
    /// </summary>
    [RequireComponent(typeof(CinemachineTargetGroup))]
    public sealed class SpectatorTargetGroup : MonoBehaviour
    {
        private const float RefreshSeconds = 0.5f;

        private CinemachineTargetGroup _group;
        private LocalPlayerCamera _excluded;
        private float _nextRefresh;

        /// <summary>Kamerayı izleyici grubuna bağlar (grup yoksa kurar). Elenen karakter gruba alınmaz.</summary>
        public static void Follow(CinemachineCamera camera, LocalPlayerCamera eliminated)
        {
            SpectatorTargetGroup spectator = FindFirstObjectByType<SpectatorTargetGroup>();
            if (spectator == null)
            {
                spectator = new GameObject("SpectatorTargetGroup").AddComponent<SpectatorTargetGroup>();
            }

            spectator._excluded = eliminated;
            spectator.Refresh();
            camera.Target.TrackingTarget = spectator.transform;
        }

        private void Awake()
        {
            _group = GetComponent<CinemachineTargetGroup>();
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= _nextRefresh)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            var alive = new List<Transform>();
            foreach (LocalPlayerCamera character in FindObjectsByType<LocalPlayerCamera>(FindObjectsSortMode.None))
            {
                if (character != _excluded && character.Object != null && character.Object.IsValid)
                {
                    alive.Add(character.CameraTarget);
                }
            }

            // Kimse kalmadıysa grup son konumunda durur (kamera kıpırdamaz).
            if (alive.Count == 0)
            {
                return;
            }

            _group.Targets.Clear();
            foreach (Transform target in alive)
            {
                _group.Targets.Add(new CinemachineTargetGroup.Target { Object = target, Weight = 1f, Radius = 1f });
            }
        }
    }
}
