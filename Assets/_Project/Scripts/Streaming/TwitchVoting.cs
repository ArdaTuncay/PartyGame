using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using Kaos.Match;
using Kaos.Settings;
using Kaos.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kaos.Streaming
{
    /// <summary>Twitch sohbet bağlantısının durumu (ayarlar ekranında gösterilir).</summary>
    public enum TwitchStatus
    {
        Off,
        Connecting,
        Connected,
        Error,
    }

    /// <summary>
    /// Twitch izleyici oylaması (C2, karar 2026-12-02). Ayarlarda açılırsa yayıncının kanal sohbetine anonim bağlanır
    /// (giriş/şifre yok, "justinfan" okuma hesabı; yalnızca okur, sohbete yazmaz) ve !1-!4 oylarını <see cref="ChaosVote"/>'a verir.
    /// Oda sahibinin maç yöneticisi tur başlarken <see cref="TakeWinner"/> ile kazanan Kaos Kuralı'nı alır.
    /// Bağlantı ayrı bir iş parçacığında okunur; mesajlar ana iş parçacığında işlenir. Kopunca birkaç saniye sonra yeniden dener.
    /// Tur aralarında ekranın sol altında oy durumu gösterilir.
    /// </summary>
    public sealed class TwitchVoting : MonoBehaviour
    {
        private const string Host = "irc.chat.twitch.tv";
        private const int Port = 6667;
        private const float RetrySeconds = 6f;

        private static TwitchVoting _instance;

        private readonly ChaosVote _vote = new ChaosVote();
        private readonly ConcurrentQueue<(string User, string Text)> _inbox = new ConcurrentQueue<(string, string)>();
        private Thread _thread;
        private volatile bool _stop;
        private volatile TwitchStatus _status = TwitchStatus.Off;
        private TcpClient _client;
        private string _connectedChannel;
        private float _retryAt;

        private GameObject _overlay;
        private TMP_Text _overlayText;

        public static TwitchStatus Status => _instance != null ? _instance._status : TwitchStatus.Off;

        /// <summary>Oylama çalışıyor mu (ayar açık ve sohbete bağlı)?</summary>
        public static bool IsActive => Status == TwitchStatus.Connected;

        /// <summary>Seçenek başına oy sayısı.</summary>
        public static int[] Tally() => _instance != null ? _instance._vote.Tally() : new int[ChaosVote.Options.Length];

        /// <summary>Kazanan kuralı verir ve oylamayı sıfırlar; oylama kapalıysa ya da oy yoksa null.</summary>
        public static RoundModifier? TakeWinner() => IsActive ? _instance._vote.TakeWinner() : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            // Editörde gizli nesneler oyundan çıkınca yaşamaya devam eder: önceki oturumun kopyası kapatılır.
            foreach (TwitchVoting old in Resources.FindObjectsOfTypeAll<TwitchVoting>())
            {
                old.Disconnect();
                DestroyImmediate(old.gameObject);
            }

            MatchStateProbe.InSession = false;
            MatchStateProbe.Current = MatchState.Lobby;
            Application.quitting += () =>
            {
                if (_instance != null)
                {
                    _instance.Disconnect();
                }
            };

            var go = new GameObject("TwitchVoting") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<TwitchVoting>();
        }

        private void OnDestroy()
        {
            Disconnect();
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void OnApplicationQuit() => Disconnect();

        private void Update()
        {
            if (_instance != this)
            {
                Disconnect();
                return;
            }

            SettingsData s = GameSettings.Current;
            string channel = s.twitchVoting ? ChaosVote.NormalizeChannel(s.twitchChannel) : null;
            if (channel != _connectedChannel)
            {
                Disconnect();
                _vote.Clear();
                _connectedChannel = channel;
                _retryAt = 0f;
            }

            if (channel != null && _thread == null && Time.unscaledTime >= _retryAt)
            {
                Connect(channel);
            }
            else if (channel != null && _thread != null && !_thread.IsAlive)
            {
                // Bağlantı koptu: biraz bekleyip yeniden dene.
                _thread = null;
                _retryAt = Time.unscaledTime + RetrySeconds;
            }

            while (_inbox.TryDequeue(out (string User, string Text) message))
            {
                _vote.Submit(message.User, message.Text);
            }

            UpdateOverlay();
        }

        // ---------------- Bağlantı ----------------

        private void Connect(string channel)
        {
            _stop = false;
            _status = TwitchStatus.Connecting;
            string nick = "justinfan" + UnityEngine.Random.Range(10000, 99999);
            _thread = new Thread(() => Run(channel, nick)) { IsBackground = true, Name = "TwitchChat" };
            _thread.Start();
        }

        private void Run(string channel, string nick)
        {
            try
            {
                using (var client = new TcpClient())
                {
                    _client = client;
                    client.Connect(Host, Port);
                    using (NetworkStream stream = client.GetStream())
                    using (var reader = new StreamReader(stream))
                    using (var writer = new StreamWriter(stream) { NewLine = "\r\n", AutoFlush = true })
                    {
                        writer.WriteLine("NICK " + nick);
                        writer.WriteLine("JOIN " + channel);
                        while (!_stop)
                        {
                            string line = reader.ReadLine();
                            if (line == null)
                            {
                                break;
                            }

                            if (line.StartsWith("PING", StringComparison.Ordinal))
                            {
                                writer.WriteLine("PONG" + line.Substring(4));
                                continue;
                            }

                            if (line.Contains(" 366 ") || line.Contains(" JOIN " + channel))
                            {
                                _status = TwitchStatus.Connected;
                            }

                            if (ChaosVote.TryParsePrivMsg(line, out string user, out string text))
                            {
                                _status = TwitchStatus.Connected;
                                _inbox.Enqueue((user, text));
                            }
                        }
                    }
                }

                _status = _stop ? TwitchStatus.Off : TwitchStatus.Error;
            }
            catch (Exception)
            {
                _status = _stop ? TwitchStatus.Off : TwitchStatus.Error;
            }
            finally
            {
                _client = null;
            }
        }

        private void Disconnect()
        {
            _stop = true;
            try
            {
                _client?.Close();
            }
            catch (Exception)
            {
                // Kapanırken hata önemsiz.
            }

            _thread = null;
            _status = TwitchStatus.Off;
        }

        // ---------------- Ekran ----------------

        private void UpdateOverlay()
        {
            bool show = IsActive && ShouldShowOverlay();
            if (!show)
            {
                if (_overlay != null)
                {
                    _overlay.SetActive(false);
                }

                return;
            }

            if (_overlay == null)
            {
                BuildOverlay();
            }

            _overlay.SetActive(true);
            int[] tally = _vote.Tally();
            var text = new System.Text.StringBuilder();
            text.Append("<b>").Append(UiText.Get(StreamTexts.VoteTitle)).Append("</b>\n");
            for (int i = 0; i < ChaosVote.Options.Length; i++)
            {
                string name = ChaosVote.Options[i] == RoundModifier.None
                    ? UiText.Get(StreamTexts.VoteNone)
                    : UiText.Get(MatchTexts.ModifierName(ChaosVote.Options[i]));
                text.Append('!').Append(i + 1).Append(' ').Append(name).Append(": ").Append(tally[i]).Append('\n');
            }

            _overlayText.text = text.ToString();
        }

        /// <summary>Oylama tur aralarında görünür (oyun sırasında ekranı kalabalıklaştırmasın).</summary>
        private static bool ShouldShowOverlay()
        {
            if (!MatchStateProbe.InSession)
            {
                return false;
            }

            MatchState state = MatchStateProbe.Current;
            return state == MatchState.Lobby || state == MatchState.RoundResult || state == MatchState.Scoreboard ||
                   state == MatchState.Board;
        }

        private void BuildOverlay()
        {
            _overlay = new GameObject("TwitchVoteOverlay", typeof(Canvas), typeof(CanvasScaler));
            _overlay.transform.SetParent(transform, false);
            var canvas = _overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 70;
            var scaler = _overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(_overlay.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(24f, 190f);
            rect.sizeDelta = new Vector2(330f, 190f);
            panel.GetComponent<Image>().color = new Color(0.39f, 0.25f, 0.65f, 0.88f); // Twitch moru

            var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            var labelRect = (RectTransform)label.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(16f, 10f);
            labelRect.offsetMax = new Vector2(-16f, -10f);
            _overlayText = label.GetComponent<TextMeshProUGUI>();
            _overlayText.fontSize = 24f;
            _overlayText.color = Color.white;
            _overlayText.raycastTarget = false;
        }
    }
}
