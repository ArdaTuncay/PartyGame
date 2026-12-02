using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using Kaos.Minigames;
using Kaos.Player;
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
        private Func<float, List<Row>> _listFrame;
        private float _listStart;
        private float _listDuration;
        private FinalPodium _podium;
        private int _eliminatedPlace;
        private Func<float> _remainingSource;
        private TMP_Text _timerText;

        [Tooltip("Sade tanıtım (proje sahibi isteği 2026-12-03): kutu, açıklama, kontroller ve tur yazısı gizli; " +
                 "yalnızca mini oyunun adı ekranın ortasında büyük yazılır. Kaos Kuralı oyun sırasındaki yazıda görünmeye devam eder.")]
        [SerializeField] private bool compactIntro = true;

        private bool _compactApplied;

        [Tooltip("E4: süre göstergesinin hap kutusu ve ikonu için tema.")]
        [SerializeField] private UITheme hudTheme;

        [Header("Oyun içi kalan süre")]
        [Tooltip("Kalan süre bu değerin altına inince yazı kırmızıya döner ve atar.")]
        [SerializeField] private float urgentSeconds = 10f;
        [SerializeField] private Color timerColor = Color.white;
        [SerializeField] private Color urgentColor = new Color(1f, 0.35f, 0.3f);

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

            // E4: liste satırları kart görünümünde (sıra rengi şeridi). Oyun dışında (EditMode testleri) eklenmez.
            if (Application.isPlaying)
            {
                foreach (TMP_Text row in listRows)
                {
                    if (row != null)
                    {
                        RowCard card = row.GetComponent<RowCard>();
                        if (card == null)
                        {
                            card = row.gameObject.AddComponent<RowCard>();
                        }

                        card.Setup(hudTheme);
                    }
                }
            }

            HideAll();
        }

        private void OnEnable()
        {
            playAgainButton.onClick.AddListener(OnPlayAgainClicked);
            lobbyButton.onClick.AddListener(OnLobbyClicked);
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            SpectatorView.Changed += OnSpectatorChanged;
            MinigameHint.Changed += OnMinigameHintChanged;
        }

        private void OnDisable()
        {
            playAgainButton.onClick.RemoveListener(OnPlayAgainClicked);
            lobbyButton.onClick.RemoveListener(OnLobbyClicked);
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            SpectatorView.Changed -= OnSpectatorChanged;
            MinigameHint.Changed -= OnMinigameHintChanged;
        }

        /// <summary>Tanıtım şeridinin dolu oranı (0-1); şerit yoksa ya da süre verilmediyse 0. Testler için.</summary>
        public float IntroTimeFill => introTimeBar != null ? introTimeBar.fillAmount : 0f;

        /// <summary>"Başla!" yazısı şu an görünüyor mu (testler için).</summary>
        public bool IsGoVisible => _goUntil > 0f && CurrentScreen == MatchScreen.Playing;

        /// <summary>
        /// Oyun sürerken sol üstte kalan süreyi göstermek için kaynağı bağlar (kalan saniye; süre sınırı yoksa negatif).
        /// Ağ sürümü mini oyundan, deneme sürümü hiç bağlamaz (süre gösterilmez).
        /// </summary>
        public void SetRemainingTimeSource(Func<float> source)
        {
            _remainingSource = source;
        }

        /// <summary>Sol üstteki kalan süre yazısı şu an görünüyor mu (testler için).</summary>
        public bool IsTimerVisible => _timerText != null && _timerText.gameObject.activeSelf;

        /// <summary>Kalan süre yazısı (testler için).</summary>
        public string TimerLabel => _timerText != null ? _timerText.text : string.Empty;

        /// <summary>Saniyeyi "d:ss" yazısına çevirir (yukarı yuvarlar: 0,2 sn kaldıysa 0:01).</summary>
        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{total / 60}:{total % 60:00}";
        }

        private void UpdateTimer(float now)
        {
            float remaining = _remainingSource != null ? _remainingSource() : -1f;
            bool show = CurrentScreen == MatchScreen.Playing && remaining >= 0f;
            if (!show)
            {
                if (_timerText != null)
                {
                    _timerText.gameObject.SetActive(false);
                }

                return;
            }

            if (_timerText == null)
            {
                _timerText = CreateTimerText();
            }

            _timerText.gameObject.SetActive(true);
            _timerText.text = FormatTime(remaining);
            bool urgent = remaining <= urgentSeconds;
            _timerText.color = urgent ? urgentColor : timerColor;
            float pulse = urgent ? 1f + 0.12f * Mathf.Abs(Mathf.Sin(now * 6f)) : 1f;
            _timerText.rectTransform.localScale = Vector3.one * pulse;
        }

        private TMP_Text CreateTimerText()
        {
            var go = new GameObject("TimerText", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.fontSize = 64f;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(150f, -36f); // Soldaki ikon ve kutu için pay.
            rect.sizeDelta = new Vector2(260f, 90f);
            go.AddComponent<HudPill>().Setup(hudTheme, "e425", true); // Süre ikonu, iri konturlu rakamlar.
            return text;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            UpdateTimer(now);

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

            // Tur sonucu / skor animasyonu: her karede satırları yeniden çiz; süre bitince son hali çizip dur.
            if (_listFrame != null)
            {
                bool finished = ListElapsed() >= _listDuration;
                _redraw?.Invoke();
                if (finished)
                {
                    _listFrame = null;
                }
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
            _listFrame = null;
            HidePodium();
            introPanel.SetActive(false);
            countdownText.gameObject.SetActive(false);
            playingText.gameObject.SetActive(false);
            listPanel.SetActive(false);
            _redraw = null;
            CurrentScreen = MatchScreen.None;
        }

        private static RoundModifier _modifier;

        /// <summary>Bu turun Kaos Kuralı: tanıtımda ve oyun sırasındaki yazıda gösterilir. Her turda ShowIntro'dan önce verilir.</summary>
        public void SetModifier(RoundModifier modifier) => _modifier = modifier;

        private static bool _boardMode;

        /// <summary>Kaos Turnuvası: tur sonucunda puan yerine kazanılan altın, genel sıralamada puan yerine yıldız yazılır.</summary>
        public void SetBoardMode(bool boardMode) => _boardMode = boardMode;

        private static string TotalKey => _boardMode ? MatchTexts.StarsTotal : MatchTexts.PointsTotal;

        /// <summary>Tur sonucunda gösterilen kazanç: klasikte puan, masada mini oyun altını (Kaos Kuralı çarpanıyla).</summary>
        private static int RoundGain(PlayerPlacement p) =>
            _boardMode ? Kaos.Board.BoardRules.MinigameCoins(p.Place) * RoundModifiers.PointsMultiplier(_modifier) : p.Points;

        /// <summary>"Kaos Kuralı: Hızlı Tur — ..." satırı (kural yoksa boş).</summary>
        private static string ModifierLine()
        {
            string name = MatchTexts.ModifierName(_modifier);
            return name == null ? string.Empty : Text(MatchTexts.ModifierTitle, Text(name)) + " — " + Text(MatchTexts.ModifierInfo(_modifier));
        }

        /// <summary>Tanıtım: mini oyunun adı, kuralı, kontrolleri ve tur bilgisi.</summary>
        /// <param name="secondsLeft">Tanıtımın kalan süresi (saniye); verilirse şerit bu sürede boşalır. 0 = şerit yok.</param>
        public void ShowIntro(MinigameDefinition minigame, int roundNumber, int roundCount, bool isTiebreaker,
            float secondsLeft = 0f)
        {
            if (CurrentScreen != MatchScreen.Intro)
            {
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.AnnounceRound); // "Round!"
            }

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
                string chaos = ModifierLine();
                introDescription.text = Text(minigame.DescriptionKey) + (chaos.Length > 0 ? "\n<color=#FFD35A>" + chaos + "</color>" : string.Empty);
                // {0} hareket, {1} zıplama, {2} tut: cihaza göre (klavye tuşları / gamepad düğmeleri).
                introControls.text = Text(minigame.ControlsKey, ControlGlyphs.Move, ControlGlyphs.Jump, ControlGlyphs.Grab);
            });

            if (compactIntro && Application.isPlaying)
            {
                ApplyCompactIntro();
            }
        }

        /// <summary>
        /// Sade tanıtım: yazılar doldurulmaya devam eder (testler ve erişilebilirlik için) ama yalnızca ad görünür;
        /// kutunun zemini ve gölgesi kapanır, ad büyür.
        /// </summary>
        private void ApplyCompactIntro()
        {
            introRoundLabel.gameObject.SetActive(false);
            introDescription.gameObject.SetActive(false);
            introControls.gameObject.SetActive(false);
            if (introTimeBar != null)
            {
                introTimeBar.transform.parent.gameObject.SetActive(false);
            }

            if (_compactApplied)
            {
                return;
            }

            _compactApplied = true;
            if (introPanel.TryGetComponent(out UnityEngine.UI.Image panelImage))
            {
                panelImage.enabled = false;
            }

            if (introPanel.TryGetComponent(out UnityEngine.UI.Shadow panelShadow))
            {
                panelShadow.enabled = false;
            }

            // Ad: iri, tek satır, kalın konturlu başlık.
            introName.fontSize *= 1.8f;
            introName.fontSizeMax = introName.fontSize;
            TextStyle.ApplyTitle(introName);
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
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.CountdownTick);
                // Sunucu sesi: "üç, iki, bir" (Kenney CC0).
                if (number >= 1 && number <= 3)
                {
                    Kaos.Audio.AudioService.Play(number == 3 ? Kaos.Audio.SoundId.AnnounceThree
                        : number == 2 ? Kaos.Audio.SoundId.AnnounceTwo : Kaos.Audio.SoundId.AnnounceOne);
                }
            }
        }

        /// <summary>
        /// Oyun sürerken üstte küçük bir yazı (mini oyun kendi arayüzünü ayrıca gösterir).
        /// Oyun yeni başlıyorsa kısa süre ortada büyük "Başla!" görünür.
        /// </summary>
        public void ShowPlaying()
        {
            bool starting = CurrentScreen == MatchScreen.Countdown;
            _eliminatedPlace = 0;
            Show(MatchScreen.Playing, () => playingText.text = PlayingLine());
            if (starting)
            {
                countdownText.text = Text(MatchTexts.Go);
                countdownText.gameObject.SetActive(true);
                _popStart = Time.unscaledTime;
                _goUntil = Time.unscaledTime + goSeconds;
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.CountdownGo);
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.AnnounceGo);
            }
        }

        /// <summary>Oyun sürerken bu bilgisayarın oyuncusu elendi: "Elendin — X. sıra" (tam izleyici ekranı Faz 9'da).</summary>
        public void ShowEliminated(int place)
        {
            if (_eliminatedPlace != place)
            {
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.Eliminate);
            }

            Show(MatchScreen.Playing, () => playingText.text = EliminatedText(place));
            _eliminatedPlace = place; // Show'dan sonra: Show bu alanı sıfırlar.
        }

        /// <summary>"Elendin — X. sıra" + (izleyici modundaysa) kimin izlendiği ve tuş ipucu.</summary>
        private static string EliminatedText(int place)
        {
            string text = Text(MatchTexts.Eliminated, place);
            if (!SpectatorView.Active)
            {
                return text;
            }

            string watching = SpectatorView.SelectedPlayerId == SpectatorView.Overview
                ? Text(MatchTexts.SpectatingOverview)
                : Text(MatchTexts.SpectatingPlayer, PlayerName(SpectatorView.SelectedPlayerId));
            return text + "\n<size=60%>" + watching + "\n" + Text(MatchTexts.SpectateHint) + "</size>";
        }

        /// <summary>"Oyun sürüyor..." + (mini oyun bir ipucu verdiyse) ikinci satırda ipucu.</summary>
        private static string PlayingLine()
        {
            string hint = MinigameHint.Text;
            string chaosName = MatchTexts.ModifierName(_modifier);
            string playing = chaosName == null ? Text(MatchTexts.Playing) : Text(MatchTexts.Playing) + " · <color=#FFD35A>" + Text(chaosName) + "</color>";
            string alert = MinigameHint.AlertText;
            if (alert != null)
            {
                playing += "\n<size=80%><color=#FF6B5A>" + alert + "</color></size>";
            }

            return hint == null ? playing : playing + "\n<size=70%>" + hint + "</size>";
        }

        private void OnMinigameHintChanged()
        {
            if (_eliminatedPlace == 0 && CurrentScreen == MatchScreen.Playing)
            {
                _redraw?.Invoke();
            }
        }

        private void OnSpectatorChanged()
        {
            if (_eliminatedPlace > 0 && CurrentScreen == MatchScreen.Playing)
            {
                _redraw?.Invoke();
            }
        }

        /// <summary>
        /// Tur sonucu: sıra, oyuncu, kazanılan puan. Satırlar sondan başa tek tek büyük gelir, puanlar sayarak yükselir.
        /// </summary>
        public void ShowRoundResult(IReadOnlyList<PlayerPlacement> result)
        {
            if (CurrentScreen != MatchScreen.RoundResult)
            {
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.RoundEnd);
            }

            var sorted = SortedByPlace(result);
            int count = sorted.Count;
            ShowList(MatchScreen.RoundResult, MatchTexts.TitleRoundResult, ListAnimation.RoundResultDuration(count), elapsed =>
            {
                var rows = new List<Row>(count);
                for (int i = 0; i < count; i++)
                {
                    PlayerPlacement p = sorted[i];
                    float t = ListAnimation.RevealProgress(elapsed, count - 1 - i); // En alttaki ilk gelir.
                    rows.Add(new Row(p.Place, p.PlayerId, _boardMode ? MatchTexts.CoinsGained : MatchTexts.PointsGained,
                        ListAnimation.CountUp(RoundGain(p), t),
                        alpha: t > 0f ? 1f : 0f, scale: Mathf.Lerp(ListAnimation.RevealScale, 1f, ListAnimation.Ease(t))));
                }

                return rows;
            });
        }

        /// <summary>Genel skor tablosu: genel sıra ve toplam puan (animasyonsuz).</summary>
        public void ShowScoreboard(IReadOnlyList<MatchStanding> standings)
        {
            ShowScoreboard(standings, null);
        }

        /// <summary>
        /// Genel skor tablosu. Son turun sonucu verilirse animasyonlu açılır: önce tur öncesi sıra ve puanlar görünür,
        /// puanlar yeni değere sayar, sonra satırlar yeni sıraya geçer (yer değiştirenler büyük gelir).
        /// </summary>
        public void ShowScoreboard(IReadOnlyList<MatchStanding> standings, IReadOnlyList<PlayerPlacement> lastRound)
        {
            if (lastRound == null || lastRound.Count == 0)
            {
                ShowList(MatchScreen.Scoreboard, MatchTexts.TitleScoreboard, 0f, _ => StandingRows(standings));
                return;
            }

            List<ListAnimation.ScoreboardEntry> entries = ListAnimation.BuildScoreboard(standings, lastRound);
            ShowList(MatchScreen.Scoreboard, MatchTexts.TitleScoreboard, ListAnimation.ScoreboardDuration, elapsed =>
            {
                bool reordered = elapsed >= ListAnimation.ScoreboardReorderAt;
                float count = Mathf.Clamp01((elapsed - ListAnimation.HoldSeconds) / ListAnimation.CountSeconds);
                float pop = Mathf.Clamp01((elapsed - ListAnimation.ScoreboardReorderAt) / ListAnimation.PopSeconds);

                // OrderBy kararlıdır: eski sırada eşit olanlar yeni sıradaki dizilişini korur.
                IEnumerable<ListAnimation.ScoreboardEntry> ordered =
                    reordered ? entries : entries.OrderBy(entry => entry.OldPlace);

                var rows = new List<Row>(entries.Count);
                foreach (ListAnimation.ScoreboardEntry e in ordered)
                {
                    int points = reordered
                        ? e.NewTotal
                        : e.OldTotal + ListAnimation.CountUp(e.NewTotal - e.OldTotal, count);
                    float scale = reordered && e.PlaceChanged
                        ? Mathf.Lerp(ListAnimation.MoveScale, 1f, ListAnimation.Ease(pop))
                        : 1f;
                    rows.Add(new Row(reordered ? e.NewPlace : e.OldPlace, e.PlayerId, TotalKey, points, 1f, scale));
                }

                return rows;
            });
        }

        /// <summary>"Final Düellosu!" duyurusu: berabere kalan birinciler ve puanları.</summary>
        public void ShowTiebreaker(IReadOnlyList<MatchStanding> tiedPlayers)
        {
            if (CurrentScreen != MatchScreen.Tiebreaker)
            {
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.AnnounceSuddenDeath);
            }

            ShowList(MatchScreen.Tiebreaker, MatchTexts.TitleTiebreaker, 0f, _ => StandingRows(tiedPlayers));
        }

        /// <summary>Final: maç sonu sıralaması (1-2-3...) ve "Tekrar Oyna" / "Lobiye Dön".</summary>
        public void ShowFinal(IReadOnlyList<MatchStanding> standings)
        {
            if (CurrentScreen != MatchScreen.Final)
            {
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.Victory);
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.AnnounceWinner);
            }

            // İlk üç kürsüde (ad + puan); listede yalnızca 4. sıra kalır ki kürsüye yer açılsın.
            ShowList(MatchScreen.Final, MatchTexts.TitleFinal, 0f,
                _ => StandingRows(standings).FindAll(row => row.Place > FinalPodium.PodiumPlaces));
            ShowPodium(standings);

            // Gamepad ile de seçilebilsin: ilk düğme seçili gelir (seçiliyken sarı görünür).
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(playAgainButton.gameObject);
            }
        }

        /// <summary>Liste ekranını açar. <paramref name="frame"/>: geçen süreye göre satırları üretir; süre 0 ise animasyonsuz.</summary>
        private void ShowList(MatchScreen screen, string titleKey, float duration, Func<float, List<Row>> frame)
        {
            int count = frame(duration).Count;
            if (count > listRows.Length)
            {
                throw new ArgumentException($"En fazla {listRows.Length} satır gösterilebilir ({count} verildi).");
            }

            _listFrame = frame;
            _listDuration = duration;
            _listStart = Time.unscaledTime;

            Show(screen, () =>
            {
                listTitle.text = Text(titleKey);
                List<Row> rows = frame(ListElapsed());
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
                    listRows[i].alpha = row.Alpha;
                    listRows[i].rectTransform.localScale = Vector3.one * row.Scale;
                    if (listRows[i].TryGetComponent(out RowCard card))
                    {
                        card.SetPlace(row.Place);
                    }
                }

                playAgainLabel.text = Text(MatchTexts.PlayAgain);
                lobbyLabel.text = Text(MatchTexts.BackToLobby);
            });
        }

        private float ListElapsed() => Time.unscaledTime - _listStart;

        /// <summary>Final kürsüsü şu an görünüyor mu (testler için).</summary>
        public bool IsPodiumVisible => _podium != null && _podium.IsShowing;

        /// <summary>Kürsüdeki birincinin oyuncu kimliği (testler için).</summary>
        public int PodiumWinnerId => _podium != null ? _podium.WinnerId : 0;

        /// <summary>Kürsü sütunlarının sayısı (testler için).</summary>
        public int PodiumColumnCount => _podium != null ? _podium.ColumnCount : 0;

        private void ShowPodium(IReadOnlyList<MatchStanding> standings)
        {
            if (_podium == null)
            {
                var go = new GameObject("FinalPodium", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                _podium = go.AddComponent<FinalPodium>();
                _podium.Theme = hudTheme; // E4: başlık yazı tipi ve yuvarlak köşe.
            }

            // Kürsü, liste panelinin hemen üstünde durur.
            var panel = (RectTransform)listPanel.transform;
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            var canvasRect = (RectTransform)transform;
            var corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            float panelTop = canvasRect.InverseTransformPoint(corners[1]).y;

            _podium.transform.SetAsLastSibling();
            _podium.Show(standings,
                s => PlayerName(s.PlayerId) + "\n<size=70%>" + Text(TotalKey, s.TotalPoints) + "</size>",
                LobbyScreen.PlayerColors, panelTop + 16f);

            Action listRedraw = _redraw;
            _redraw = () =>
            {
                listRedraw();
                _podium.RefreshNames();
            };
        }

        private void HidePodium()
        {
            if (_podium != null)
            {
                _podium.Hide();
            }

            if (_awardsText != null)
            {
                _awardsText.gameObject.SetActive(false);
            }
        }

        private TMP_Text _awardsText;

        /// <summary>
        /// Final ekranının sağında "Maçın Yıldızları": en çok fırlatan, tutan, kurtulan ve tur kazanan (verilmeyen ödül yazılmaz).
        /// Final ekranı açıkken çağrılır; başka ekrana geçilince gizlenir.
        /// </summary>
        public void ShowAwards(IReadOnlyList<Award> awards)
        {
            if (awards == null || awards.Count == 0 || CurrentScreen != MatchScreen.Final)
            {
                if (_awardsText != null)
                {
                    _awardsText.gameObject.SetActive(false);
                }

                return;
            }

            if (_awardsText == null)
            {
                var go = new GameObject("MatchAwards", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
                rect.pivot = new Vector2(1f, 0.5f);
                rect.anchoredPosition = new Vector2(-40f, 40f);
                rect.sizeDelta = new Vector2(460f, 360f);
                var bg = go.AddComponent<UnityEngine.UI.Image>();
                bg.color = new Color(0.08f, 0.07f, 0.18f, 0.82f);
                bg.raycastTarget = false;
                var label = new GameObject("Text", typeof(RectTransform));
                var labelRect = (RectTransform)label.transform;
                labelRect.SetParent(rect, false);
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(20f, 16f);
                labelRect.offsetMax = new Vector2(-20f, -16f);
                _awardsText = label.AddComponent<TextMeshProUGUI>();
                _awardsText.fontSize = 28f;
                _awardsText.alignment = TextAlignmentOptions.TopLeft;
                _awardsText.raycastTarget = false;
            }

            var sb = new System.Text.StringBuilder();
            sb.Append("<size=120%><color=#FFD35A>").Append(Text(MatchTexts.AwardsTitle)).Append("</color></size>\n");
            foreach (Award award in awards)
            {
                sb.Append("\n<b>").Append(Text(MatchTexts.AwardName(award.Kind))).Append("</b>\n")
                  .Append(Text(MatchTexts.AwardLine, PlayerName(award.PlayerId), award.Value)).Append('\n');
            }

            _awardsText.text = sb.ToString();
            _awardsText.transform.parent.gameObject.SetActive(true);
            _awardsText.gameObject.SetActive(true);
            _awardsText.transform.parent.SetAsLastSibling();
        }

        /// <summary>Liste animasyonu sürüyor mu (testler için).</summary>
        public bool IsListAnimating => _listFrame != null && ListElapsed() < _listDuration;

        /// <summary>Liste animasyonunu atlayıp son hali hemen gösterir (testler için).</summary>
        public void SkipListAnimation()
        {
            _listStart = Time.unscaledTime - _listDuration - 1f;
            _redraw?.Invoke();
            _listFrame = null;
        }

        private void Show(MatchScreen screen, Action draw)
        {
            introPanel.SetActive(screen == MatchScreen.Intro);
            countdownText.gameObject.SetActive(screen == MatchScreen.Countdown);
            playingText.gameObject.SetActive(screen == MatchScreen.Playing);
            bool isList = screen == MatchScreen.RoundResult || screen == MatchScreen.Scoreboard ||
                          screen == MatchScreen.Tiebreaker || screen == MatchScreen.Final;
            listPanel.SetActive(isList);
            if (!isList)
            {
                _listFrame = null;
            }

            if (screen != MatchScreen.Final)
            {
                HidePodium();
            }

            if (screen != MatchScreen.Playing)
            {
                _eliminatedPlace = 0;
            }

            finalButtons.SetActive(screen == MatchScreen.Final);

            CurrentScreen = screen;
            _redraw = draw;
            draw();
        }

        private static List<Row> StandingRows(IReadOnlyList<MatchStanding> standings)
        {
            var sorted = new List<MatchStanding>(standings ?? throw new ArgumentNullException(nameof(standings)));
            sorted.Sort((a, b) => a.Place.CompareTo(b.Place));
            return sorted.ConvertAll(s => new Row(s.Place, s.PlayerId, TotalKey, s.TotalPoints));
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
            public readonly float Alpha;
            public readonly float Scale;

            public Row(int place, int playerId, string pointsKey, int points, float alpha = 1f, float scale = 1f)
            {
                Place = place;
                PlayerId = playerId;
                PointsKey = pointsKey;
                Points = points;
                Alpha = alpha;
                Scale = scale;
            }
        }
    }
}
