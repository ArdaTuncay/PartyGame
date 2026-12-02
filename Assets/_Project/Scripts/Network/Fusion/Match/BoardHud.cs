using Kaos.Audio;
using Kaos.Board;
using Kaos.Match;
using Kaos.Player;
using Kaos.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Kaos Turnuvası masa arayüzü (B1): köşelerde oyuncu kartları (yıldız, altın, zar sırası; sırası gelen vurgulu),
    /// ortada zar, altta yönlendirme (zar at / yol seç / yıldız al?) ve kalan süre, üstte olay duyurusu.
    /// Kodla kurulur (tema dosyasından yazı tipi, köşe ve renkler); yalnızca <see cref="BoardDirector"/>'ın ağ alanlarını okur.
    /// </summary>
    public sealed class BoardHud : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [Tooltip("Olay duyurusunun ekranda kalma süresi (sn).")]
        [SerializeField] private float toastSeconds = 2.4f;

        private static readonly Color Good = new Color(0.55f, 1f, 0.55f);
        private static readonly Color Bad = new Color(1f, 0.5f, 0.5f);
        private static readonly Color ChaosTint = new Color(1f, 0.75f, 0.3f);
        private static readonly Color Gold = new Color(1f, 0.83f, 0.35f);

        private Card[] _cards;
        private TMP_Text _title;
        private RectTransform _dicePanel;
        private TMP_Text _dice;
        private RectTransform _promptPanel;
        private TMP_Text _promptLine;
        private TMP_Text _promptHint;
        private RectTransform _toastPanel;
        private TMP_Text _toast;
        private TMP_Text _banner;
        private float _toastUntil;
        private int _shownEventSerial = -1;
        private int _shownDice;
        private float _diceSpin;
        private bool _wasActive;
        private BoardPhase _lastPhase;
        private int _lastPlayer;

        private sealed class Card
        {
            public RectTransform Root;
            public Image Background;
            public TMP_Text Name;
            public TMP_Text Stars;
            public TMP_Text Coins;
            public TMP_Text Items;
            public Image Swatch;
            public TMP_Text Order;
            public TMP_Text Delta;
            public float DeltaUntil;
            public int ShownCoins = int.MinValue;
            public int ShownStars;
        }

        private void Start()
        {
            Build();
        }

        // ---------------- Kurulum ----------------

        private void Build()
        {
            var canvasGo = new GameObject("BoardHudCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5; // Maç ekranları (tanıtım vb.) bunun üstünde kalsın.
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGo.transform;

            _title = Label(root, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1000f, 60f), 40f, true);

            _cards = new Card[BoardDirector.MaxSlots];
            Vector2[] anchors = { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f) };
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i] = BuildCard(root, anchors[i], i);
            }

            _dicePanel = Panel(root, "Dice", new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(150f, 150f), new Color(1f, 1f, 1f, 0.95f));
            _dice = Label(_dicePanel, "Number", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 150f), 96f, true);
            _dice.color = new Color(0.15f, 0.15f, 0.2f);

            _promptPanel = Panel(root, "Prompt", new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(900f, 150f), PanelColor());
            _promptLine = Label(_promptPanel, "Line", new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(860f, 60f), 38f, true);
            _promptHint = Label(_promptPanel, "Hint", new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(860f, 50f), 28f, false);

            // Duyuru koyu bir şeridin içinde: açık renkli masa zemininde de okunsun.
            _toastPanel = Panel(root, "ToastPanel", new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(900f, 110f),
                new Color(0.05f, 0.06f, 0.1f, 0.82f));
            _toast = Label(_toastPanel, "Toast", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 110f), 52f, true);
            _toast.outlineWidth = 0.15f;
            _toast.outlineColor = new Color(0f, 0f, 0f, 0.8f);

            _banner = Label(root, "Banner", new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1600f, 160f), 84f, true);
            _banner.outlineWidth = 0.25f;
            _banner.outlineColor = new Color(0f, 0f, 0f, 0.85f);
            _banner.color = Gold;
        }

        private Card BuildCard(RectTransform root, Vector2 anchor, int slot)
        {
            Vector2 size = new Vector2(380f, 158f);
            Vector2 inward = new Vector2(anchor.x < 0.5f ? 1f : -1f, anchor.y < 0.5f ? 1f : -1f);
            Vector2 pos = new Vector2(inward.x * (size.x * 0.5f + 28f), inward.y * (size.y * 0.5f + (anchor.y > 0.5f ? 100f : 28f)));
            var card = new Card();
            card.Root = Panel(root, $"Card_{slot}", anchor, pos, size, PanelColor());
            card.Background = card.Root.GetComponent<Image>();

            Color color = LobbyScreen.PlayerColors[slot % LobbyScreen.PlayerColors.Length];
            RectTransform swatch = Panel(card.Root, "Color", new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(22f, 128f), color);
            swatch.SetAsLastSibling();
            card.Swatch = swatch.GetComponent<Image>();

            card.Order = Label(card.Root, "Order", new Vector2(1f, 1f), new Vector2(-34f, -30f), new Vector2(60f, 40f), 28f, true);
            card.Order.color = new Color(1f, 1f, 1f, 0.6f);
            card.Name = Label(card.Root, "Name", new Vector2(0f, 1f), new Vector2(200f, -32f), new Vector2(300f, 44f), 32f, true);
            card.Name.alignment = TextAlignmentOptions.Left;
            card.Stars = Label(card.Root, "Stars", new Vector2(0f, 0f), new Vector2(130f, 64f), new Vector2(160f, 40f), 28f, true);
            card.Stars.alignment = TextAlignmentOptions.Left;
            card.Stars.color = Gold;
            card.Coins = Label(card.Root, "Coins", new Vector2(0f, 0f), new Vector2(285f, 64f), new Vector2(160f, 40f), 28f, false);
            card.Coins.alignment = TextAlignmentOptions.Left;
            card.Items = Label(card.Root, "Items", new Vector2(0f, 0f), new Vector2(200f, 26f), new Vector2(320f, 34f), 22f, false);
            card.Items.alignment = TextAlignmentOptions.Left;
            card.Items.color = new Color(0.75f, 0.9f, 1f);
            card.Delta = Label(card.Root, "Delta", new Vector2(0.5f, anchor.y > 0.5f ? 0f : 1f),
                new Vector2(60f, anchor.y > 0.5f ? -30f : 30f), new Vector2(240f, 50f), 40f, true);
            card.Delta.outlineWidth = 0.2f;
            card.Delta.outlineColor = Color.black;
            card.Delta.gameObject.SetActive(false);
            return card;
        }

        private Color PanelColor() => theme != null ? theme.PanelColor : new Color(0.08f, 0.09f, 0.13f, 0.92f);

        private RectTransform Panel(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (theme != null && theme.RoundedSprite != null)
            {
                image.sprite = theme.RoundedSprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = theme.PanelCornerScale;
            }

            return rect;
        }

        private TMP_Text Label(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, float fontSize, bool heading)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>();
            if (theme != null)
            {
                text.font = heading ? theme.HeadingFont : theme.Font;
                text.color = theme.TextColor;
            }

            text.fontSize = heading && theme != null ? fontSize * theme.HeadingScale : fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        // ---------------- Her kare ----------------

        private void Update()
        {
            if (_cards == null)
            {
                return;
            }

            MatchManager match = MatchManager.Instance;
            BoardDirector director = BoardDirector.Instance;
            bool ready = match != null && director != null && director.Object != null && director.Object.IsValid;
            if (!ready)
            {
                SetVisible(false);
                return;
            }

            SetVisible(true);
            _title.text = UiText.Get(BoardTexts.RoundTitle, match.RoundIndex + 1, match.RoundCount);
            UpdateCards(match, director);
            UpdateDice(director);
            UpdatePrompt(match, director);
            UpdateToast(director);
            UpdateBanner(match, director);
            PlayPhaseSounds(director);
        }

        private void SetVisible(bool visible)
        {
            _title.gameObject.SetActive(visible);
            foreach (Card card in _cards)
            {
                card.Root.gameObject.SetActive(visible && card.Root.gameObject.activeSelf);
            }

            if (!visible)
            {
                _dicePanel.gameObject.SetActive(false);
                _promptPanel.gameObject.SetActive(false);
                _toastPanel.gameObject.SetActive(false);
                _banner.gameObject.SetActive(false);
            }
        }

        private void UpdateCards(MatchManager match, BoardDirector director)
        {
            for (int slot = 0; slot < _cards.Length; slot++)
            {
                Card card = _cards[slot];
                int id = match.PlayerInSlot(slot);
                card.Root.gameObject.SetActive(id != 0);
                if (id == 0)
                {
                    continue;
                }

                int coins = director.CoinsInSlot(slot);
                int stars = director.StarsInSlot(slot);
                card.Name.text = UiText.PlayerName(id);
                card.Stars.text = UiText.Get(BoardTexts.Stars, stars);
                card.Coins.text = UiText.Get(BoardTexts.Coins, coins);
                card.Order.text = OrderOf(director, id) > 0 ? OrderOf(director, id) + "." : string.Empty;
                card.Items.text = ItemsLine(director, slot);
                int colorSlot = match.ColorSlotOf(id, slot); // Takım modunda takım rengi.
                card.Swatch.color = LobbyScreen.PlayerColors[colorSlot % LobbyScreen.PlayerColors.Length];

                if (card.ShownCoins != int.MinValue && (coins != card.ShownCoins || stars != card.ShownStars))
                {
                    int delta = coins - card.ShownCoins;
                    if (stars > card.ShownStars)
                    {
                        ShowDelta(card, "+" + UiText.Get(BoardTexts.Stars, stars - card.ShownStars), Gold);
                    }
                    else if (delta != 0)
                    {
                        ShowDelta(card, UiText.Get(BoardTexts.Coins, (delta > 0 ? "+" : string.Empty) + delta), delta > 0 ? Good : Bad);
                    }
                }

                card.ShownCoins = coins;
                card.ShownStars = stars;

                bool current = director.Active && id == director.CurrentPlayer;
                float scale = current ? 1.08f + Mathf.Sin(Time.time * 5f) * 0.015f : 1f;
                card.Root.localScale = Vector3.one * scale;
                Color baseColor = PanelColor();
                card.Background.color = current ? Color.Lerp(baseColor, Gold, 0.35f) : baseColor;

                bool deltaVisible = Time.time < card.DeltaUntil;
                card.Delta.gameObject.SetActive(deltaVisible);
                if (deltaVisible)
                {
                    float t = 1f - (card.DeltaUntil - Time.time) / 1.8f;
                    card.Delta.alpha = Mathf.Clamp01(2f - t * 2f);
                }
            }
        }

        /// <summary>Kartın alt satırı: eşyalar ve "x2" (çift zar hazır).</summary>
        private static string ItemsLine(BoardDirector director, int slot)
        {
            var parts = new System.Collections.Generic.List<string>(3);
            for (int i = 0; i < BoardItems.MaxHeld; i++)
            {
                BoardItem item = director.ItemInSlot(slot, i);
                if (item != BoardItem.None)
                {
                    parts.Add(UiText.Get(BoardTexts.ItemName(item)));
                }
            }

            if (director.DoubleDiceInSlot(slot))
            {
                parts.Add("<color=#FFD45A>x2</color>");
            }

            return string.Join(" · ", parts);
        }

        private static void ShowDelta(Card card, string text, Color color)
        {
            card.Delta.text = text;
            card.Delta.color = color;
            card.DeltaUntil = Time.time + 1.8f;
        }

        private static int OrderOf(BoardDirector director, int playerId)
        {
            for (int i = 0; i < BoardDirector.MaxSlots; i++)
            {
                if (director.TurnOrderAt(i) == playerId)
                {
                    return i + 1;
                }
            }

            return 0;
        }

        private void UpdateDice(BoardDirector director)
        {
            BoardPhase phase = director.Phase;
            bool rolling = director.Active && phase == BoardPhase.WaitingRoll;
            bool moving = director.Active && (phase == BoardPhase.Moving || phase == BoardPhase.ChoosingPath || phase == BoardPhase.StarOffer) &&
                          director.Dice > 0;
            _dicePanel.gameObject.SetActive(rolling || moving);
            if (rolling)
            {
                // Zar beklenirken sayılar döner (yalnızca görüntü; sonucu host belirler).
                _diceSpin += Time.deltaTime;
                if (_diceSpin > 0.07f)
                {
                    _diceSpin = 0f;
                    _shownDice = _shownDice % BoardRules.MaxDice + 1;
                }

                _dice.text = _shownDice.ToString();
                _dicePanel.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 18f) * 6f);
            }
            else if (moving)
            {
                _dice.text = director.StepsLeft.ToString();
                _dicePanel.localRotation = Quaternion.identity;
            }
        }

        private void UpdatePrompt(MatchManager match, BoardDirector director)
        {
            int current = director.CurrentPlayer;
            bool decision = director.Active && current != 0 &&
                            (director.Phase == BoardPhase.WaitingRoll || director.Phase == BoardPhase.ChoosingPath ||
                             director.Phase == BoardPhase.StarOffer || director.Phase == BoardPhase.ShopOffer);
            _promptPanel.gameObject.SetActive(director.Active && current != 0);
            if (!_promptPanel.gameObject.activeSelf)
            {
                return;
            }

            string name = UiText.PlayerName(current);
            bool mine = BoardView.TryGetLocalButtons(match, current, out _);
            _promptLine.text = mine ? UiText.Get(BoardTexts.YourTurn, name) : UiText.Get(BoardTexts.TurnOf, name);
            _promptLine.color = mine ? Gold : (theme != null ? theme.TextColor : Color.white);

            string hint = string.Empty;
            if (decision)
            {
                switch (director.Phase)
                {
                    case BoardPhase.WaitingRoll:
                        hint = mine ? UiText.Get(BoardTexts.RollHint, ControlGlyphs.Jump) : UiText.Get(BoardTexts.Thinking, name);
                        if (mine)
                        {
                            int slot = match.SlotOf(current);
                            BoardView view = BoardView.Instance;
                            BoardItem item = director.ItemInSlot(slot, view != null ? view.SelectedItemSlot : 0);
                            if (BoardItems.IsUsable(item))
                            {
                                hint += "  ·  " + UiText.Get(BoardTexts.UseItemHint, ControlGlyphs.Grab, UiText.Get(BoardTexts.ItemName(item)));
                            }
                        }

                        break;
                    case BoardPhase.ShopOffer:
                    {
                        BoardView view = BoardView.Instance;
                        int selection = view != null ? view.ShopSelection : 0;
                        string choice = selection < BoardItems.ShopStock.Length
                            ? UiText.Get(BoardTexts.ShopItem, UiText.Get(BoardTexts.ItemName(BoardItems.ShopStock[selection])),
                                BoardItems.Price(BoardItems.ShopStock[selection]))
                            : UiText.Get(BoardTexts.ShopSkip);
                        hint = mine
                            ? UiText.Get(BoardTexts.ShopHint, choice, ControlGlyphs.Jump, ControlGlyphs.Grab)
                            : UiText.Get(BoardTexts.Shopping, name);
                        break;
                    }
                    case BoardPhase.ChoosingPath:
                        hint = mine ? UiText.Get(BoardTexts.PathHint, ControlGlyphs.Jump) : UiText.Get(BoardTexts.ChoosingPath, name);
                        break;
                    case BoardPhase.StarOffer:
                        hint = UiText.Get(BoardTexts.StarOffer, BoardRules.StarPrice) +
                               (mine ? "  " + UiText.Get(BoardTexts.StarHint, ControlGlyphs.Jump, ControlGlyphs.Grab) : string.Empty);
                        break;
                }

                if (director.DecisionTimeLeft > 0f && mine)
                {
                    hint += "   <alpha=#AA>" + UiText.Get(BoardTexts.Seconds, Mathf.CeilToInt(director.DecisionTimeLeft));
                }
            }
            else
            {
                hint = UiText.Get(BoardTexts.StarPrice, BoardRules.StarPrice);
            }

            _promptHint.text = hint;
        }

        private void UpdateToast(BoardDirector director)
        {
            if (director.EventSerial != _shownEventSerial)
            {
                bool first = _shownEventSerial < 0;
                _shownEventSerial = director.EventSerial;
                string key = BoardTexts.EventKey(director.EventKind);
                if (!first && key != null && director.Active)
                {
                    // Eşya olaylarında {1} eşyanın adıdır, diğerlerinde miktar.
                    object amount = BoardTexts.IsItemEvent(director.EventKind)
                        ? UiText.Get(BoardTexts.ItemName((BoardItem)director.EventAmount))
                        : (object)director.EventAmount;
                    _toast.text = UiText.Get(key, UiText.PlayerName(director.EventPlayer), amount,
                        director.EventOther != 0 ? UiText.PlayerName(director.EventOther) : string.Empty);
                    int mood = BoardTexts.Mood(director.EventKind);
                    _toast.color = mood > 0 ? Good : mood < 0 ? Bad : ChaosTint;
                    _toastUntil = Time.time + toastSeconds;
                    PlayEventSound(director.EventKind, mood);
                }
            }

            bool visible = Time.time < _toastUntil;
            _toastPanel.gameObject.SetActive(visible);
            if (visible)
            {
                float age = toastSeconds - (_toastUntil - Time.time);
                float pop = age < 0.2f ? Mathf.Lerp(1.25f, 1f, age / 0.2f) : 1f;
                _toastPanel.localScale = Vector3.one * pop;
                _toastPanel.sizeDelta = new Vector2(_toast.preferredWidth + 80f, 110f);
                float fade = Mathf.Clamp01((_toastUntil - Time.time) / 0.4f);
                _toast.alpha = fade;
                _toastPanel.GetComponent<Image>().color = new Color(0.05f, 0.06f, 0.1f, 0.82f * fade);
            }
        }

        private void UpdateBanner(MatchManager match, BoardDirector director)
        {
            string text = null;
            if (director.Active && director.Phase == BoardPhase.Idle)
            {
                text = UiText.Get(BoardTexts.RoundTitle, match.RoundIndex + 1, match.RoundCount);
            }
            else if (director.Active && director.Phase == BoardPhase.Finished)
            {
                text = UiText.Get(BoardTexts.NextMinigame);
            }

            _banner.gameObject.SetActive(text != null);
            if (text != null)
            {
                _banner.text = text;
                _banner.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 3f) * 0.03f);
            }
        }

        private void PlayPhaseSounds(BoardDirector director)
        {
            if (director.Active != _wasActive)
            {
                _wasActive = director.Active;
                if (_wasActive)
                {
                    AudioService.Play(SoundId.AnnounceRound);
                }
            }

            if (director.Phase != _lastPhase || director.CurrentPlayer != _lastPlayer)
            {
                if (director.Phase == BoardPhase.Moving && _lastPhase == BoardPhase.WaitingRoll)
                {
                    AudioService.Play(SoundId.DiceRoll);
                }

                _lastPhase = director.Phase;
                _lastPlayer = director.CurrentPlayer;
            }

            if (director.Phase == BoardPhase.Moving && director.StepsLeft != _lastSteps)
            {
                if (director.StepsLeft < _lastSteps)
                {
                    AudioService.Play(SoundId.Footstep);
                }

                _lastSteps = director.StepsLeft;
            }
            else if (director.Phase != BoardPhase.Moving)
            {
                _lastSteps = int.MaxValue;
            }
        }

        private int _lastSteps = int.MaxValue;

        private static void PlayEventSound(BoardEventKind kind, int mood)
        {
            if (kind == BoardEventKind.StarBought)
            {
                AudioService.Play(SoundId.Victory);
            }
            else if (kind == BoardEventKind.ItemBought)
            {
                AudioService.Play(SoundId.Purchase);
            }
            else if (kind == BoardEventKind.ItemUsed || kind == BoardEventKind.Teleported || kind == BoardEventKind.ShieldBlocked)
            {
                AudioService.Play(SoundId.ItemUse);
            }
            else if (mood > 0)
            {
                AudioService.Play(SoundId.Reward);
            }
            else if (mood < 0)
            {
                AudioService.Play(SoundId.UiError);
            }
            else
            {
                AudioService.Play(SoundId.Impact);
            }
        }
    }
}
