using System;
using System.Threading.Tasks;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Ana menüyü (MainMenu) bağlantı yöneticisine bağlar (F09.3). Menü ağ bilmez, bağlantı yöneticisi arayüz bilmez;
    /// aradaki köprü budur. Menü sahnesiyle birlikte yaşar; bağlantı yöneticisi sahneler arasında yaşadığı için
    /// ConnectionManager.Instance ile bulunur.
    /// </summary>
    public sealed class MainMenuConnector : MonoBehaviour
    {
        [SerializeField] private MainMenu menu;

        private ConnectionManager _connection;

        private void OnEnable()
        {
            _connection = ConnectionManager.Instance;
            if (menu == null || _connection == null)
            {
                Debug.LogError("MainMenuConnector: menü ya da bağlantı yöneticisi bulunamadı.", this);
                enabled = false;
                return;
            }

            menu.HostRequested += OnHostRequested;
            menu.JoinRequested += OnJoinRequested;
            menu.SoloRequested += OnSoloRequested;
            menu.TrainingRequested += OnTrainingRequested;
            menu.LocalRequested += OnLocalRequested;
            menu.QuickRequested += OnQuickRequested;
            menu.RejoinRequested += OnRejoinRequested;
            _connection.Disconnected += OnDisconnected;
        }

        private void OnDisable()
        {
            if (menu != null)
            {
                menu.HostRequested -= OnHostRequested;
                menu.JoinRequested -= OnJoinRequested;
                menu.SoloRequested -= OnSoloRequested;
                menu.TrainingRequested -= OnTrainingRequested;
                menu.LocalRequested -= OnLocalRequested;
                menu.QuickRequested -= OnQuickRequested;
                menu.RejoinRequested -= OnRejoinRequested;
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

        private void OnHostRequested() => Run(_connection.HostAsync());

        private void OnJoinRequested(string code) => Run(_connection.JoinAsync(code));

        private void OnRejoinRequested() => Run(_connection.RejoinAsync());

        private void OnSoloRequested() => Run(_connection.StartSingleAsync());

        private void OnTrainingRequested() => Run(_connection.StartTrainingAsync());

        private void OnLocalRequested() => Run(_connection.StartLocalAsync());

        private void OnQuickRequested() => Run(_connection.QuickPlayAsync());

        private async void Run(Task<ConnectionResult> connect)
        {
            try
            {
                ConnectionResult result = await connect;
                // Başarılıysa oyun sahnesi açılır ve bu menü kapanmış olabilir.
                if (!result.Ok && menu != null)
                {
                    menu.ShowError(ConnectionMessages.ForStartFailure(result.Reason));
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                if (menu != null)
                {
                    menu.ShowError(DevLobbyTexts.ErrorNoConnection);
                }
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
