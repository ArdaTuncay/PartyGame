using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Player;
using Kaos.Progress;
using Kaos.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Ayar ekranı (F10.2, F10.4, F10.5): dil, ses, grafik ve tuş atama. Panel ortak arayüz prefab'larından açılışta
    /// koddan kurulur (menü ve oyun içi duraklatma aynı bileşeni kullanır). Her satır tek bir düğmedir: tıklayınca
    /// sıradaki değere geçer (gamepad ile de kullanılır). Değişiklik hemen kaydedilir ve uygulanır (GameSettings).
    /// Tuş atama, KaosControls'un bir kopyası üzerinde yapılır; sonuç ayar dosyasına yazılır, oyuncunun girdisi
    /// ayarlar değişince kendini günceller (PlayerInputReader).
    /// </summary>
    public sealed class SettingsMenu : MonoBehaviour
    {
        private enum Page
        {
            Closed,
            Main,
            Controls,
            Accessibility,
            Credits,
            Profile,
            Quests,
            Twitch,
            Language,
            LanguageConfirm,
        }

        private const float RowHeight = 54f;
        private const float RowSpacing = 8f;

        [SerializeField] private GameObject panelPrefab;
        [SerializeField] private GameObject titlePrefab;
        [SerializeField] private GameObject bodyPrefab;
        [SerializeField] private GameObject buttonPrefab;

        [Tooltip("Tuş atama için varsayılan girdi dosyası (KaosControls).")]
        [SerializeField] private InputActionAsset controls;

        private RectTransform _dim;
        private RectTransform _panel;
        private InputAction _cancel;
        private Page _page = Page.Closed;

        /// <summary>E4: ana sayfa sekmeleri (uzun tek liste yerine).</summary>
        private enum Tab
        {
            General,
            Audio,
            Video,
            Game,
        }

        private Tab _tab = Tab.General;
        private InputActionAsset _work;
        private InputActionRebindingExtensions.RebindingOperation _rebind;
        private int _selectedRow;
        private string _pendingLanguage;
        private float _saveAt = -1f;
        private readonly List<GameObject> _rows = new List<GameObject>();

        /// <summary>Ayar ekranı kapandı.</summary>
        public event Action Closed;

        public bool IsOpen => _page != Page.Closed;

        /// <summary>Son kapanış karesi: aynı Geri tuşuna tepki veren diğer ekranlar (duraklatma) bunu görüp yok sayar.</summary>
        public int LastCloseFrame { get; private set; } = -1;

        private void Awake()
        {
            if (panelPrefab == null || titlePrefab == null || bodyPrefab == null || buttonPrefab == null)
            {
                Debug.LogError("SettingsMenu: Inspector'da bağlanmamış prefab var.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            var module = FindFirstObjectByType<InputSystemUIInputModule>();
            _cancel = module != null && module.cancel != null ? module.cancel.action : null;
            if (_cancel != null)
            {
                _cancel.performed += OnCancel;
            }
        }

        private void OnDisable()
        {
            if (_cancel != null)
            {
                _cancel.performed -= OnCancel;
            }

            FlushSave();
            _rebind?.Dispose();
            _rebind = null;
        }

        /// <summary>Ayar ekranını ana sayfasıyla açar.</summary>
        public void Open()
        {
            if (!enabled || IsOpen)
            {
                return;
            }

            _selectedRow = 0;
            ShowPage(Page.Main);
        }

        /// <summary>Esc / B: tuş dinliyorsa vazgeçer, tuş sayfasındaysa ana sayfaya, ana sayfadaysa kapatır.</summary>
        public void Back()
        {
            if (_rebind != null)
            {
                _rebind.Cancel();
                return;
            }

            switch (_page)
            {
                case Page.Controls:
                case Page.Accessibility:
                case Page.Credits:
                case Page.Profile:
                case Page.Language:
                case Page.Twitch:
                    _selectedRow = 0;
                    ShowPage(Page.Main);
                    break;
                case Page.Quests:
                    _selectedRow = 0;
                    ShowPage(Page.Profile);
                    break;
                case Page.LanguageConfirm:
                    _selectedRow = 0;
                    ShowPage(Page.Language);
                    break;
                case Page.Main:
                    Close();
                    break;
            }
        }

        private void OnCancel(InputAction.CallbackContext _)
        {
            if (IsOpen)
            {
                Back();
            }
        }

        private void Update()
        {
            // Ses çubuğu sürüklenirken her karede dosyaya yazılmaz: bırakıldıktan kısa süre sonra kaydedilir.
            if (_saveAt >= 0f && Time.unscaledTime >= _saveAt)
            {
                FlushSave();
            }
        }

        private void FlushSave()
        {
            if (_saveAt >= 0f)
            {
                _saveAt = -1f;
                GameSettings.Save();
            }
        }

        private void Close()
        {
            FlushSave();
            _page = Page.Closed;
            LastCloseFrame = Time.frameCount;
            if (_dim != null)
            {
                _dim.gameObject.SetActive(false);
            }

            Closed?.Invoke();
        }

        private void ShowPage(Page page)
        {
            _page = page;
            EnsureBuilt();
            _dim.gameObject.SetActive(true);
            _dim.SetAsLastSibling();

            for (int i = _panel.childCount - 1; i >= 0; i--)
            {
                Destroy(_panel.GetChild(i).gameObject);
            }

            _rows.Clear();
            switch (page)
            {
                case Page.Main:
                    BuildMain();
                    break;
                case Page.Language:
                    BuildLanguage();
                    break;
                case Page.LanguageConfirm:
                    BuildLanguageConfirm();
                    break;
                case Page.Accessibility:
                    BuildAccessibility();
                    break;
                case Page.Credits:
                    BuildCredits();
                    break;
                case Page.Profile:
                    BuildProfile();
                    break;
                case Page.Quests:
                    BuildQuests();
                    break;
                case Page.Twitch:
                    BuildTwitch();
                    break;
                default:
                    BuildControls();
                    break;
            }

            if (EventSystem.current != null && _rows.Count > 0)
            {
                EventSystem.current.SetSelectedGameObject(_rows[Mathf.Clamp(_selectedRow, 0, _rows.Count - 1)]);
            }
        }

        // ---------------- Ana sayfa ----------------

        private void BuildMain()
        {
            SettingsData s = GameSettings.Current;
            AddTitle(UiText.Get(SettingsTexts.Title));
            AddTabBar();
            switch (_tab)
            {
                case Tab.Audio:
                    AddSliderRow(SettingsTexts.Master, () => s.masterVolume, v => s.masterVolume = v);
                    AddSliderRow(SettingsTexts.Music, () => s.musicVolume, v => s.musicVolume = v);
                    AddSliderRow(SettingsTexts.Sfx, () => s.sfxVolume, v => s.sfxVolume = v);
                    break;
                case Tab.Video:
                    BuildVideoRows(s);
                    break;
                case Tab.Game:
                    ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Controls), () => { _selectedRow = 0; ShowPage(Page.Controls); }), UiIcons.Gamepad);
                    ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Accessibility), () => { _selectedRow = 0; ShowPage(Page.Accessibility); }), UiIcons.Tune);
                    AddRow(UiText.Get(SettingsTexts.Region, UiText.Get(PhotonRegions.NameKey(s.quickPlayRegion))),
                        () => { s.quickPlayRegion = PhotonRegions.Next(s.quickPlayRegion); Apply(); });
                    break;
                default:
                    ButtonIcon.Attach(AddRow(UiText.Get(ProfileTexts.Open, ProfileService.Current.Level), () => { _selectedRow = 0; ShowPage(Page.Profile); }), UiIcons.Person);

                    // Dil: tıklayınca dil listesi açılır; seçim onaydan sonra uygulanır.
                    ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Language, LanguageName(GameSettings.CurrentLanguage())), () => { _selectedRow = 0; ShowPage(Page.Language); }), UiIcons.Language);
                    ButtonIcon.Attach(AddRow(UiText.Get(StreamTexts.Title), () => { _selectedRow = 0; ShowPage(Page.Twitch); }), UiIcons.Tv);
                    ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Credits), () => { _selectedRow = 0; ShowPage(Page.Credits); }), UiIcons.Info);
                    break;
            }

            ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Back), Close), UiIcons.Back);
        }

        private static readonly (Tab Tab, string Key)[] Tabs =
        {
            (Tab.General, SettingsTexts.TabGeneral), (Tab.Audio, SettingsTexts.TabAudio),
            (Tab.Video, SettingsTexts.TabVideo), (Tab.Game, SettingsTexts.TabGame),
        };

        /// <summary>Sekme çubuğu: seçili sekme sarı ve koyu yazılı; sekme düğmeleri satır listesinin başındadır (odak korunur).</summary>
        private void AddTabBar()
        {
            var bar = new GameObject("TabBar", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            bar.transform.SetParent(_panel, false);
            LayoutElement barSize = bar.GetComponent<LayoutElement>();
            barSize.minHeight = barSize.preferredHeight = RowHeight;
            barSize.preferredWidth = 780f; // Dört sekme adı (uzun dillerde de) okunur boyda kalsın.
            var layout = bar.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;

            foreach ((Tab tab, string key) in Tabs)
            {
                Tab captured = tab;
                GameObject go = Instantiate(buttonPrefab, bar.transform);
                TMP_Text label = go.GetComponentInChildren<TMP_Text>(true);
                label.text = UiText.Get(key);
                if (!go.TryGetComponent(out LayoutElement size))
                {
                    size = go.AddComponent<LayoutElement>();
                }

                size.minWidth = size.preferredWidth = 0f; // Sekmeler paneli genişletmez, satır genişliğini paylaşır.
                size.flexibleWidth = 1f;
                var button = go.GetComponent<Button>();
                if (tab == _tab)
                {
                    ColorBlock colors = button.colors;
                    colors.normalColor = colors.highlightedColor;
                    button.colors = colors;
                    label.color = ButtonJuice.DarkText;
                    if (go.TryGetComponent(out ButtonJuice juice))
                    {
                        juice.KeepTextColor = true;
                        juice.PinnedTextColor = ButtonJuice.DarkText;
                    }
                }

                int row = _rows.Count;
                button.onClick.AddListener(() =>
                {
                    _selectedRow = row;
                    _tab = captured;
                    ShowPage(Page.Main);
                });
                _rows.Add(go);
            }

            // Sekmelerle içerik arasında küçük boşluk.
            var gap = new GameObject("TabGap", typeof(RectTransform), typeof(LayoutElement));
            gap.transform.SetParent(_panel, false);
            gap.GetComponent<LayoutElement>().minHeight = 10f;
        }

        private void BuildVideoRows(SettingsData s)
        {
            AddRow(UiText.Get(s.fullscreen ? SettingsTexts.FullscreenOn : SettingsTexts.FullscreenOff), () => { s.fullscreen = !s.fullscreen; Apply(); });
            AddRow(UiText.Get(s.vSync ? SettingsTexts.VSyncOn : SettingsTexts.VSyncOff), () => { s.vSync = !s.vSync; Apply(); });

            string[] qualityNames = QualitySettings.names;
            int quality = s.quality >= 0 ? s.quality : QualitySettings.GetQualityLevel();
            AddRow(UiText.Get(SettingsTexts.Quality, qualityNames.Length > 0 ? qualityNames[Mathf.Clamp(quality, 0, qualityNames.Length - 1)] : "-"),
                () => { s.quality = SettingsMath.NextIndex(quality, qualityNames.Length); Apply(); });

            List<(int Width, int Height)> resolutions = SettingsMath.DistinctResolutions(
                Screen.resolutions.Select(r => (r.width, r.height)));
            int current = SettingsMath.IndexOfResolution(resolutions, s.resolutionWidth > 0 ? s.resolutionWidth : Screen.width,
                s.resolutionWidth > 0 ? s.resolutionHeight : Screen.height);
            string resolutionLabel = resolutions.Count > 0 ? $"{resolutions[current].Width}x{resolutions[current].Height}" : $"{Screen.width}x{Screen.height}";
            AddRow(UiText.Get(SettingsTexts.Resolution, resolutionLabel), () =>
            {
                if (resolutions.Count == 0)
                {
                    return;
                }

                (int w, int h) = resolutions[SettingsMath.NextIndex(current, resolutions.Count)];
                s.resolutionWidth = w;
                s.resolutionHeight = h;
                Apply();
            });
        }

        // ---------------- Profil ve istatistikler (F16.4) ----------------

        private void BuildProfile()
        {
            ProfileData p = ProfileService.Current;
            (int level, int xpInto, int xpNeeded) = ProgressRules.Progress(p.totalXp);
            AddTitle(UiText.Get(ProfileTexts.Title));
            AddText(UiText.Get(ProfileTexts.Level, level));
            AddText(xpNeeded > 0 ? UiText.Get(ProfileTexts.Xp, xpInto, xpNeeded) : UiText.Get(ProfileTexts.XpMax, p.totalXp));
            AddText(UiText.Get(ProfileTexts.Matches, p.matchesPlayed, p.matchesWon));
            AddText(UiText.Get(ProfileTexts.Rounds, p.roundsPlayed, p.roundsWon));
            AddText(UiText.Get(ProfileTexts.Streak, p.bestMatchWinStreak));

            // En çok kazanılan mini oyunlar (galibiyet / oynanan), en çoktan başlayarak ilk 5.
            var best = p.minigames.Where(m => m.played > 0).OrderByDescending(m => m.won).ThenByDescending(m => m.played).Take(5).ToList();
            if (best.Count > 0)
            {
                AddText(UiText.Get(ProfileTexts.BestMinigames));
                foreach (MinigameStat m in best)
                {
                    AddText(UiText.Get(ProfileTexts.MinigameLine, UiText.Get("minigame." + m.id + ".name"), m.won, m.played));
                }
            }

            // Unvan, zafer pozu ve rozetler (geliştirme paketi).
            string titleName = string.IsNullOrEmpty(p.title) || Badges.TitleIndex(p) == 0 ? UiText.Get(BadgeTexts.NoTitle) : UiText.Get("badge." + p.title);
            AddRow(UiText.Get(BadgeTexts.Title, titleName), () =>
            {
                Badges.CycleTitle(p);
                ProfileService.Save();
                ShowPage(Page.Profile);
            });
            int pose = Mathf.Clamp(p.victoryPose, 0, Badges.VictoryPoseEmotes.Length - 1);
            AddRow(UiText.Get(BadgeTexts.VictoryPose, UiText.Get(EmoteWheel.NameKeys[Badges.VictoryPoseEmotes[pose] - 1])), () =>
            {
                p.victoryPose = (pose + 1) % Badges.VictoryPoseEmotes.Length;
                ProfileService.Save();
                ShowPage(Page.Profile);
            });
            AddText(UiText.Get(BadgeTexts.Header, Badges.Unlocked(p).Count(), Badges.All.Length));
            foreach (BadgeDefinition badge in Badges.All)
            {
                bool open = Badges.IsUnlocked(p, badge);
                AddText((open ? "<color=#8CFF8C>" : "<alpha=#88>") + UiText.Get(badge.NameKey) + " — " +
                        UiText.Get(badge.DescriptionKey, badge.Target) + "  (" + Mathf.Min(badge.Progress(p), badge.Target) + "/" + badge.Target + ")" +
                        (open ? "</color>" : string.Empty));
            }

            ButtonIcon.Attach(AddRow(UiText.Get(QuestTexts.Title), () => { _selectedRow = 0; ShowPage(Page.Quests); }), UiIcons.Star);
            ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Back), () => { _selectedRow = 0; ShowPage(Page.Main); }), UiIcons.Back);
        }

        // ---------------- Twitch izleyici oylaması (C2) ----------------

        private void BuildTwitch()
        {
            SettingsData s = GameSettings.Current;
            AddTitle(UiText.Get(StreamTexts.Title));
            AddText(UiText.Get(StreamTexts.Help));
            AddRow(UiText.Get(s.twitchVoting ? StreamTexts.On : StreamTexts.Off), () => { s.twitchVoting = !s.twitchVoting; Apply(); });
            AddInput(UiText.Get(StreamTexts.ChannelPlaceholder), s.twitchChannel, value =>
            {
                s.twitchChannel = (value ?? string.Empty).Trim();
                Apply();
            });
            AddText(UiText.Get(StreamTexts.StatusKey(Kaos.Streaming.TwitchVoting.Status)));
            ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Back), () => { _selectedRow = 0; ShowPage(Page.Main); }), UiIcons.Back);
        }

        /// <summary>Tek satırlık yazı alanı (Twitch kanal adı). Enter ya da odaktan çıkınca kaydeder.</summary>
        private void AddInput(string placeholder, string value, Action<string> onSubmit)
        {
            GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.transform.SetParent(_panel, false);
            var size = go.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = RowHeight;
            var field = go.GetComponent<TMP_InputField>();
            TMP_Text sample = bodyPrefab.GetComponentInChildren<TMP_Text>(true);
            foreach (TMP_Text t in go.GetComponentsInChildren<TMP_Text>(true))
            {
                if (sample != null)
                {
                    t.font = sample.font;
                }

                t.fontSize = 26f;
                t.alignment = TextAlignmentOptions.Center;
            }

            field.characterLimit = 40;
            field.text = value ?? string.Empty;
            if (field.placeholder is TMP_Text hint)
            {
                hint.text = placeholder;
            }

            field.onEndEdit.AddListener(v => onSubmit(v));
            _rows.Add(go);
        }

        // ---------------- Görevler ve sezon (B4) ----------------

        private void BuildQuests()
        {
            ProfileService.RefreshQuests();
            ProfileData p = ProfileService.Current;
            AddTitle(UiText.Get(QuestTexts.Title));
            AddText(UiText.Get(QuestTexts.Daily));
            foreach (QuestSlot slot in p.dailyQuests)
            {
                AddText(QuestLine(slot));
            }

            AddText(UiText.Get(QuestTexts.Weekly));
            foreach (QuestSlot slot in p.weeklyQuests)
            {
                AddText(QuestLine(slot));
            }

            int season = QuestBook.SeasonIndex(ProfileService.Now);
            AddText(UiText.Get(QuestTexts.SeasonLine, UiText.Get(QuestTexts.SeasonName(season)), p.seasonPoints));
            Kaos.Cosmetics.CosmeticCatalog catalog = Kaos.Cosmetics.CosmeticService.Catalog;
            if (catalog != null)
            {
                var thresholds = new System.Collections.Generic.List<int>();
                foreach (Kaos.Cosmetics.CosmeticItem item in catalog.Items)
                {
                    if (item.unlock == Kaos.Cosmetics.CosmeticUnlock.Season && item.season == season)
                    {
                        thresholds.Add(item.value);
                    }
                }

                AddSeasonBar(p.seasonPoints, thresholds);

                foreach (Kaos.Cosmetics.CosmeticItem item in catalog.Items)
                {
                    if (item.unlock == Kaos.Cosmetics.CosmeticUnlock.Season && item.season == season)
                    {
                        AddText(p.OwnsCosmetic(item.id)
                            ? "<color=#8CFF8C>" + UiText.Get(QuestTexts.SeasonItemOwned, UiText.Get(item.NameKey)) + "</color>"
                            : "• " + UiText.Get(QuestTexts.SeasonItem, UiText.Get(item.NameKey), item.value));
                    }
                }
            }

            ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Back), () => { _selectedRow = 0; ShowPage(Page.Profile); }), UiIcons.Back);
        }

        /// <summary>Sezon ilerleme çubuğu: dolu kısım puan, ince çizgiler parçaların açıldığı eşikler.</summary>
        private void AddSeasonBar(int points, System.Collections.Generic.List<int> thresholds)
        {
            float fraction = QuestBook.SeasonFraction(points, thresholds);
            int max = 0;
            foreach (int t in thresholds)
            {
                max = Mathf.Max(max, t);
            }

            RectTransform holder = new GameObject("SeasonBar", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
            holder.SetParent(_panel, false);
            LayoutElement size = holder.GetComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 26f;

            RectTransform back = NewImage("Back", holder, new Color(0.32f, 0.33f, 0.45f, 1f));
            back.anchorMin = new Vector2(0.04f, 0.15f);
            back.anchorMax = new Vector2(0.96f, 0.85f);
            back.offsetMin = back.offsetMax = Vector2.zero;

            RectTransform fill = NewImage("Fill", back, new Color(1f, 0.83f, 0.35f, 1f));
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(fraction, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;

            if (max > 0)
            {
                foreach (int t in thresholds)
                {
                    RectTransform tick = NewImage("Tick", back, new Color(0f, 0f, 0f, 0.55f));
                    float x = t / (float)max;
                    tick.anchorMin = new Vector2(x, 0f);
                    tick.anchorMax = new Vector2(x, 1f);
                    tick.sizeDelta = new Vector2(3f, 0f);
                    tick.anchoredPosition = Vector2.zero;
                }
            }
        }

        private static string QuestLine(QuestSlot slot)
        {
            QuestDefinition q = QuestBook.Find(slot.id);
            if (q == null)
            {
                return string.Empty;
            }

            string text = UiText.Get(q.TextKey, q.Target);
            string state = slot.rewarded
                ? "<color=#8CFF8C>" + UiText.Get(QuestTexts.Done) + "</color>"
                : UiText.Get(QuestTexts.Progress, slot.progress, q.Target);
            return text + "  ·  " + state + "  ·  " + UiText.Get(QuestTexts.Reward, q.Gold);
        }

        // ---------------- Erişilebilirlik (F17) ----------------

        // ---------------- Emeği geçenler ve lisanslar ----------------

        /// <summary>
        /// Krediler: oyunda kullanılan ücretsiz paketler, fontlar ve müzikler (OFL font lisansı oyunla birlikte anılmasını ister).
        /// Liste Resources/Credits.txt dosyasındadır (özel adlar çevrilmez); başlıklar çeviri tablosundandır.
        /// </summary>
        private void BuildCredits()
        {
            AddTitle(UiText.Get(SettingsTexts.Credits));
            AddText(UiText.Get(SettingsTexts.CreditsIntro));
            TextAsset credits = Resources.Load<TextAsset>("Credits");
            if (credits != null)
            {
                AddText("<size=75%>" + credits.text.Trim() + "</size>");
            }

            ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Back), () => { _selectedRow = 0; ShowPage(Page.Main); }), UiIcons.Back);
        }

        private void BuildAccessibility()
        {
            SettingsData s = GameSettings.Current;
            AddTitle(UiText.Get(SettingsTexts.Accessibility));
            AddRow(UiText.Get(s.colorblindColors ? SettingsTexts.ColorblindOn : SettingsTexts.ColorblindOff),
                () => { s.colorblindColors = !s.colorblindColors; Apply(); });
            AddRow(UiText.Get(s.reduceMotion ? SettingsTexts.ReduceMotionOn : SettingsTexts.ReduceMotionOff),
                () => { s.reduceMotion = !s.reduceMotion; Apply(); });
            AddRow(UiText.Get(SettingsTexts.UiScale, Mathf.RoundToInt(s.uiScale * 100f)),
                () => { s.uiScale = UiScaleApplier.NextScale(s.uiScale); Apply(); });
            AddRow(UiText.Get(s.afkWarning ? SettingsTexts.AfkWarningOn : SettingsTexts.AfkWarningOff),
                () => { s.afkWarning = !s.afkWarning; Apply(); });
            AddRow(UiText.Get(s.momentReplay ? SettingsTexts.ReplayOn : SettingsTexts.ReplayOff),
                () => { s.momentReplay = !s.momentReplay; Apply(); });
            ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Back), () => { _selectedRow = 0; ShowPage(Page.Main); }), UiIcons.Back);
        }

        // ---------------- Dil seçimi ----------------

        private void BuildLanguage()
        {
            AddTitle(UiText.Get(SettingsTexts.LanguagePickTitle));
            string current = GameSettings.CurrentLanguage();
            int currentRow = 0;
            foreach (string code in GameSettings.AvailableLanguages())
            {
                string captured = code;
                string name = LanguageName(code);
                if (code == current)
                {
                    currentRow = _rows.Count;
                    name = UiText.Get(SettingsTexts.LanguageCurrent, name);
                }

                AddRow(name, () => OnLanguagePicked(captured));
            }

            ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Back), () => { _selectedRow = 0; ShowPage(Page.Main); }), UiIcons.Back);
            _selectedRow = currentRow; // Açılınca seçili dil üstünde durur.
        }

        private void OnLanguagePicked(string code)
        {
            _selectedRow = 0;
            if (code == GameSettings.CurrentLanguage())
            {
                ShowPage(Page.Main);
                return;
            }

            _pendingLanguage = code;
            ShowPage(Page.LanguageConfirm);
        }

        private void BuildLanguageConfirm()
        {
            AddTitle(UiText.Get(SettingsTexts.LanguageConfirmTitle));
            AddText(UiText.Get(SettingsTexts.LanguageConfirmBody, LanguageName(_pendingLanguage)));
            // İlk seçili "Vazgeç": yanlışlıkla dil değişmesin.
            ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Cancel), () => { _selectedRow = 0; ShowPage(Page.Language); }), UiIcons.Close);
            AddRow(UiText.Get(SettingsTexts.Confirm), () =>
            {
                GameSettings.Current.language = _pendingLanguage;
                GameSettings.Save();
                _selectedRow = 0;
                ShowPage(Page.Main);
            });
        }

        // ---------------- Ses çubuğu ----------------

        /// <summary>"Etiket: %70" yazısı ve sürüklenen çubuk. Değer anında uygulanır, kısa süre sonra kaydedilir.</summary>
        private void AddSliderRow(string labelKey, Func<float> get, Action<float> set)
        {
            var row = new GameObject("SliderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(_panel, false);
            var rowSize = row.GetComponent<LayoutElement>();
            rowSize.minHeight = rowSize.preferredHeight = RowHeight;
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            GameObject labelGo = Instantiate(bodyPrefab, row.transform);
            TMP_Text label = labelGo.GetComponentInChildren<TMP_Text>(true);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            if (!labelGo.TryGetComponent(out LayoutElement labelSize))
            {
                labelSize = labelGo.AddComponent<LayoutElement>();
            }

            labelSize.minWidth = labelSize.preferredWidth = 300f;
            labelSize.flexibleWidth = 0f;
            // Etiket tek satırda kalır; uzun dillerde (Almanca) taşmak yerine küçülür.
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = Mathf.Min(18f, label.fontSize);
            label.enableAutoSizing = true;
            label.text = UiText.Get(labelKey, SettingsMath.ToPercent(get()));

            Slider slider = CreateSlider(row.transform);
            slider.SetValueWithoutNotify(get());
            slider.onValueChanged.AddListener(value =>
            {
                set(value);
                label.text = UiText.Get(labelKey, SettingsMath.ToPercent(value));
                GameSettings.ApplyAudioNow();
                _saveAt = Time.unscaledTime + 0.4f;
            });

            // Çubuk seçilince (fare/gamepad) bu satır "seçili satır" sayılsın; sayfa yenilenince odak orada kalır.
            int rowIndex = _rows.Count;
            _rows.Add(slider.gameObject);
            slider.gameObject.AddComponent<RowSelectNotifier>().Selected = () => _selectedRow = rowIndex;
        }

        private static Slider CreateSlider(Transform parent)
        {
            var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var size = go.GetComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 300f;
            size.flexibleWidth = 0f;

            RectTransform background = NewImage("Background", go.transform, new Color(0.2f, 0.22f, 0.3f, 1f));
            background.anchorMin = new Vector2(0f, 0.5f);
            background.anchorMax = new Vector2(1f, 0.5f);
            background.offsetMin = new Vector2(0f, -7f);
            background.offsetMax = new Vector2(0f, 7f);

            var fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(go.transform, false);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.offsetMin = new Vector2(12f, -7f);
            fillArea.offsetMax = new Vector2(-12f, 7f);
            RectTransform fill = NewImage("Fill", fillArea, new Color(1f, 0.83f, 0.35f, 1f));
            fill.sizeDelta = new Vector2(10f, 0f);

            var handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(go.transform, false);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(12f, 0f);
            handleArea.offsetMax = new Vector2(-12f, 0f);
            RectTransform handle = NewImage("Handle", handleArea, Color.white);
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(0f, 1f);
            handle.sizeDelta = new Vector2(24f, 0f);

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            ColorBlock colors = slider.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.9f, 0.6f);
            colors.selectedColor = new Color(1f, 0.83f, 0.35f); // Gamepad/klavye seçimi belli olsun.
            colors.pressedColor = new Color(1f, 0.83f, 0.35f);
            slider.colors = colors;
            return slider;
        }

        private static RectTransform NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return (RectTransform)go.transform;
        }

        /// <summary>Çubuk seçilince bunu ayar ekranına bildirir.</summary>
        private sealed class RowSelectNotifier : MonoBehaviour, ISelectHandler
        {
            public Action Selected;

            public void OnSelect(BaseEventData eventData) => Selected?.Invoke();
        }

        private void Apply()
        {
            GameSettings.Save();
            ShowPage(_page); // Yazıları yenile; seçili satır korunur.
        }

        private static string LanguageName(string code)
        {
            return string.IsNullOrEmpty(code) ? "-" : UiText.Get(SettingsTexts.LanguageNamePrefix + code);
        }

        // ---------------- Tuş atama ----------------

        private void BuildControls()
        {
            EnsureWorkCopy();
            AddTitle(UiText.Get(SettingsTexts.Controls));
            AddText(UiText.Get(SettingsTexts.Keyboard));
            AddBindingRow(SettingsTexts.MoveUp, InputActionNames.Move, "Keyboard", "up");
            AddBindingRow(SettingsTexts.MoveDown, InputActionNames.Move, "Keyboard", "down");
            AddBindingRow(SettingsTexts.MoveLeft, InputActionNames.Move, "Keyboard", "left");
            AddBindingRow(SettingsTexts.MoveRight, InputActionNames.Move, "Keyboard", "right");
            AddBindingRow(SettingsTexts.Jump, InputActionNames.Jump, "Keyboard", null);
            AddBindingRow(SettingsTexts.Grab, InputActionNames.Grab, "Keyboard", null);
            AddText(UiText.Get(SettingsTexts.Gamepad));
            AddBindingRow(SettingsTexts.Jump, InputActionNames.Jump, "Gamepad", null);
            AddBindingRow(SettingsTexts.Grab, InputActionNames.Grab, "Gamepad", null);
            AddRow(UiText.Get(SettingsTexts.Reset), ResetBindings);
            ButtonIcon.Attach(AddRow(UiText.Get(SettingsTexts.Back), () => { _selectedRow = 0; ShowPage(Page.Main); }), UiIcons.Back);
        }

        private void EnsureWorkCopy()
        {
            if (_work == null && controls != null)
            {
                _work = Instantiate(controls);
            }

            if (_work == null)
            {
                return;
            }

            string json = GameSettings.Current.bindingOverrides;
            _work.RemoveAllBindingOverrides();
            if (!string.IsNullOrEmpty(json))
            {
                _work.LoadBindingOverridesFromJson(json);
            }
        }

        private void AddBindingRow(string labelKey, string actionName, string group, string compositePart)
        {
            InputAction action = _work != null ? _work.FindAction($"{InputActionNames.GameplayMap}/{actionName}") : null;
            int index = action != null ? FindBinding(action, group, compositePart) : -1;
            if (index < 0)
            {
                return;
            }

            string key = action.GetBindingDisplayString(index);
            AddRow(UiText.Get(SettingsTexts.BindingRow, UiText.Get(labelKey), key), () => StartRebind(action, index));
        }

        private static int FindBinding(InputAction action, string group, string compositePart)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding b = action.bindings[i];
                bool inGroup = b.groups != null && b.groups.Contains(group);
                if (compositePart != null ? b.isPartOfComposite && b.name == compositePart && inGroup
                                          : !b.isComposite && !b.isPartOfComposite && inGroup && b.effectivePath.Length > 0)
                {
                    // Tuş atama yalnızca düğme/tuş ister: analog çubuk (sol çubuk) atlanır.
                    if (compositePart == null && b.effectivePath.EndsWith("Stick", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    return i;
                }
            }

            return -1;
        }

        private void StartRebind(InputAction action, int index)
        {
            if (_rebind != null)
            {
                return;
            }

            // Dinleme sırasında satır yazısı "Bir tuşa bas..." olur.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            {
                TMP_Text label = EventSystem.current.currentSelectedGameObject.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = UiText.Get(SettingsTexts.PressKey);
                }
            }

            action.Disable();
            _rebind = action.PerformInteractiveRebinding(index)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f)
                .OnComplete(op =>
                {
                    FinishRebind();
                    GameSettings.Current.bindingOverrides = _work.SaveBindingOverridesAsJson();
                    GameSettings.Save();
                    ShowPage(Page.Controls);
                })
                .OnCancel(op =>
                {
                    FinishRebind();
                    ShowPage(Page.Controls);
                });
            _rebind.Start();
        }

        private void FinishRebind()
        {
            _rebind?.Dispose();
            _rebind = null;
        }

        private void ResetBindings()
        {
            GameSettings.Current.bindingOverrides = string.Empty;
            GameSettings.Save();
            ShowPage(Page.Controls);
        }

        // ---------------- Yardımcılar ----------------

        private void AddTitle(string text) => Instantiate(titlePrefab, _panel).GetComponentInChildren<TMP_Text>(true).text = text;

        private void AddText(string text) => Instantiate(bodyPrefab, _panel).GetComponentInChildren<TMP_Text>(true).text = text;

        private GameObject AddRow(string label, Action onClick)
        {
            GameObject go = Instantiate(buttonPrefab, _panel);
            go.GetComponentInChildren<TMP_Text>(true).text = label;
            if (!go.TryGetComponent(out LayoutElement size))
            {
                size = go.AddComponent<LayoutElement>();
            }

            size.minHeight = size.preferredHeight = RowHeight; // Çok satırlı sayfalar 1080p'ye sığsın.
            int row = _rows.Count;
            go.GetComponent<Button>().onClick.AddListener(() =>
            {
                _selectedRow = row;
                onClick();
            });
            _rows.Add(go);
            return go;
        }

        private void EnsureBuilt()
        {
            if (_dim != null)
            {
                return;
            }

            var go = new GameObject("SettingsDim", typeof(RectTransform), typeof(Image));
            _dim = (RectTransform)go.transform;
            _dim.SetParent(transform, false);
            _dim.anchorMin = Vector2.zero;
            _dim.anchorMax = Vector2.one;
            _dim.offsetMin = _dim.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0.06f, 0.03f, 0.15f, 0.82f); // Mor tonlu yarı saydam perde.

            GameObject panel = Instantiate(panelPrefab, _dim);
            _panel = (RectTransform)panel.transform;
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(0.5f, 0.5f);
            _panel.anchoredPosition = Vector2.zero;
            if (panel.TryGetComponent(out VerticalLayoutGroup layout))
            {
                layout.spacing = RowSpacing;
            }
        }
    }
}
