using System;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Geliştirici menüsünü (DevLobbyMenu) bağlantı yöneticisine bağlar.
    /// Menü ağ bilmez, bağlantı yöneticisi arayüz bilmez; aradaki köprü budur (Faz 9'da gerçek menüyle değişecek).
    /// </summary>
    public sealed class DevLobbyConnector : MonoBehaviour
    {
        [SerializeField] private DevLobbyMenu menu;
        [SerializeField] private ConnectionManager connection;

        private void OnEnable()
        {
            if (menu == null || connection == null)
            {
                Debug.LogError("DevLobbyConnector: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
                return;
            }

            menu.HostRequested += OnHostRequested;
            menu.JoinRequested += OnJoinRequested;
            connection.Disconnected += OnDisconnected;
        }

        private void OnDisable()
        {
            if (menu != null)
            {
                menu.HostRequested -= OnHostRequested;
                menu.JoinRequested -= OnJoinRequested;
            }

            if (connection != null)
            {
                connection.Disconnected -= OnDisconnected;
            }
        }

        private async void OnHostRequested()
        {
            try
            {
                Show(await connection.HostAsync());
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                menu.ShowError(DevLobbyTexts.ErrorNoConnection);
            }
        }

        private async void OnJoinRequested(string code)
        {
            try
            {
                Show(await connection.JoinAsync(code));
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                menu.ShowError(DevLobbyTexts.ErrorNoConnection);
            }
        }

        private void Show(ConnectionResult result)
        {
            if (result.Ok)
            {
                menu.ShowRoomCode(result.RoomCode);
            }
            else
            {
                menu.ShowError(ConnectionMessages.ForStartFailure(result.Reason));
            }
        }

        private void OnDisconnected(Fusion.ShutdownReason reason)
        {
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
