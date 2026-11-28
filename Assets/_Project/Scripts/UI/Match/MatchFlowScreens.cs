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

        [Header("Geri sayım ve oyun")]
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private TMP_Text playingText;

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

        /// <summary>Tüm ekranları gizler (lobi ya da ekran yok).</summary>
        public void HideAll()
        {
            introPanel.SetActive(false);
            countdownText.gameObject.SetActive(false);
            playingText.gameObject.SetActive(false);
            listPanel.SetActive(false);
            _redraw = null;
            CurrentScreen = MatchScreen.None;
        }

        /// <summary>Tanıtım: mini oyunun adı, kuralı, kontrolleri ve tur bilgisi.</summary>
        public void ShowIntro(MinigameDefinition minigame, int roundNumber, int roundCount, bool isTiebreaker)
        {
            if (minigame == null)
            {
                throw new ArgumentNullException(nameof(minigame));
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
            CountdownNumber = number;
            Show(MatchScreen.Countdown, () => countdownText.text = number.ToString());
        }

        /// <summary>Oyun sürerken üstte küçük bir yazı (mini oyun kendi arayüzünü ayrıca gösterir).</summary>
        public void ShowPlaying()
        {
            Show(MatchScreen.Playing, () => playingText.text = Text(MatchTexts.Playing));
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
