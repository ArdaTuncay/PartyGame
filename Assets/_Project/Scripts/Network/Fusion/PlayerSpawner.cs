using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Host'ta her oyuncu için bir karakter doğurur, oyuncu çıkınca kaldırır.
    /// Oyun sahnesi yüklenirken doğurmaz (yoksa karakter eski sahneyle birlikte silinir); yükleme bitince eksikleri doğurur.
    /// Maç sırasında çıkan oyuncunun karakteri kalır ve bot devralır (karar a); lobide çıkanın karakteri kaldırılır.
    /// </summary>
    public sealed class PlayerSpawner : MonoBehaviour
    {
        [SerializeField] private ConnectionManager connection;
        [SerializeField] private NetworkPrefabRef playerPrefab;

        [Header("F01 Adım 9 denemesi (karar sonrası kaldırılacak)")]
        [Tooltip("İşaretliyse oyuncular Simple KCC karakteriyle doğar; değilse CharacterController karakteriyle.")]
        [SerializeField] private bool useKccPrefab;
        [SerializeField] private NetworkPrefabRef kccPlayerPrefab;

        [Tooltip("Oyun sahnesi yüklenince host'un doğurduğu fizik kutusu (NetworkRigidbody denemesi).")]
        [SerializeField] private NetworkPrefabRef cratePrefab;

        [SerializeField] private Vector3[] cratePoints =
        {
            new Vector3(0f, 1f, 3f),
            new Vector3(-3f, 1f, 0f),
            new Vector3(3f, 1f, 0f),
            new Vector3(0f, 2.5f, 3f),
        };

        [Tooltip("Doğma noktaları (oyuncu sırasına göre). Faz 4'te mini oyun sahnesindeki noktalar kullanılacak.")]
        [SerializeField] private Vector3[] spawnPoints =
        {
            new Vector3(-2f, 1f, -2f),
            new Vector3(2f, 1f, -2f),
            new Vector3(-2f, 1f, 2f),
            new Vector3(2f, 1f, 2f),
        };

        [Header("Maç (F04)")]
        [Tooltip("Oturum başında bir kez doğan maç yöneticisi (sahneler arasında kalır).")]
        [SerializeField] private NetworkPrefabRef matchManagerPrefab;

        private readonly Dictionary<PlayerRef, NetworkObject> _characters = new Dictionary<PlayerRef, NetworkObject>();
        private SpawnPoints _scenePoints;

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
            LocalPlayers.ExtraJoined += OnExtraJoined;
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
            LocalPlayers.ExtraJoined -= OnExtraJoined;
        }

        /// <summary>Yerel oyun (F18): ek oyuncu lobide katıldı; karakteri hemen doğar.</summary>
        private void OnExtraJoined(int playerId)
        {
            NetworkRunner runner = connection.Runner;
            if (runner != null && runner.IsServer && !runner.IsSceneManagerBusy && !InMinigame)
            {
                SpawnLocalExtras(runner);
            }
        }

        /// <summary>
        /// Yerel ek oyuncuların (kimlik 2-4) karakterleri: girdi sahibi yok, girdiyi host cihazdan okur. Mini oyunda yalnızca bu turun
        /// oyuncuları; zaten karakteri olan tekrar doğmaz.
        /// </summary>
        private void SpawnLocalExtras(NetworkRunner runner)
        {
            if (OnBoard)
            {
                return;
            }

            foreach (int id in LocalPlayers.PlayerIds)
            {
                if (id < 2 || (InMinigame && !IsParticipant(id)) || HasCharacter(id))
                {
                    continue;
                }

                SpawnCharacter(runner, PlayerRef.None, id, SlotOf(id, id - 1));
            }
        }

        private static bool HasCharacter(int playerId)
        {
            foreach (Spike.PlayerCharacterKcc body in FindObjectsByType<Spike.PlayerCharacterKcc>(FindObjectsSortMode.None))
            {
                if (body.PlayerId == playerId && body.Object != null && body.Object.IsValid)
                {
                    return true;
                }
            }

            return false;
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

            // Maç yöneticisi oturum başına bir kez doğar ve sahneler arasında kalır.
            // Antrenmanda maç yöneticisi doğmaz: lobi ve maç ekranları çıkmasın (F17.1).
            if (matchManagerPrefab.IsValid && Match.MatchManager.Instance == null && !TrainingSession.Active)
            {
                runner.Spawn(matchManagerPrefab);
            }

            _scenePoints = FindFirstObjectByType<SpawnPoints>();
            foreach (PlayerRef player in runner.ActivePlayers)
            {
                Spawn(runner, player);
            }

            SpawnBots(runner);
            SpawnLocalExtras(runner);

            // Deneme kutuları yalnızca kendi doğma noktası olmayan merkez sahnede (Sandbox).
            if (cratePrefab.IsValid && _scenePoints == null)
            {
                foreach (Vector3 point in cratePoints)
                {
                    runner.Spawn(cratePrefab, point, Quaternion.identity);
                }
            }
        }

        private void Spawn(NetworkRunner runner, PlayerRef player)
        {
            if (_characters.TryGetValue(player, out NetworkObject existing) && existing != null)
            {
                return;
            }

            // F19.2: geri dönen oyuncu eski maç kimliğiyle doğar.
            int id = Match.MatchManager.Instance != null ? Match.MatchManager.Instance.MatchIdOf(player.PlayerId) : player.PlayerId;
            if (OnBoard)
            {
                return;
            }

            if (InMinigame && !IsParticipant(id))
            {
                return; // Bu turda oynamıyor (ör. düelloya kalmadı ya da maç sırasında katıldı).
            }

            NetworkObject character = SpawnCharacter(runner, player, id, SlotOf(id, PlayerSlot.Of(player, MaxSlots)));
            runner.SetPlayerObject(player, character);
            _characters[player] = character;
        }

        /// <summary>
        /// Mini oyun sahnesinde, bu turda bot oynatılan herkes için karakter doğar: botlar ve maç sırasında çıkan oyuncular.
        /// Girdi sahipleri yoktur; host'ta mini oyunun bot beyni oynatır.
        /// </summary>
        private void SpawnBots(NetworkRunner runner)
        {
            if (!InMinigame)
            {
                return;
            }

            Match.MatchManager match = Match.MatchManager.Instance;
            var connected = new HashSet<int>();
            foreach (PlayerRef player in runner.ActivePlayers)
            {
                connected.Add(match.MatchIdOf(player.PlayerId));
            }

            foreach (int id in match.Participants)
            {
                // Bağlı oyuncunun karakteri zaten kendi girdisiyle doğar (bot onu yalnızca yönetir; ikinci karakter doğmaz).
                if (match.IsBotControlled(id) && !connected.Contains(id))
                {
                    SpawnCharacter(runner, PlayerRef.None, id, SlotOf(id, 0));
                }
            }
        }

        private NetworkObject SpawnCharacter(NetworkRunner runner, PlayerRef inputAuthority, int playerId, int slot)
        {
            Vector3 position;
            Quaternion rotation = Quaternion.identity;
            if (_scenePoints != null && _scenePoints.Count > 0)
            {
                Transform point = _scenePoints.Get(slot);
                position = point.position;
                rotation = Quaternion.Euler(0f, point.eulerAngles.y, 0f);
            }
            else
            {
                position = spawnPoints[slot % spawnPoints.Length];
            }

            NetworkPrefabRef prefab = useKccPrefab && kccPlayerPrefab.IsValid ? kccPlayerPrefab : playerPrefab;
            return runner.Spawn(prefab, position, rotation, inputAuthority, (r, obj) =>
            {
                if (obj.TryGetComponent(out Spike.PlayerCharacterKcc kcc))
                {
                    kcc.InitIdentity(playerId, slot);
                }
            });
        }

        private const int MaxSlots = 4;

        /// <summary>Mini oyun sahnesinde miyiz (sahnede doğma noktaları var ve maç sürüyor)?</summary>
        /// <summary>Kaos Turnuvası masa sahnesi: ağ karakteri doğmaz (masada modeller masa verisine göre yürür).</summary>
        private static bool OnBoard => Match.MatchManager.Instance != null &&
                                       Match.MatchManager.Instance.State == Kaos.Match.MatchState.Board;

        private bool InMinigame => _scenePoints != null && Match.MatchManager.Instance != null &&
                                   Match.MatchManager.Instance.State != Kaos.Match.MatchState.Lobby;

        private static bool IsParticipant(int playerId)
        {
            Match.MatchManager match = Match.MatchManager.Instance;
            return match != null && System.Linq.Enumerable.Contains(match.Participants, playerId);
        }

        private static int SlotOf(int playerId, int fallback)
        {
            Match.MatchManager match = Match.MatchManager.Instance;
            int slot = match != null ? match.SlotOf(playerId) : -1;
            return slot >= 0 ? slot : fallback;
        }

        private void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (!_characters.TryGetValue(player, out NetworkObject character))
            {
                return;
            }

            _characters.Remove(player);
            if (!runner.IsServer || character == null)
            {
                return;
            }

            if (InMinigame && IsParticipant(player.PlayerId))
            {
                // Bot devralır: girdi sahibi kalmaz, karakter host'ta bot beyninden okur (PlayerCharacterKcc).
                character.RemoveInputAuthority();
                return;
            }

            runner.Despawn(character);
        }

        private void OnDisconnected(ShutdownReason reason)
        {
            _characters.Clear();
        }
    }
}
