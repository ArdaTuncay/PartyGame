using System;
using UnityEngine;
using UnityEngine.UI;

namespace Kaos.Network
{
    /// <summary>
    /// Oyun sahnesindeki "Ayrıl" düğmesi: odadan çıkar. Menüye dönüşü ConnectionManager yapar (bağlantı kapanınca).
    /// Host ayrılırsa oda herkes için kapanır (MVP kararı). Faz 9'da duraklatma menüsüne taşınacak.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class LeaveRoomButton : MonoBehaviour
    {
        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnClicked);
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnClicked);
        }

        private async void OnClicked()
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
