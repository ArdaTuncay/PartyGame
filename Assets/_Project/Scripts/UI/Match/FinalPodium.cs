using System;
using System.Collections.Generic;
using System.Linq;
using Kaos.Match;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Final kürsüsü (F09 Adım 7): ilk üç oyuncu için yükselen bloklar ve kazananın üstünde konfeti yağmuru.
    /// Sahneye elle yerleştirilmez; MatchFlowScreens ilk finalde bunu koddan kurar (tüm arayüz Image + TMP'dir,
    /// bu yüzden Overlay tuvalde de çalışır ve sahnelerdeki iki tuval kopyasına dokunmak gerekmez).
    /// Yalnızca görsel süstür; sıralama bilgisi liste ekranında da yazar.
    /// </summary>
    public sealed class FinalPodium : MonoBehaviour
    {
        private const float BlockWidth = 200f;
        private const float BlockGap = 24f;
        private const float RiseSeconds = 0.5f;
        private const float RiseStagger = 0.5f;
        private const int ConfettiCount = 70;

        /// <summary>Kürsüde kaç sıra gösterilir.</summary>
        public const int PodiumPlaces = 3;


        private static readonly float[] BlockHeights = { 190f, 140f, 100f }; // 1., 2., 3.

        private readonly List<Column> _columns = new List<Column>();
        private readonly List<Piece> _confetti = new List<Piece>();
        private RectTransform _confettiRoot;
        private RectTransform _backdrop;
        private float _startTime;
        private float _confettiFrom;
        private bool _showing;
        private Func<MatchStanding, string> _labelOf;
        private Color[] _palette;
        private IReadOnlyList<MatchStanding> _standings;
        private System.Random _random;

        /// <summary>E4: sıra rakamları başlık yazı tipiyle, bloklar yuvarlak köşeli olsun (boşsa sade çizilir).</summary>
        public UITheme Theme { get; set; }

        /// <summary>Bir kürsü sütununun ekrandaki yeri: kim, kaçıncı, soldan kaçıncı kutu.</summary>
        public readonly struct Slot
        {
            public readonly int PlayerId;
            public readonly int Place;
            public readonly int Index;

            public Slot(int playerId, int place, int index)
            {
                PlayerId = playerId;
                Place = place;
                Index = index;
            }
        }

        /// <summary>Kürsü şu an görünüyor mu (testler için).</summary>
        public bool IsShowing => _showing;

        /// <summary>Gösterilen sütun sayısı (testler için).</summary>
        public int ColumnCount => _columns.Count;

        /// <summary>
        /// Soldan sağa dizilişi: 2., 1., 3. (klasik kürsü). Yalnızca ilk üç sıra gösterilir; 2 oyunculuysa 2., 1.
        /// Aynı sırayı paylaşanlar maça katılma sırasıyla yan yana gelir.
        /// </summary>
        public static List<Slot> Arrange(IReadOnlyList<MatchStanding> standings)
        {
            if (standings == null)
            {
                throw new ArgumentNullException(nameof(standings));
            }

            List<MatchStanding> top = standings.OrderBy(s => s.Place).Take(PodiumPlaces).ToList();
            var order = new List<MatchStanding>();
            if (top.Count >= 2)
            {
                order.Add(top[1]);
            }

            if (top.Count >= 1)
            {
                order.Add(top[0]);
            }

            if (top.Count >= 3)
            {
                order.Add(top[2]);
            }

            return order.Select((s, i) => new Slot(s.PlayerId, s.Place, i)).ToList();
        }

        /// <summary>Sırayı blok yüksekliğine çevirir (1. en yüksek).</summary>
        public static float HeightOfPlace(int place) => BlockHeights[Mathf.Clamp(place, 1, BlockHeights.Length) - 1];

        /// <summary>Kürsüyü kurar ve animasyonu başlatır. Yeniden çağrılırsa baştan başlar.</summary>
        /// <param name="bottomY">Kürsünün alt kenarı (tuval yerel koordinatı).</param>
        public void Show(IReadOnlyList<MatchStanding> standings, Func<MatchStanding, string> labelOf, Color[] palette, float bottomY)
        {
            _labelOf = labelOf ?? throw new ArgumentNullException(nameof(labelOf));
            _standings = standings;
            _palette = palette != null && palette.Length > 0 ? palette : new[] { Color.white };
            _random = new System.Random(Environment.TickCount);

            Clear();
            EnsureRoots();

            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(0f, bottomY);

            List<int> ids = standings.Select(s => s.PlayerId).OrderBy(id => id).ToList();
            List<Slot> slots = Arrange(standings);
            float totalWidth = slots.Count * BlockWidth + Mathf.Max(0, slots.Count - 1) * BlockGap;
            foreach (Slot slot in slots)
            {
                Color color = _palette[ids.IndexOf(slot.PlayerId) % _palette.Length];
                float x = -totalWidth * 0.5f + BlockWidth * 0.5f + slot.Index * (BlockWidth + BlockGap);
                _columns.Add(CreateColumn(slot, color, x));
            }

            _startTime = Time.unscaledTime;
            _confettiFrom = RiseStagger * Mathf.Max(0, slots.Count - 1) + RiseSeconds;
            _showing = true;
            gameObject.SetActive(true);
            _backdrop.gameObject.SetActive(true);
            _confettiRoot.gameObject.SetActive(false);
            Tick(0f);
        }

        /// <summary>Birinci oyuncunun kimliği; kürsü yoksa 0 (testler için).</summary>
        public int WinnerId => _columns.Where(c => c.Slot.Place == 1).Select(c => c.Slot.PlayerId).FirstOrDefault();

        private MatchStanding StandingOf(int playerId) => _standings.First(s => s.PlayerId == playerId);

        /// <summary>Dil değişince adları yeniden yazar.</summary>
        public void RefreshNames()
        {
            foreach (Column column in _columns)
            {
                column.Name.text = _labelOf(StandingOf(column.Slot.PlayerId));
            }
        }

        public void Hide()
        {
            _showing = false;
            gameObject.SetActive(false);
            if (_backdrop != null)
            {
                _backdrop.gameObject.SetActive(false);
            }

            if (_confettiRoot != null)
            {
                _confettiRoot.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (_showing)
            {
                Tick(Time.unscaledTime - _startTime);
            }
        }

        private void Tick(float elapsed)
        {
            foreach (Column column in _columns)
            {
                int rankFromBottom = column.Slot.Place >= 3 ? 0 : column.Slot.Place == 2 ? 1 : 2; // 3. ilk, 1. en son yükselir.
                float t = Mathf.Clamp01((elapsed - rankFromBottom * RiseStagger) / RiseSeconds);
                float height = HeightOfPlace(column.Slot.Place) * ListAnimation.Ease(t);
                column.Block.sizeDelta = new Vector2(BlockWidth, Mathf.Max(1f, height));
                column.Name.rectTransform.anchoredPosition = new Vector2(column.Block.anchoredPosition.x, height + 8f);
                column.Name.alpha = t > 0f ? 1f : 0f;
                column.Name.rectTransform.localScale = Vector3.one * (column.Slot.Place == 1 ? 1.1f : 1f);
            }

            if (elapsed >= _confettiFrom && !Kaos.Settings.GameSettings.Current.reduceMotion)
            {
                if (!_confettiRoot.gameObject.activeSelf)
                {
                    StartConfetti();
                }

                MoveConfetti(Time.unscaledDeltaTime);
            }
        }

        private void StartConfetti()
        {
            _confettiRoot.gameObject.SetActive(true);
            foreach (Piece piece in _confetti)
            {
                Respawn(piece, startAbove: true);
            }
        }

        private void MoveConfetti(float dt)
        {
            Rect area = ((RectTransform)_confettiRoot.parent).rect;
            foreach (Piece piece in _confetti)
            {
                Vector2 p = piece.Rect.anchoredPosition;
                p.y -= piece.Speed * dt;
                p.x += Mathf.Sin((Time.unscaledTime + piece.Phase) * 2f) * 30f * dt;
                piece.Rect.anchoredPosition = p;
                piece.Rect.Rotate(0f, 0f, piece.Spin * dt);
                if (p.y < -area.height * 0.5f - 40f)
                {
                    Respawn(piece, startAbove: false);
                }
            }
        }

        private void Respawn(Piece piece, bool startAbove)
        {
            Rect area = ((RectTransform)_confettiRoot.parent).rect;
            float x = ((float)_random.NextDouble() - 0.5f) * area.width;
            float y = area.height * 0.5f + 20f + (startAbove ? (float)_random.NextDouble() * area.height * 0.6f : 0f);
            piece.Rect.anchoredPosition = new Vector2(x, y);
            piece.Speed = 220f + (float)_random.NextDouble() * 260f;
            piece.Spin = ((float)_random.NextDouble() - 0.5f) * 540f;
            piece.Phase = (float)_random.NextDouble() * 6f;
            piece.Image.color = _palette[_random.Next(_palette.Length)];
        }

        private void EnsureRoots()
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(800f, 320f);

            if (_confettiRoot != null)
            {
                return;
            }

            // Final ayrı bir ekran gibi görünsün: tuvalin en arkasına tam ekran, opak bir zemin (oyun arenası görünmez).
            var backdropGo = new GameObject("FinalBackdrop", typeof(RectTransform), typeof(Image));
            _backdrop = (RectTransform)backdropGo.transform;
            _backdrop.SetParent(transform.parent, false);
            _backdrop.SetSiblingIndex(0);
            _backdrop.anchorMin = Vector2.zero;
            _backdrop.anchorMax = Vector2.one;
            _backdrop.offsetMin = _backdrop.offsetMax = Vector2.zero;
            var backdropImage = backdropGo.GetComponent<Image>();
            // E4: düz lacivert yerine mordan koyuya geçiş ve kürsünün arkasında altın sahne ışığı.
            backdropImage.sprite = UiGradients.Vertical(new Color(0.26f, 0.16f, 0.52f), new Color(0.06f, 0.03f, 0.14f));
            backdropImage.color = Color.white;
            backdropImage.raycastTarget = false;

            var glow = new GameObject("PodiumGlow", typeof(RectTransform), typeof(RawImage)).GetComponent<RectTransform>();
            glow.SetParent(_backdrop, false);
            glow.anchorMin = glow.anchorMax = new Vector2(0.5f, 0.5f);
            glow.anchoredPosition = new Vector2(0f, 220f);
            glow.sizeDelta = new Vector2(1300f, 900f);
            var glowImage = glow.GetComponent<RawImage>();
            glowImage.texture = UiGradients.Radial();
            glowImage.color = new Color(1f, 0.8f, 0.4f, 0.28f);
            glowImage.raycastTarget = false;

            // Konfeti zeminin hemen üstünde (kürsüden bağımsız, tam ekran); tıklamaları engellemesin diye ışın almaz.
            var go = new GameObject("Confetti", typeof(RectTransform));
            _confettiRoot = (RectTransform)go.transform;
            _confettiRoot.SetParent(transform.parent, false);
            _confettiRoot.SetSiblingIndex(1);
            _confettiRoot.anchorMin = _confettiRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _confettiRoot.sizeDelta = Vector2.zero;
            for (int i = 0; i < ConfettiCount; i++)
            {
                var piece = new GameObject("Piece", typeof(RectTransform), typeof(Image));
                var image = piece.GetComponent<Image>();
                image.raycastTarget = false;
                var pieceRect = (RectTransform)piece.transform;
                pieceRect.SetParent(_confettiRoot, false);
                pieceRect.sizeDelta = new Vector2(14f, 22f);
                _confetti.Add(new Piece(pieceRect, image));
            }
        }

        private Column CreateColumn(Slot slot, Color color, float x)
        {
            var blockGo = new GameObject("Block" + slot.Place, typeof(RectTransform), typeof(Image));
            var block = (RectTransform)blockGo.transform;
            block.SetParent(transform, false);
            block.anchorMin = block.anchorMax = new Vector2(0.5f, 0f);
            block.pivot = new Vector2(0.5f, 0f);
            block.anchoredPosition = new Vector2(x, 0f);
            block.sizeDelta = new Vector2(BlockWidth, 1f);
            var image = blockGo.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (Theme != null && Theme.RoundedSprite != null)
            {
                image.sprite = Theme.RoundedSprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 0.9f;
            }

            Shadow shadow = blockGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.03f, 0.01f, 0.1f, 0.6f);
            shadow.effectDistance = new Vector2(0f, -8f);

            TMP_Text number = CreateText("Place", block, slot.Place.ToString(), 72f);
            number.rectTransform.anchorMin = number.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            number.rectTransform.pivot = new Vector2(0.5f, 1f);
            number.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            number.color = Color.white;
            if (Theme != null && Theme.HeadingFont != null)
            {
                number.font = Theme.HeadingFont;
                TextStyle.ApplyTitle(number); // Kalın kontur + gölge.
            }

            // Sıra madalyası rengi: rakamın altında ince şerit (altın/gümüş/bronz).
            var medal = new GameObject("Medal", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            medal.SetParent(block, false);
            medal.anchorMin = new Vector2(0.15f, 1f);
            medal.anchorMax = new Vector2(0.85f, 1f);
            medal.pivot = new Vector2(0.5f, 1f);
            medal.anchoredPosition = new Vector2(0f, -86f);
            medal.sizeDelta = new Vector2(0f, 8f);
            Image medalImage = medal.GetComponent<Image>();
            medalImage.color = RowCard.StripColor(slot.Place);
            medalImage.raycastTarget = false;

            TMP_Text name = CreateText("Name", transform, _labelOf(StandingOf(slot.PlayerId)), 36f);
            name.rectTransform.anchorMin = name.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            name.rectTransform.pivot = new Vector2(0.5f, 0f);
            name.rectTransform.sizeDelta = new Vector2(BlockWidth + BlockGap, 90f);
            name.color = slot.Place == 1 ? new Color(1f, 0.83f, 0.35f) : Color.white;

            return new Column(slot, block, name);
        }

        private static TMP_Text CreateText(string objectName, Transform parent, string text, float size)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            return tmp;
        }

        private void Clear()
        {
            foreach (Column column in _columns)
            {
                if (column.Block != null)
                {
                    Destroy(column.Block.gameObject);
                }

                if (column.Name != null)
                {
                    Destroy(column.Name.gameObject);
                }
            }

            _columns.Clear();
        }

        private sealed class Column
        {
            public readonly Slot Slot;
            public readonly RectTransform Block;
            public readonly TMP_Text Name;

            public Column(Slot slot, RectTransform block, TMP_Text name)
            {
                Slot = slot;
                Block = block;
                Name = name;
            }
        }

        private sealed class Piece
        {
            public readonly RectTransform Rect;
            public readonly Image Image;
            public float Speed;
            public float Spin;
            public float Phase;

            public Piece(RectTransform rect, Image image)
            {
                Rect = rect;
                Image = image;
            }
        }
    }
}
