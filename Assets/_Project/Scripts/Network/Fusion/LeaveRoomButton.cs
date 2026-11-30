using System;
using Kaos.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Kaos.Network
{
    /// <summary>
    /// Oyun sahnesindeki "Ayrıl" düğmesi: odadan çıkar. Menüye dönüşü ConnectionManager yapar (bağlantı kapanınca).
    /// Host ayrılırsa oda herkes için kapanır (MVP kararı). Düğme önce onay sorar (PauseMenu); onay gelince çıkılır.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class LeaveRoomButton : MonoBehaviour
    {
        private Button _button;
        private PauseMenu _pause;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _pause = GetComponentInParent<PauseMenu>(true);
        }

        private void OnEnable()
        {
            if (_pause != null)
            {
                // Çıkış önce duraklatma menüsünün onayından geçer.
                _pause.IsHost = IsHost;
                _pause.LeaveConfirmed += OnLeaveConfirmed;
                _button.onClick.AddListener(_pause.AskLeave);
            }
            else
            {
                _button.onClick.AddListener(OnLeaveConfirmed); // Menü yoksa eski davranış: doğrudan çık.
            }
        }

        private void OnDisable()
        {
            if (_pause != null)
            {
                _pause.LeaveConfirmed -= OnLeaveConfirmed;
                _button.onClick.RemoveListener(_pause.AskLeave);
            }
            else
            {
                _button.onClick.RemoveListener(OnLeaveConfirmed);
            }
        }

        private static bool IsHost()
        {
            ConnectionManager connection = ConnectionManager.Instance;
            return connection != null && connection.Runner != null && connection.Runner.IsServer;
        }

        private async void OnLeaveConfirmed()
        {
            ConnectionManager connection = ConnectionManager.Instance;
            if (connection == null || !connection.IsConnected)
            {
                return;
            }

            // Çift tıklamada ikinci kez kapatmaya çalışmasın.
            _button.interactable = false;
            try
            {
                await connection.LeaveAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                if (_button != null)
                {
                    _button.interactable = true;
                }
            }
        }
    }
}
