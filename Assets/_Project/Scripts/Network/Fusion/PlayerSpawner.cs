using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Host'ta her oyuncu için bir karakter doğurur, oyuncu çıkınca kaldırır.
    /// Oyun sahnesi yüklenirken doğurmaz (yoksa karakter eski sahneyle birlikte silinir); yükleme bitince eksikleri doğurur.
    /// Faz 8'de çıkan oyuncunun karakterini bot devralacak; şimdilik karakter kaldırılır.
    /// </summary>
    public sealed class PlayerSpawner : MonoBehaviour
    {
        [SerializeField] private ConnectionManager connection;
        [SerializeField] private NetworkPrefabRef playerPrefab;

        [Tooltip("Doğma noktaları (oyuncu sırasına göre). Faz 4'te mini oyun sahnesindeki noktalar kullanılacak.")]
        [SerializeField] private Vector3[] spawnPoints =
        {
            new Vector3(-2f, 1f, -2f),
            new Vector3(2f, 1f, -2f),
            new Vector3(-2f, 1f, 2f),
            new Vector3(2f, 1f, 2f),
        };

        private readonly Dictionary<PlayerRef, NetworkObject> _characters = new Dictionary<PlayerRef, NetworkObject>();

        private void OnEnable()
        {
            if (connection == null || !playerPrefab.IsValid)
            {
                Debug.LogError("PlayerSpawner: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
                return;
            }

            connection.PlayerJoined += OnPlayerJoined;
            connection.PlayerLeft += OnPlayerLeft;
            connection.SceneLoadDone += SpawnMissing;
            connection.Disconnected += OnDisconnected;
        }

        private void OnDisable()
        {
            if (connection == null)
            {
                return;
            }

            connection.PlayerJoined -= OnPlayerJoined;
            connection.PlayerLeft -= OnPlayerLeft;
            connection.SceneLoadDone -= SpawnMissing;
            connection.Disconnected -= OnDisconnected;
        }

        private void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (runner.IsServer && !runner.IsSceneManagerBusy)
            {
                Spawn(runner, player);
            }
        }

        private void SpawnMissing(NetworkRunner runner)
        {
            if (!runner.IsServer)
            {
                return;
            }

            foreach (PlayerRef player in runner.ActivePlayers)
            {
                Spawn(runner, player);
            }
        }

        private void Spawn(NetworkRunner runner, PlayerRef player)
        {
            if (_characters.TryGetValue(player, out NetworkObject existing) && existing != null)
            {
                return;
            }

            Vector3 position = spawnPoints[Mathf.Abs(player.AsIndex) % spawnPoints.Length];
            NetworkObject character = runner.Spawn(playerPrefab, position, Quaternion.identity, player);
            runner.SetPlayerObject(player, character);
            _characters[player] = character;
        }

        private void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (!_characters.TryGetValue(player, out NetworkObject character))
            {
                return;
            }

            _characters.Remove(player);
            if (runner.IsServer && character != null)
            {
                runner.Despawn(character);
            }
        }

        private void OnDisconnected(ShutdownReason reason)
        {
            _characters.Clear();
        }
    }
}
