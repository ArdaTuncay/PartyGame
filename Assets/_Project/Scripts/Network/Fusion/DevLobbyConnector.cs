using System;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Geliştirici menüsünü (DevLobbyMenu) bağlantı yöneticisine bağlar.
    /// Menü ağ bilmez, bağlantı yöneticisi arayüz bilmez; aradaki köprü budur (Faz 9'da gerçek menüyle değişecek).
    /// Menü sahnesiyle birlikte yaşar; bağlantı yöneticisi ise sahneler arasında yaşadığı için ConnectionManager.Instance ile bulunur.
    /// </summary>
    public sealed class DevLobbyConnector : MonoBehaviour
    {
        [SerializeField] private DevLobbyMenu menu;

        private ConnectionManager _connection;

        private void OnEnable()
        {
            _connection = ConnectionManager.Instance;
            if (menu == null || _connection == null)
            {
                Debug.LogError("DevLobbyConnector: menü ya da bağlantı yöneticisi bulunamadı.", this);
                enabled = false;
                return;
            }

            menu.HostRequested += OnHostRequested;
            menu.JoinRequested += OnJoinRequested;
            _connection.Disconnected += OnDisconnected;
        }

        private void OnDisable()
        {
            if (menu != null)
            {
                menu.HostRequested -= OnHostRequested;
                menu.JoinRequested -= OnJoinRequested;
            }

            if (_connection != null)
            {
                _connection.Disconnected -= OnDisconnected;
            }
        }

        private void Start()
        {
            // Oyundan bağlantı koptuğu için menüye dönüldüyse nedenini göster (ör. "Oda sahibi ayrıldı").
            string pending = _connection != null ? _connection.TakePendingMessage() : null;
            if (pending != null)
            {
                menu.ShowError(pending);
            }
        }

        private async void OnHostRequested()
        {
            try
            {
                Show(await _connection.HostAsync());
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                ShowError(DevLobbyTexts.ErrorNoConnection);
            }
        }

        private async void OnJoinRequested(string code)
        {
            try
            {
                Show(await _connection.JoinAsync(code));
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                ShowError(DevLobbyTexts.ErrorNoConnection);
            }
        }

        private void Show(ConnectionResult result)
        {
            // Başarılıysa oyun sahnesi açılır ve bu menü kapanmış olabilir.
            if (menu == null)
            {
                return;
            }

            if (result.Ok)
            {
                menu.ShowRoomCode(result.RoomCode);
            }
            else
            {
                menu.ShowError(ConnectionMessages.ForStartFailure(result.Reason));
            }
        }

        private void ShowError(string key)
        {
            if (menu != null)
            {
                menu.ShowError(key);
            }
        }

        private void OnDisconnected(Fusion.ShutdownReason reason)
        {
            if (menu == null)
            {
                return;
            }

            string key = ConnectionMessages.ForDisconnect(reason);
            if (key == null)
            {
                menu.ShowIdle();
            }
            else
            {
                menu.ShowError(key);
            }
        }
    }
}
