using System;
using System.Collections.Generic;
using Kaos.Match;
using Kaos.Minigames;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Kaos.UI
{
    /// <summary>Şu an hangi akış ekranı görünüyor (testler ve hata ayıklama için).</summary>
    public enum MatchScreen
    {
        None,
        Intro,
        Countdown,
        Playing,
        RoundResult,
        Scoreboard,
        Tiebreaker,
        Final,
    }

    /// <summary>
    /// Maç akışının geçici, sade ekranları (F04 Adım 6; Faz 9'da gerçek arayüzle değişir): tanıtım, 3-2-1,
    /// oyun, tur sonucu, skor tablosu, final düellosu duyurusu ve final. Akışı kendisi yönetmez; her ekranın
    /// bir Show... yöntemi vardır, onları MatchFlowPresenter (ileride ağdaki durum) çağırır.
    /// Metinler UI tablosundan gelir; dil değişince açık ekran yeniden yazılır.
    /// </summary>
    public sealed class MatchFlowScreens : MonoBehaviour
    {
        [Header("Tanıtım")]
        [SerializeField] private GameObject introPanel;
        [SerializeField] private TMP_Text introRoundLabel;
        [SerializeField] private TMP_Text introName;
        [SerializeField] private TMP_Text introDescription;
        [SerializeField] private TMP_Text introControls;

        [Tooltip("Tanıtımın kalan süresini gösteren şerit (isteğe bağlı; Filled/Horizontal Image). Dolu = süre yeni başladı.")]
        [SerializeField] private UnityEngine.UI.Image introTimeBar;

        [Header("Geri sayım ve oyun")]
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private TMP_Text playingText;

        [Header("Geri sayım animasyonu")]
        [Tooltip("Her yeni sayı bu kadar büyük gelip normal boyuta iner.")]
        [SerializeField] private float popScale = 1.6f;
        [SerializeField] private float popSeconds = 0.3f;
        [Tooltip("Oyun başlayınca \"Başla!\" yazısının ekranda kalma süresi.")]
        [SerializeField] private float goSeconds = 0.8f;

        [Header("Liste ekranları (sonuç, skor, düello, final)")]
        [SerializeField] private GameObject listPanel;
        [SerializeField] private TMP_Text listTitle;
        [Tooltip("En fazla 4 oyuncu satırı; kullanılmayanlar gizlenir.")]
        [SerializeField] private TMP_Text[] listRows;
        [SerializeField] private GameObject finalButtons;
        [SerializeField] private UnityEngine.UI.Button playAgainButton;
        [SerializeField] private UnityEngine.UI.Button lobbyButton;
        [SerializeField] private TMP_Text playAgainLabel;
        [SerializeField] private TMP_Text lobbyLabel;

        [Tooltip("Birinci satırın rengi (vurgu).")]
        [SerializeField] private Color firstPlaceColor = new Color(1f, 0.83f, 0.35f);
        [SerializeField] private Color rowColor = Color.white;

        private Action _redraw;
        private float _introEnd;
        private float _introLength;
        private float _popStart = -1f;
        private float _goUntil;

        /// <summary>Final ekranında "Tekrar Oyna".</summary>
        public event Action PlayAgainRequested;

        /// <summary>Final ekranında "Lobiye Dön".</summary>
        public event Action LobbyRequested;

        public MatchScreen CurrentScreen { get; private set; } = MatchScreen.None;

        /// <summary>Geri sayımda gösterilen sayı (testler için).</summary>
        public int CountdownNumber { get; private set; }

        private void Awake()
        {
            if (introPanel == null || introRoundLabel == null || introName == null || introDescription == null ||
                introControls == null || countdownText == null || playingText == null || listPanel == null ||
                listTitle == null || listRows == null || listRows.Length == 0 || finalButtons == null ||
                playAgainButton == null || lobbyButton == null || playAgainLabel == null || lobbyLabel == null)
            {
                Debug.LogError("MatchFlowScreens: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
                return;
            }

            HideAll();
        }

        private void OnEnable()
        {
            playAgainButton.onClick.AddListener(OnPlayAgainClicked);
            lobbyButton.onClick.AddListener(OnLobbyClicked);
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        }

        private void OnDisable()
        {
            playAgainButton.onClick.RemoveListener(OnPlayAgainClicked);
            lobbyButton.onClick.RemoveListener(OnLobbyClicked);
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        /// <summary>Tanıtım şeridinin dolu oranı (0-1); şerit yoksa ya da süre verilmediyse 0. Testler için.</summary>
        public float IntroTimeFill => introTimeBar != null ? introTimeBar.fillAmount : 0f;

        /// <summary>"Başla!" yazısı şu an görünüyor mu (testler için).</summary>
        public bool IsGoVisible => _goUntil > 0f && CurrentScreen == MatchScreen.Playing;

        private void Update()
        {
            float now = Time.unscaledTime;

            if (introTimeBar != null && CurrentScreen == MatchScreen.Intro && _introLength > 0f)
            {
                introTimeBar.fillAmount = Mathf.Clamp01((_introEnd - now) / _introLength);
            }

            // Büyük yazı (sayı ya da "Başla!"): büyük gelir, yavaşlayarak normal boyuta iner.
            if (countdownText.gameObject.activeSelf && _popStart >= 0f)
            {
                float t = popSeconds > 0f ? Mathf.Clamp01((now - _popStart) / popSeconds) : 1f;
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                countdownText.rectTransform.localScale = Vector3.one * Mathf.Lerp(popScale, 1f, eased);
            }

            if (_goUntil > 0f && now >= _goUntil)
            {
                _goUntil = 0f;
                if (CurrentScreen == MatchScreen.Playing)
                {
                    countdownText.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Tüm ekranları gizler (lobi ya da ekran yok).</summary>
        public void HideAll()
        {
            _goUntil = 0f;
            introPanel.SetActive(false);
            countdownText.gameObject.SetActive(false);
            playingText.gameObject.SetActive(false);
            listPanel.SetActive(false);
            _redraw = null;
            CurrentScreen = MatchScreen.None;
        }

        /// <summary>Tanıtım: mini oyunun adı, kuralı, kontrolleri ve tur bilgisi.</summary>
        /// <param name="secondsLeft">Tanıtımın kalan süresi (saniye); verilirse şerit bu sürede boşalır. 0 = şerit yok.</param>
        public void ShowIntro(MinigameDefinition minigame, int roundNumber, int roundCount, bool isTiebreaker,
            float secondsLeft = 0f)
        {
            if (minigame == null)
            {
                throw new ArgumentNullException(nameof(minigame));
            }

            _introLength = Mathf.Max(0f, secondsLeft);
            _introEnd = Time.unscaledTime + _introLength;
            if (introTimeBar != null)
            {
                introTimeBar.transform.parent.gameObject.SetActive(_introLength > 0f);
                introTimeBar.fillAmount = _introLength > 0f ? 1f : 0f;
            }

            Show(MatchScreen.Intro, () =>
            {
                introRoundLabel.text = isTiebreaker ? Text(MatchTexts.TiebreakerLabel) : Text(MatchTexts.RoundLabel, roundNumber, roundCount);
                introName.text = Text(minigame.NameKey);
                introDescription.text = Text(minigame.DescriptionKey);
                introControls.text = Text(minigame.ControlsKey);
            });
        }

        /// <summary>3-2-1: büyük sayı. Sayı her saniye yeniden çağrılarak değiştirilir.</summary>
        public void ShowCountdown(int number)
        {
            bool changed = number != CountdownNumber || CurrentScreen != MatchScreen.Countdown;
            CountdownNumber = number;
            _goUntil = 0f;
            Show(MatchScreen.Countdown, () => countdownText.text = number.ToString());
            if (changed)
            {
                _popStart = Time.unscaledTime;
            }
        }

        /// <summary>
        /// Oyun sürerken üstte küçük bir yazı (mini oyun kendi arayüzünü ayrıca gösterir).
        /// Oyun yeni başlıyorsa kısa süre ortada büyük "Başla!" görünür.
        /// </summary>
        public void ShowPlaying()
        {
            bool starting = CurrentScreen == MatchScreen.Countdown;
            Show(MatchScreen.Playing, () => playingText.text = Text(MatchTexts.Playing));
            if (starting)
            {
                countdownText.text = Text(MatchTexts.Go);
                countdownText.gameObject.SetActive(true);
                _popStart = Time.unscaledTime;
                _goUntil = Time.unscaledTime + goSeconds;
            }
        }

        /// <summary>Oyun sürerken bu bilgisayarın oyuncusu elendi: "Elendin — X. sıra" (tam izleyici ekranı Faz 9'da).</summary>
        public void ShowEliminated(int place)
        {
            Show(MatchScreen.Playing, () => playingText.text = Text(MatchTexts.Eliminated, place));
        }

        /// <summary>Tur sonucu: sıra, oyuncu, kazanılan puan.</summary>
        public void ShowRoundResult(IReadOnlyList<PlayerPlacement> result)
        {
            var rows = new List<Row>();
            foreach (PlayerPlacement p in SortedByPlace(result))
            {
                rows.Add(new Row(p.Place, p.PlayerId, MatchTexts.PointsGained, p.Points));
            }

            ShowList(MatchScreen.RoundResult, MatchTexts.TitleRoundResult, rows);
        }

        /// <summary>Genel skor tablosu: genel sıra ve toplam puan.</summary>
        public void ShowScoreboard(IReadOnlyList<MatchStanding> standings)
        {
            ShowList(MatchScreen.Scoreboard, MatchTexts.TitleScoreboard, StandingRows(standings));
        }

        /// <summary>"Final Düellosu!" duyurusu: berabere kalan birinciler ve puanları.</summary>
        public void ShowTiebreaker(IReadOnlyList<MatchStanding> tiedPlayers)
        {
            ShowList(MatchScreen.Tiebreaker, MatchTexts.TitleTiebreaker, StandingRows(tiedPlayers));
        }

        /// <summary>Final: maç sonu sıralaması (1-2-3...) ve "Tekrar Oyna" / "Lobiye Dön".</summary>
        public void ShowFinal(IReadOnlyList<MatchStanding> standings)
        {
            ShowList(MatchScreen.Final, MatchTexts.TitleFinal, StandingRows(standings));

            // Gamepad ile de seçilebilsin: ilk düğme seçili gelir (seçiliyken sarı görünür).
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(playAgainButton.gameObject);
            }
        }

        private void ShowList(MatchScreen screen, string titleKey, List<Row> rows)
        {
            if (rows.Count > listRows.Length)
            {
                throw new ArgumentException($"En fazla {listRows.Length} satır gösterilebilir ({rows.Count} verildi).");
            }

            Show(screen, () =>
            {
                listTitle.text = Text(titleKey);
                for (int i = 0; i < listRows.Length; i++)
                {
                    bool used = i < rows.Count;
                    listRows[i].gameObject.SetActive(used);
                    if (!used)
                    {
                        continue;
                    }

                    Row row = rows[i];
                    listRows[i].text = $"{row.Place}.  {PlayerName(row.PlayerId)}    {Text(row.PointsKey, row.Points)}";
                    listRows[i].color = row.Place == 1 ? firstPlaceColor : rowColor;
                }

                playAgainLabel.text = Text(MatchTexts.PlayAgain);
                lobbyLabel.text = Text(MatchTexts.BackToLobby);
            });
        }

        private void Show(MatchScreen screen, Action draw)
        {
            introPanel.SetActive(screen == MatchScreen.Intro);
            countdownText.gameObject.SetActive(screen == MatchScreen.Countdown);
            playingText.gameObject.SetActive(screen == MatchScreen.Playing);
            bool isList = screen == MatchScreen.RoundResult || screen == MatchScreen.Scoreboard ||
                          screen == MatchScreen.Tiebreaker || screen == MatchScreen.Final;
            listPanel.SetActive(isList);
            finalButtons.SetActive(screen == MatchScreen.Final);

            CurrentScreen = screen;
            _redraw = draw;
            draw();
        }

        private static List<Row> StandingRows(IReadOnlyList<MatchStanding> standings)
        {
            var sorted = new List<MatchStanding>(standings ?? throw new ArgumentNullException(nameof(standings)));
            sorted.Sort((a, b) => a.Place.CompareTo(b.Place));
            return sorted.ConvertAll(s => new Row(s.Place, s.PlayerId, MatchTexts.PointsTotal, s.TotalPoints));
        }

        private static List<PlayerPlacement> SortedByPlace(IReadOnlyList<PlayerPlacement> result)
        {
            var sorted = new List<PlayerPlacement>(result ?? throw new ArgumentNullException(nameof(result)));
            sorted.Sort((a, b) => a.Place.CompareTo(b.Place));
            return sorted;
        }

        private static string PlayerName(int playerId) => UiText.PlayerName(playerId);

        private static string Text(string key, params object[] args) => UiText.Get(key, args);

        private void OnLocaleChanged(Locale _) => _redraw?.Invoke();

        private void OnPlayAgainClicked() => PlayAgainRequested?.Invoke();

        private void OnLobbyClicked() => LobbyRequested?.Invoke();

        private readonly struct Row
        {
            public readonly int Place;
            public readonly int PlayerId;
            public readonly string PointsKey;
            public readonly int Points;

            public Row(int place, int playerId, string pointsKey, int points)
            {
                Place = place;
                PlayerId = playerId;
                PointsKey = pointsKey;
                Points = points;
            }
        }
    }
}
