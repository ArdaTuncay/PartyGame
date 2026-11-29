using System.Collections.Generic;
using Kaos.Match;
using Kaos.Player;
using Kaos.UI;
using Unity.Cinemachine;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// İzleyici modu (F09 Adım 8): oyuncu elenince kamera varsayılan olarak ayakta kalanların ortasını izler
    /// (ortak görünüm); Sağ/Sol (LB/RB) ile tek bir oyuncuya geçilir, Yukarı ortak görünüme döner.
    /// Sahnede tek bir Cinemachine Target Group tutar; üyeleri her yarım saniyede canlı karakterlerle günceller.
    /// Sahne değişince bu nesne de sahneyle birlikte silinir. Seçim mantığı SpectatorSelector'dadır.
    /// </summary>
    [RequireComponent(typeof(CinemachineTargetGroup))]
    public sealed class SpectatorTargetGroup : MonoBehaviour
    {
        private const float RefreshSeconds = 0.5f;

        private readonly SpectatorSelector _selector = new SpectatorSelector();
        private readonly Dictionary<int, Transform> _targetsById = new Dictionary<int, Transform>();

        private CinemachineTargetGroup _group;
        private CinemachineCamera _camera;
        private PlayerInputReader _input;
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

            spectator._camera = camera;
            spectator._excluded = eliminated;
            spectator._selector.ShowOverview();
            spectator.Refresh();
            spectator.ApplyView();
        }

        private void Awake()
        {
            _group = GetComponent<CinemachineTargetGroup>();
        }

        private void OnDestroy()
        {
            SpectatorView.Clear();
        }

        private void Update()
        {
            if (_camera == null)
            {
                return;
            }

            if (_input == null)
            {
                _input = FindFirstObjectByType<PlayerInputReader>();
            }

            if (_input == null)
            {
                return;
            }

            bool changed = false;
            if (_input.SpectateNextPressed)
            {
                _selector.Next();
                changed = true;
            }
            else if (_input.SpectatePreviousPressed)
            {
                _selector.Previous();
                changed = true;
            }
            else if (_input.SpectateOverviewPressed)
            {
                _selector.ShowOverview();
                changed = true;
            }

            if (changed)
            {
                ApplyView();
            }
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
            _targetsById.Clear();
            var alive = new List<Transform>();
            foreach (LocalPlayerCamera character in FindObjectsByType<LocalPlayerCamera>(FindObjectsSortMode.None))
            {
                if (character == _excluded || character.Object == null || !character.Object.IsValid)
                {
                    continue;
                }

                alive.Add(character.CameraTarget);
                int id = MatchPlayerIdOf(character);
                if (id != 0)
                {
                    _targetsById[id] = character.CameraTarget;
                }
            }

            bool wasOverview = _selector.IsOverview;
            int before = _selector.Selected;
            _selector.SetAlive(_targetsById.Keys);

            // Kimse kalmadıysa grup son konumunda durur (kamera kıpırdamaz).
            if (alive.Count > 0)
            {
                _group.Targets.Clear();
                foreach (Transform target in alive)
                {
                    _group.Targets.Add(new CinemachineTargetGroup.Target { Object = target, Weight = 1f, Radius = 1f });
                }
            }

            // İzlenen oyuncu elendiyse seçici ortak görünüme düşmüştür: kamerayı da güncelle.
            if (!wasOverview && _selector.Selected != before)
            {
                ApplyView();
            }
        }

        /// <summary>Seçime göre kamerayı tek oyuncuya ya da ortak gruba bağlar ve arayüze bildirir.</summary>
        private void ApplyView()
        {
            if (_camera == null)
            {
                return;
            }

            if (!_selector.IsOverview && _targetsById.TryGetValue(_selector.Selected, out Transform target))
            {
                _camera.Target.TrackingTarget = target;
            }
            else
            {
                _camera.Target.TrackingTarget = transform;
            }

            SpectatorView.Set(true, _selector.Selected);
        }

        /// <summary>Karakterin maçtaki oyuncu kimliği (bot da olabilir); bulunamazsa 0.</summary>
        private static int MatchPlayerIdOf(LocalPlayerCamera character)
        {
            var kcc = character.GetComponent<Spike.PlayerCharacterKcc>();
            return kcc != null ? kcc.PlayerId : 0;
        }
    }
}
