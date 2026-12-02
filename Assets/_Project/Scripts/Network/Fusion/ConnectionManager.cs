using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kaos.Network
{
    /// <summary>
    /// Oda kurma / kodla katılma / ayrılma (Faz 1, Host Mode).
    /// Her bağlantı denemesi için yeni bir NetworkRunner oluşturur (Fusion'da runner kapandıktan sonra yeniden kullanılmaz).
    /// Arayüzden bağımsızdır: sonucu dönüş değeri ve olaylarla bildirir.
    /// </summary>
    [DefaultExecutionOrder(-1000)] // Instance, menü köprüsü ondan önce aransın diye erkenden kurulur.
    public sealed class ConnectionManager : MonoBehaviour, INetworkRunnerCallbacks
    {
        /// <summary>Odadaki en fazla oyuncu (vizyon: 2-4 kişilik parti oyunu).</summary>
        public const int MaxPlayers = 4;

        // Aynı kod başka bir odada kullanılıyorsa yeni kodla tekrar dener.
        private const int HostAttempts = 3;

        [Tooltip("Oda kurulunca (ve tek başına modda) açılacak oyun sahnesinin Build Settings sırası. Katılan oyuncu bu sahneyi host'tan alır.")]
        [SerializeField] private int gameplaySceneBuildIndex = 1;

        [Tooltip("Bağlantı kapanınca dönülecek menü sahnesinin Build Settings sırası.")]
        [SerializeField] private int menuSceneBuildIndex = 0;

        private readonly System.Random _random = new System.Random();
        private bool _starting;
        private bool _kicked;

        /// <summary>
        /// Sahneler arasında yaşayan tek bağlantı yöneticisi. Menü sahnesi yeniden açılınca oradaki kopya kendini siler.
        /// </summary>
        public static ConnectionManager Instance { get; private set; }

        /// <summary>
        /// Bağlantı koptuğu için menüye dönüldüyse menüde gösterilecek mesajın çeviri anahtarı. Menü okuyunca TakePendingMessage ile temizler.
        /// </summary>
        public string PendingMessageKey { get; private set; }

        /// <summary>Ağ sahnesi yüklendi (host burada eksik karakterleri doğurur).</summary>
        public event Action<NetworkRunner> SceneLoadDone;

        /// <summary>Çalışan runner; bağlı değilken null.</summary>
        public NetworkRunner Runner { get; private set; }

        /// <summary>Bağlı olunan odanın 6 haneli kodu; bağlı değilken null.</summary>
        public string RoomCodeValue { get; private set; }

        /// <summary>Oyun sürerken bağlantı kapandı (host ayrıldı, internet koptu ya da biz ayrıldık).</summary>
        public event Action<ShutdownReason> Disconnected;

        /// <summary>Bir oyuncu odaya girdi (yalnızca bilgi; karakteri doğurmak PlayerSpawner'ın işi).</summary>
        public event Action<NetworkRunner, PlayerRef> PlayerJoined;

        /// <summary>Bir oyuncu odadan çıktı.</summary>
        public event Action<NetworkRunner, PlayerRef> PlayerLeft;

        /// <summary>Fusion girdi istiyor: girdiyi toplayan sınıf buna abone olur.</summary>
        public event Action<NetworkRunner, NetworkInput> InputRequested;

        public bool IsConnected => Runner != null && Runner.IsRunning;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Bekleyen menü mesajını verir ve temizler; yoksa null.</summary>
        public string TakePendingMessage()
        {
            string key = PendingMessageKey;
            PendingMessageKey = null;
            return key;
        }

        /// <summary>Yeni bir oda kurar; başarılıysa oda kodunu döndürür.</summary>
        public async Task<ConnectionResult> HostAsync()
        {
            ShutdownReason lastReason = ShutdownReason.Error;
            for (int attempt = 0; attempt < HostAttempts; attempt++)
            {
                string code = RoomCode.Generate(_random);
                StartGameResult result = await StartAsync(GameMode.Host, code);
                if (result.Ok)
                {
                    return ConnectionResult.Success(code);
                }

                lastReason = result.ShutdownReason;
                if (lastReason != ShutdownReason.GameIdAlreadyExists)
                {
                    break;
                }
            }

            return ConnectionResult.Failure(lastReason);
        }

        /// <summary>Var olan bir odaya kodla katılır. Kod RoomCode.TryNormalize ile denetlenmiş olmalı.</summary>
        public async Task<ConnectionResult> JoinAsync(string code)
        {
            StartGameResult result = await StartAsync(GameMode.Client, code);
            return result.Ok ? ConnectionResult.Success(code) : ConnectionResult.Failure(result.ShutdownReason);
        }

        /// <summary>Tek başına (ağsız) çalıştırma: hareket ve kurallar ağ koduyla aynı yoldan test edilir.</summary>
        public async Task<ConnectionResult> StartSingleAsync()
        {
            TrainingSession.Active = false;
            StartGameResult result = await StartAsync(GameMode.Single, "single");
            return result.Ok ? ConnectionResult.Success(null) : ConnectionResult.Failure(result.ShutdownReason);
        }

        /// <summary>
        /// Hızlı oyun (F19.1): açık (herkese görünür) bir oda varsa ona katılır, yoksa yeni bir açık oda kurar (botlarla başlanabilir).
        /// Oda koduyla kurulan arkadaş odaları görünmez olduğu için buraya düşmez.
        /// </summary>
        public async Task<ConnectionResult> QuickPlayAsync()
        {
            StartGameResult result = await StartAsync(GameMode.AutoHostOrClient, null);
            return result.Ok ? ConnectionResult.Success(null) : ConnectionResult.Failure(result.ShutdownReason);
        }

        /// <summary>Oda sahibi bizi odadan çıkardı: bağlantı kapanınca menüde "çıkarıldın" mesajı gösterilir (MatchManager çağırır).</summary>
        public void MarkKicked() => _kicked = true;

        /// <summary>Yerel oyun (F18): aynı bilgisayarda 2-4 oyuncu; lobide cihazlar "katıl" tuşuyla koltuğa oturur.</summary>
        public async Task<ConnectionResult> StartLocalAsync()
        {
            StartGameResult result = await StartAsync(GameMode.Single, "single", -1, training: false, local: true);
            return result.Ok ? ConnectionResult.Success(null) : ConnectionResult.Failure(result.ShutdownReason);
        }

        /// <summary>Antrenman (F17.1): tek başına, maçsız; antrenman sahnesinde başlar.</summary>
        public async Task<ConnectionResult> StartTrainingAsync()
        {
            int sceneIndex = SceneUtility.GetBuildIndexByScenePath(TrainingSession.ScenePath);
            if (sceneIndex < 0)
            {
                Debug.LogError("[Ağ] Antrenman sahnesi Build listesinde yok: " + TrainingSession.ScenePath, this);
                return ConnectionResult.Failure(ShutdownReason.Error);
            }

            StartGameResult result = await StartAsync(GameMode.Single, "single", sceneIndex, training: true);
            if (!result.Ok)
            {
                TrainingSession.Active = false;
            }

            return result.Ok ? ConnectionResult.Success(null) : ConnectionResult.Failure(result.ShutdownReason);
        }

        /// <summary>
        /// Bağlantısı kopan oyuncu aynı maça geri döner (F19.2): son oturuma aynı cihaz kimliğiyle yeniden bağlanır.
        /// Host onu tanırsa eski kimliğine, puanına ve karakterine kavuşur.
        /// </summary>
        public async Task<ConnectionResult> RejoinAsync()
        {
            if (!DeviceIdentity.TryGetRejoin(out string session, out string region))
            {
                return ConnectionResult.Failure(ShutdownReason.GameNotFound);
            }

            StartGameResult result = await StartAsync(GameMode.Client, session, region: region);
            return result.Ok ? ConnectionResult.Success(RoomCodeValue) : ConnectionResult.Failure(result.ShutdownReason);
        }

        /// <summary>Odadan ayrılır. Host ayrılırsa oda herkes için kapanır (MVP kararı).</summary>
        public async Task LeaveAsync()
        {
            DeviceIdentity.ForgetSession(); // Kendi isteğimizle ayrıldık: "Maça geri dön" çıkmasın.
            if (Runner != null)
            {
                await Runner.Shutdown(true, ShutdownReason.Ok);
            }
        }

        private async Task<StartGameResult> StartAsync(GameMode mode, string sessionName, int sceneBuildIndex = -1, bool training = false, bool local = false,
            string region = null)
        {
            if (sceneBuildIndex < 0)
            {
                sceneBuildIndex = gameplaySceneBuildIndex;
            }

            if (Runner != null)
            {
                await LeaveAsync();
            }

            LocalSession.Active = local;
            TrainingSession.Active = training; // Önceki oturumun kapanışı bunu sıfırlamış olabilir; yeni oturumun türü burada kesinleşir.
            var runnerObject = new GameObject($"NetworkRunner ({mode})");
            DontDestroyOnLoad(runnerObject);
            NetworkRunner runner = runnerObject.AddComponent<NetworkRunner>();
            NetworkSceneManagerDefault sceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>();

            // Fizik adımını Fusion'ın ağ adımına bağlar; ağdaki fizik nesneleri (NetworkRigidbody) bunu gerektirir.
            var physics = runnerObject.AddComponent<Fusion.Addons.Physics.RunnerSimulatePhysics>();
            physics.Update3DPhysicsScene = true;
            runner.ProvideInput = true;
            runner.AddCallbacks(this);
            Runner = runner;

            var args = new StartGameArgs
            {
                GameMode = mode,
                SessionName = sessionName,
                PlayerCount = MaxPlayers,
                SceneManager = sceneManager,
                // Katılan oyuncu yanlış kod yazdıysa yeni oda açılmasın, "oda bulunamadı" desin.
                // Hızlı oyunda oda bulunamazsa kurulur; kodla katılan yanlış kod yazdıysa yeni oda açılmaz.
                EnableClientSessionCreation = mode == GameMode.AutoHostOrClient,
                ConnectionToken = mode == GameMode.Single ? null : DeviceIdentity.Token, // F19.2: geri dönen cihaz tanınsın.
            };

            // Kodlu arkadaş odaları listede görünmez (hızlı oyun oraya düşmesin); hızlı oyun odaları görünür.
            if (mode == GameMode.Host)
            {
                args.IsVisible = false;
            }
            else if (mode == GameMode.AutoHostOrClient)
            {
                args.IsVisible = true;
            }

            // Sürüm uyumu (F04.3): Photon aynı sürümdekileri eşleştirir; farklı sürümdeki oyuncu odayı bulamaz.
            if (mode != GameMode.Single && Fusion.Photon.Realtime.PhotonAppSettings.Global != null)
            {
                Fusion.Photon.Realtime.FusionAppSettings app = Fusion.Photon.Realtime.PhotonAppSettings.Global.AppSettings.GetCopy();
                app.AppVersion = Application.version;
                if (mode == GameMode.AutoHostOrClient)
                {
                    app.FixedRegion = Settings.GameSettings.Current.quickPlayRegion; // Boş = otomatik (en düşük gecikmeli bölge).
                }

                if (!string.IsNullOrEmpty(region))
                {
                    app.FixedRegion = region; // Geri dönerken oturumun bölgesi.
                }
                args.CustomPhotonAppSettings = app;
            }

            // Odayı kuran oyun sahnesini açar; katılan oyuncu sahneyi host'tan alır (Scene vermez).
            if (mode != GameMode.Client && sceneBuildIndex >= 0)
            {
                var scene = new NetworkSceneInfo();
                scene.AddSceneRef(SceneRef.FromIndex(sceneBuildIndex));
                args.Scene = scene;
            }

            StartGameResult result;
            _starting = true;
            try
            {
                result = await runner.StartGame(args);
            }
            finally
            {
                _starting = false;
            }

            if (result.Ok)
            {
                RoomCodeValue = mode == GameMode.Single || mode == GameMode.AutoHostOrClient ? null : sessionName;
                Debug.Log($"[Ağ] {mode} başladı. Oda: {RoomCodeValue ?? "-"}");
                if (!runner.IsServer && runner.SessionInfo.IsValid)
                {
                    DeviceIdentity.RememberSession(runner.SessionInfo.Name, runner.SessionInfo.Region); // Koparsa geri dönülebilsin.
                }
            }
            else
            {
                Debug.LogWarning($"[Ağ] {mode} başlatılamadı: {result.ShutdownReason} {result.ErrorMessage}");
                ClearRunner(runner);
            }

            return result;
        }

        private void ClearRunner(NetworkRunner runner)
        {
            if (Runner != runner)
            {
                return;
            }

            Runner = null;
            RoomCodeValue = null;
            TrainingSession.Active = false;
            LocalSession.Active = false;
            _kicked = false;
            if (runner != null)
            {
                Destroy(runner.gameObject);
            }
        }

        // --- INetworkRunnerCallbacks ---

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"[Ağ] Oyuncu girdi: {player} (toplam {runner.ActivePlayers.Count()})");
            PlayerJoined?.Invoke(runner, player);
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"[Ağ] Oyuncu çıktı: {player}");
            PlayerLeft?.Invoke(runner, player);
        }

        public void OnInput(NetworkRunner runner, NetworkInput input)
        {
            InputRequested?.Invoke(runner, input);
        }

        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            // Başlatma sırasındaki kapanış StartAsync'in sonucu olarak bildirilir; olay olarak ikinci kez yayınlanmaz.
            bool kicked = _kicked; // ClearRunner bayrağı sıfırlar; önce oku.
            bool wasCurrent = Runner == runner && !_starting;
            Debug.Log($"[Ağ] Bağlantı kapandı: {shutdownReason}");
            ClearRunner(runner);
            if (!wasCurrent)
            {
                return;
            }

            Disconnected?.Invoke(shutdownReason);

            // Oyun sahnesindeyken bağlantı koptuysa (host ayrıldı, internet gitti ya da biz ayrıldık) menüye dön.
            if (SceneManager.GetActiveScene().buildIndex != menuSceneBuildIndex)
            {
                PendingMessageKey = kicked ? Kaos.UI.DevLobbyTexts.StatusKicked : ConnectionMessages.ForDisconnect(shutdownReason);
                SceneManager.LoadScene(menuSceneBuildIndex);
            }
        }

        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
            // F19.2: maç sürerken yalnızca bu maçtan kopmuş bir cihaz geri girebilir; diğerlerine "maç sürüyor".
            Match.MatchManager match = Match.MatchManager.Instance;
            if (match != null && !match.AcceptsConnection(token))
            {
                request.Refuse();
                return;
            }

            request.Accept();
        }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
#pragma warning disable CS0618 // Arayüz hâlâ bu eski tipi istiyor (Fusion 2.1).
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
#pragma warning restore CS0618
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSceneLoadDone(NetworkRunner runner)
        {
            SceneLoadDone?.Invoke(runner);
        }
        public void OnSceneLoadStart(NetworkRunner runner) { }
    }
}
