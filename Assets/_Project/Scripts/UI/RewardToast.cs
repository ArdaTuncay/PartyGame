using System.Collections.Generic;
using Kaos.Cosmetics;
using Kaos.Progress;
using Kaos.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Ödül bildirimi (F16 / F12): tur ve maç sonunda ekranın üstünde kısa bir yazı: "+35 XP · +12 altın", seviye atlayınca
    /// "Seviye 5!" ve açılan kostümler. Oyun başlarken kendiliğinden kurulur, sahneler arasında yaşar; profil olaylarını dinler.
    /// Oynanışa karışmaz, tıklanamaz. "Hareketi azalt" açıksa kayarak gelmez, yalnızca belirip kaybolur.
    /// </summary>
    public sealed class RewardToast : MonoBehaviour
    {
        private const float ShowSeconds = 2.6f;
        private const float FadeSeconds = 0.3f;

        private readonly Queue<string> _queue = new Queue<string>();
        private TextMeshProUGUI _text;
        private RectTransform _box;
        private CanvasGroup _group;
        private float _shownAt = -1f;

        private static RewardToast _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null)
            {
                return;
            }

            var go = new GameObject("RewardToast");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<RewardToast>();
        }

        /// <summary>Bildirimi sıraya ekler (başka sistemler de kullanabilir).</summary>
        public static void Show(string message)
        {
            if (_instance != null && !string.IsNullOrEmpty(message))
            {
                _instance._queue.Enqueue(message);
            }
        }

        /// <summary>Kazanımın yazısı (testli): "+{xp} XP · +{altın} altın".</summary>
        public static string RewardLine(ProgressResult result) =>
            UiText.Get(RewardTexts.Gained, result.XpGained, result.GoldGained);

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var box = new GameObject("Box", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            _box = (RectTransform)box.transform;
            _box.SetParent(transform, false);
            _box.anchorMin = _box.anchorMax = new Vector2(0.5f, 1f);
            _box.pivot = new Vector2(0.5f, 1f);
            _box.anchoredPosition = new Vector2(0f, -24f);
            _box.sizeDelta = new Vector2(760f, 64f);
            var image = box.GetComponent<Image>();
            image.color = new Color(0.10f, 0.08f, 0.22f, 0.9f);
            image.raycastTarget = false;
            _group = box.GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            var label = new GameObject("Text", typeof(RectTransform));
            var labelRect = (RectTransform)label.transform;
            labelRect.SetParent(_box, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(16f, 4f);
            labelRect.offsetMax = new Vector2(-16f, -4f);
            _text = label.AddComponent<TextMeshProUGUI>();
            _text.alignment = TextAlignmentOptions.Center;
            _text.fontSize = 34f;
            _text.enableAutoSizing = true;
            _text.fontSizeMin = 18f;
            _text.fontSizeMax = 34f;
            _text.color = new Color(1f, 0.92f, 0.55f);
            _text.raycastTarget = false;
            _text.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void OnEnable()
        {
            ProfileService.Recorded += OnRecorded;
            ProfileService.QuestsCompleted += OnQuestsCompleted;
        }

        private void OnDisable()
        {
            ProfileService.Recorded -= OnRecorded;
            ProfileService.QuestsCompleted -= OnQuestsCompleted;
        }

        private void OnQuestsCompleted(QuestReport report)
        {
            foreach (QuestDefinition q in report.Completed)
            {
                Show(UiText.Get(QuestTexts.Completed, UiText.Get(q.TextKey, q.Target), q.Gold));
            }

            CosmeticCatalog catalog = CosmeticService.Catalog;
            foreach (string id in report.UnlockedCosmetics)
            {
                CosmeticItem item = catalog != null ? catalog.Find(id) : null;
                if (item != null)
                {
                    Show(UiText.Get(CosmeticTexts.Unlocked, UiText.Get(item.NameKey)));
                }
            }
        }

        private void OnRecorded(ProgressResult result)
        {
            if (result.XpGained <= 0 && result.GoldGained <= 0)
            {
                return;
            }

            Show(RewardLine(result));
            if (!result.LeveledUp)
            {
                return;
            }

            Show(UiText.Get(RewardTexts.LevelUp, result.LevelAfter));
            CosmeticRules rules = CosmeticService.Rules;
            if (rules != null)
            {
                foreach (CosmeticItem item in rules.UnlockedBetween(result.LevelBefore, result.LevelAfter))
                {
                    Show(UiText.Get(CosmeticTexts.Unlocked, UiText.Get(item.NameKey)));
                }
            }
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (_shownAt < 0f)
            {
                if (_queue.Count == 0)
                {
                    return;
                }

                _text.text = _queue.Dequeue();
                _shownAt = now;
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.Reward, 0.7f);
            }

            float t = now - _shownAt;
            float alpha = t < FadeSeconds ? t / FadeSeconds : (t > ShowSeconds - FadeSeconds ? (ShowSeconds - t) / FadeSeconds : 1f);
            _group.alpha = Mathf.Clamp01(alpha);
            float slide = GameSettings.Current.reduceMotion ? 0f : (1f - Mathf.Clamp01(t / FadeSeconds)) * 30f;
            _box.anchoredPosition = new Vector2(0f, -24f + slide);
            if (t >= ShowSeconds)
            {
                _shownAt = -1f;
                _group.alpha = 0f;
            }
        }
    }

    /// <summary>Ödül bildiriminin çeviri anahtarları (UI tablosu).</summary>
    public static class RewardTexts
    {
        public const string Gained = "reward.gained";     // +{0} XP · +{1} altın
        public const string LevelUp = "reward.level_up";  // Seviye {0}!

        public static readonly string[] All = { Gained, LevelUp };
    }
}
