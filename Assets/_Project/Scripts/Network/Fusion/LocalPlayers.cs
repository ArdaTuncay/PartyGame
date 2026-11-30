using System;
using System.Collections.Generic;
using System.Text;
using Kaos.Match;
using Kaos.Network.Match;
using Kaos.Player;
using Kaos.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kaos.Network
{
    /// <summary>Yerel oyun oturumu (F18): ana menüdeki "Yerel Oyun" tek bilgisayarda 2-4 oyuncuyla, maçsız bağlantısız (Single) açılır.</summary>
    public static class LocalSession
    {
        public static bool Active { get; set; }
    }

    /// <summary>
    /// Yerel oyuncular (F18): lobide her gamepad ya da klavye "katıl" tuşuna (A / Space) basarak bir koltuğa oturur. Koltuk 0 ana oyuncudur
    /// (oyuncu 1, Fusion'ın yerel oyuncusu); koltuk 1-3 ek yerel oyuncudur (kimlik 2-4): onların karakteri girdi sahibi olmadan doğar
    /// ve girdisini host (bu bilgisayar) kendi cihazından okur, tıpkı botların beyninden okuduğu gibi. Tüm yerel oyuncular maça insan olarak girer;
    /// ek oyuncular otomatik "hazır"dır. Kalıcı bir nesne kendiliğinden kurulur; yalnızca <see cref="LocalSession.Active"/> iken çalışır.
    /// Yalnızca lobide katılınır (maç sırasında koltuklar sabit).
    /// </summary>
    public sealed class LocalPlayers : MonoBehaviour
    {
        private readonly LocalSeats _seats = new LocalSeats();
        private readonly Dictionary<int, LocalDeviceInput> _sources = new Dictionary<int, LocalDeviceInput>();
        private readonly List<int> _joinCandidates = new List<int>();

        private GameObject _hudRoot;
        private TMP_Text _hud;
        private float _nextHud;

        public static LocalPlayers Instance { get; private set; }

        /// <summary>Ek bir yerel oyuncu (kimlik 2-4) katıldı; PlayerSpawner karakterini doğurur.</summary>
        public static event Action<int> ExtraJoined;

        /// <summary>Yerel oyuncuların kimlikleri (koltuk sırasıyla); yerel oturum yoksa boş.</summary>
        public static IReadOnlyList<int> PlayerIds => Instance != null && LocalSession.Active ? Instance._seats.PlayerIds() : Array.Empty<int>();

        /// <summary>Ek yerel oyuncu mu (kimlik 2-4, girdi sahibi yok, host cihazdan okur)?</summary>
        public static bool IsExtra(int playerId)
        {
            if (Instance == null || !LocalSession.Active || playerId < 2)
            {
                return false;
            }

            int seat = LocalSeats.SeatOfPlayer(playerId);
            return seat > 0 && Instance._seats.IsOccupied(seat);
        }

        /// <summary>Bu oyuncu kimliği için yerel cihaz girdisi (yoksa false: Fusion girdisi kullanılır).</summary>
        public static bool TryGetSource(int playerId, out ICharacterInputSource source)
        {
            source = null;
            if (Instance == null || !LocalSession.Active)
            {
                return false;
            }

            int seat = LocalSeats.SeatOfPlayer(playerId);
            if (seat >= 0 && Instance._sources.TryGetValue(seat, out LocalDeviceInput input))
            {
                source = input;
                return true;
            }

            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            var go = new GameObject("LocalPlayers") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<LocalPlayers>();
        }

        private void Awake() => Instance = this;

        private void OnEnable() => InputSystem.onDeviceChange += OnDeviceChange;

        private void OnDisable() => InputSystem.onDeviceChange -= OnDeviceChange;

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected)
            {
                int seat = _seats.SeatOf(device.deviceId);
                if (seat >= 0)
                {
                    _seats.Leave(device.deviceId);
                    _sources.Remove(seat);
                }
            }
        }

        private void Update()
        {
            if (!LocalSession.Active)
            {
                if (_seats.Count > 0)
                {
                    _seats.Clear();
                    _sources.Clear();
                }

                SetHud(false);
                return;
            }

            foreach (LocalDeviceInput source in _sources.Values)
            {
                source.Tick();
            }

            MatchManager match = MatchManager.Instance;
            bool joinOpen = match != null && match.Object != null && match.Object.IsValid && match.State == MatchState.Lobby &&
                            !TrainingSession.Active && !match.Runner.IsSceneManagerBusy;
            if (joinOpen)
            {
                // A / Space aynı zamanda arayüzün onay tuşudur: lobide seçili düğme olmasın ki katılırken "Hazırım"a basılmasın.
                // (Fare ile düğmeler yine çalışır; gamepadle başlatmak için Start / Enter kullanılır.)
                if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null)
                {
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                }

                PollJoin(match);
                PollStart(match);
            }

            SetHud(joinOpen);
        }

        private void PollJoin(MatchManager match)
        {
            if (_seats.IsFull)
            {
                return;
            }

            _joinCandidates.Clear();
            foreach (Gamepad pad in Gamepad.all)
            {
                if (LocalDeviceInput.JoinPressed(pad))
                {
                    _joinCandidates.Add(pad.deviceId);
                }
            }

            if (Keyboard.current != null && LocalDeviceInput.JoinPressed(Keyboard.current))
            {
                _joinCandidates.Add(Keyboard.current.deviceId);
            }

            foreach (int deviceId in _joinCandidates)
            {
                InputDevice device = InputSystem.GetDeviceById(deviceId);
                if (device != null && _seats.TryJoin(deviceId, out int seat))
                {
                    _sources[seat] = new LocalDeviceInput(device);
                    int playerId = LocalSeats.PlayerIdOf(seat);
                    if (seat > 0)
                    {
                        match.RegisterLocalPlayer(playerId);
                        ExtraJoined?.Invoke(playerId);
                    }
                }
            }
        }

        /// <summary>Koltuğa oturmuş bir oyuncu "başlat" derse ana oyuncu hazır olur; ek oyuncular zaten hazırdır, botlar da: maç başlar.</summary>
        private void PollStart(MatchManager match)
        {
            if (!_seats.IsOccupied(0))
            {
                return;
            }

            foreach (LocalDeviceInput source in _sources.Values)
            {
                if (LocalDeviceInput.StartPressed(source.Device))
                {
                    match.RPC_SetReady(true);
                    return;
                }
            }
        }

        // ---------------- Katılma ekranı ----------------

        private void SetHud(bool visible)
        {
            if (!visible)
            {
                if (_hudRoot != null)
                {
                    _hudRoot.SetActive(false);
                }

                return;
            }

            if (_hudRoot == null)
            {
                BuildHud();
            }

            _hudRoot.SetActive(true);
            if (Time.unscaledTime < _nextHud)
            {
                return;
            }

            _nextHud = Time.unscaledTime + 0.25f;
            var sb = new StringBuilder();
            sb.AppendLine(UiText.Get(LocalTexts.JoinHint));
            for (int seat = 0; seat < LocalSeats.MaxSeats; seat++)
            {
                if (_sources.TryGetValue(seat, out LocalDeviceInput source))
                {
                    sb.AppendLine(UiText.Get(LocalTexts.Seat, seat + 1, UiText.Get(source.IsKeyboard ? LocalTexts.Keyboard : LocalTexts.Gamepad)));
                }
            }

            _hud.text = sb.ToString();
        }

        private void BuildHud()
        {
            _hudRoot = new GameObject("LocalJoinHud") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(_hudRoot);
            var canvas = _hudRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 6;
            var scaler = _hudRoot.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(_hudRoot.transform, false);
            _hud = textObject.AddComponent<TextMeshProUGUI>();
            _hud.fontSize = 30f;
            _hud.alignment = TextAlignmentOptions.TopLeft; // Sol üst: ortadaki lobi paneliyle çakışmasın.
            _hud.textWrappingMode = TextWrappingModes.Normal;
            _hud.outlineWidth = 0.2f;
            _hud.outlineColor = new Color32(0, 0, 0, 255);
            RectTransform rect = _hud.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(30f, -30f);
            rect.sizeDelta = new Vector2(620f, 420f);
        }
    }

    /// <summary>Yerel oyun ekranının çeviri anahtarları (UI tablosu; F18).</summary>
    public static class LocalTexts
    {
        public const string JoinHint = "local.join_hint";
        public const string Seat = "local.seat";             // {0}. oyuncu: {1}
        public const string Gamepad = "local.gamepad";
        public const string Keyboard = "local.keyboard";

        public static readonly string[] All = { JoinHint, Seat, Gamepad, Keyboard };
    }
}
