using System.Collections;
using System.Linq;
using Kaos.Match;
using Kaos.Minigames;
using Kaos.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Kaos.Tests.PlayMode
{
    /// <summary>
    /// MatchFlowDemo sahnesindeki geçici akış ekranlarını, kendi MatchFlow'umuzu hızlı ilerleterek denetler
    /// (F04 Adım 6). Sahnedeki demo betiği kaldırılır ki ekranları yalnızca test sürsün.
    /// </summary>
    public sealed class MatchFlowScreensTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/MatchFlowDemo.unity";
        private static readonly int[] FourPlayers = { 1, 2, 3, 4 };

        private MatchFlowScreens _screens;
        private MatchFlowSettings _settings;
        private MinigameDefinition _arena;
        private MatchFlow _flow;
        private MatchFlowPresenter _presenter;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            _arena = UnityEditor.AssetDatabase.LoadAssetAtPath<MinigameDefinition>(
                "Assets/_Project/ScriptableObjects/Minigames/EmptyArena.asset");
#else
            Assert.Ignore("Bu test sahneyi editör yoluyla açar; yalnızca editörde çalışır.");
#endif
            yield return LocalizationSettings.InitializationOperation;

            Object.Destroy(Object.FindFirstObjectByType<MatchFlowDemo>().gameObject);
            yield return null;
            Object.FindFirstObjectByType<LobbyScreen>().Hide();

            _screens = Object.FindFirstObjectByType<MatchFlowScreens>();
            Assert.That(_screens, Is.Not.Null, "Sahnede MatchFlowScreens yok");
            _settings = ScriptableObject.CreateInstance<MatchFlowSettings>();
            _flow = new MatchFlow(_settings, 1, seed: 1);
            _presenter = new MatchFlowPresenter(_flow, new[] { _arena }, _screens);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            _presenter?.Dispose();
            Object.Destroy(_settings);
            yield return null;
        }

        private static string TextOf(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            Assert.That(go, Is.Not.Null, objectName + " görünmüyor");
            return go.GetComponent<TMP_Text>().text;
        }

        private void Advance(float seconds)
        {
            _flow.Update(seconds);
            _presenter.Refresh();
        }

        private void SkipToPlaying()
        {
            for (int i = 0; i < 20 && _flow.State != MatchState.Playing; i++)
            {
                Advance(1f);
            }
        }

        private static System.Collections.Generic.IReadOnlyList<PlayerPlacement> InOrder(params int[] players)
        {
            return RankingCalculator.FromGroups(players.Select(p => new[] { p }));
        }

        [UnityTest]
        public IEnumerator Lobby_ShowsNothing()
        {
            Assert.That(_screens.CurrentScreen, Is.EqualTo(MatchScreen.None));
            Assert.That(GameObject.Find("IntroPanel"), Is.Null);
            Assert.That(GameObject.Find("ListPanel"), Is.Null);
            yield break;
        }

        [UnityTest]
        public IEnumerator Intro_ShowsTranslatedMinigameTextsAndRound()
        {
            _flow.StartMatch(FourPlayers, 5);
            yield return null;

            Assert.That(_screens.CurrentScreen, Is.EqualTo(MatchScreen.Intro));
            string name = TextOf("NameText");
            Assert.That(name, Is.Not.Empty.And.Not.EqualTo(_arena.NameKey), "anahtar değil çeviri görünmeli");
            Assert.That(TextOf("DescriptionText"), Is.Not.EqualTo(_arena.DescriptionKey));
            Assert.That(TextOf("ControlsText"), Is.Not.EqualTo(_arena.ControlsKey));
            Assert.That(TextOf("RoundLabel"), Does.Contain("1").And.Contain("5"), "Tur 1 / 5");
        }

        [UnityTest]
        public IEnumerator Countdown_Shows321_ThenPlaying()
        {
            _flow.StartMatch(FourPlayers, 5);
            Advance(5f);
            Assert.That(_screens.CurrentScreen, Is.EqualTo(MatchScreen.Countdown));
            Assert.That(TextOf("CountdownText"), Is.EqualTo("3"));

            Advance(1.2f);
            Assert.That(TextOf("CountdownText"), Is.EqualTo("2"));
            Advance(1f);
            Assert.That(TextOf("CountdownText"), Is.EqualTo("1"));
            Advance(1f);

            Assert.That(_screens.CurrentScreen, Is.EqualTo(MatchScreen.Playing));
            Assert.That(TextOf("PlayingText"), Is.Not.EqualTo(MatchTexts.Playing));
            yield break;
        }

        [UnityTest]
        public IEnumerator Intro_ShowsTimeBar_ThatDrains()
        {
            _flow.StartMatch(FourPlayers, 5);
            yield return null;
            float first = _screens.IntroTimeFill;
            Assert.That(first, Is.GreaterThan(0.9f), "tanıtım yeni başladı: şerit dolu");
            Assert.That(GameObject.Find("IntroTimeBar"), Is.Not.Null);

            yield return new WaitForSeconds(0.5f);
            Assert.That(_screens.IntroTimeFill, Is.LessThan(first), "şerit boşalıyor");
        }

        [UnityTest]
        public IEnumerator Countdown_NumberPops_ThenGoShownBrieflyWhenPlayingStarts()
        {
            _flow.StartMatch(FourPlayers, 5);
            Advance(5f);
            yield return null;
            Assert.That(GameObject.Find("CountdownText").transform.localScale.x, Is.GreaterThan(1.05f), "yeni sayı büyük gelir");
            yield return new WaitForSeconds(0.5f);
            Assert.That(GameObject.Find("CountdownText").transform.localScale.x, Is.EqualTo(1f).Within(0.01f), "normal boyuta iner");

            Advance(1.2f);
            Advance(1f);
            Advance(1f);
            Assert.That(_screens.CurrentScreen, Is.EqualTo(MatchScreen.Playing));
            Assert.That(_screens.IsGoVisible, Is.True);
            Assert.That(TextOf("CountdownText"), Is.Not.EqualTo("1").And.Not.Empty, "\"Başla!\" görünür");

            yield return new WaitForSeconds(1.1f);
            Assert.That(_screens.IsGoVisible, Is.False);
            Assert.That(GameObject.Find("CountdownText"), Is.Null, "\"Başla!\" kısa sürede kapanır");
        }

        [UnityTest]
        public IEnumerator RoundResult_ListsEveryPlayerWithPoints_FirstPlaceHighlighted()
        {
            _flow.StartMatch(FourPlayers, 5);
            SkipToPlaying();
            _flow.ReportRoundResult(InOrder(3, 1, 4, 2));
            yield return null;

            Assert.That(_screens.CurrentScreen, Is.EqualTo(MatchScreen.RoundResult));
            _screens.SkipListAnimation();
            Assert.That(TextOf("Row1"), Does.StartWith("1.").And.Contain("3").And.Contain("+3"), "1. satır: Oyuncu 3, +3");
            Assert.That(TextOf("Row4"), Does.StartWith("4.").And.Contain("+0"));
            Assert.That(GameObject.Find("Row1").GetComponent<TMP_Text>().color,
                Is.Not.EqualTo(GameObject.Find("Row2").GetComponent<TMP_Text>().color), "birinci vurgulu");
            Assert.That(GameObject.Find("FinalButtons"), Is.Null, "düğmeler yalnızca finalde");
        }

        [UnityTest]
        public IEnumerator RoundResult_RevealsBottomRowFirst_ThenSettlesWithAllPoints()
        {
            _flow.StartMatch(FourPlayers, 5);
            SkipToPlaying();
            _flow.ReportRoundResult(InOrder(3, 1, 4, 2));
            yield return null;

            Assert.That(_screens.IsListAnimating, Is.True);
            Assert.That(GameObject.Find("Row4").GetComponent<TMP_Text>().alpha, Is.GreaterThan(0f), "son sıra ilk gelir");
            Assert.That(GameObject.Find("Row1").GetComponent<TMP_Text>().alpha, Is.EqualTo(0f), "birinci en son gelir");

            yield return new WaitForSeconds(ListAnimation.RoundResultDuration(4) + 0.3f);
            Assert.That(_screens.IsListAnimating, Is.False);
            Assert.That(GameObject.Find("Row1").GetComponent<TMP_Text>().alpha, Is.EqualTo(1f));
            Assert.That(GameObject.Find("Row1").transform.localScale.x, Is.EqualTo(1f).Within(0.01f));
            Assert.That(TextOf("Row1"), Does.Contain("+3"));
        }

        [UnityTest]
        public IEnumerator Scoreboard_AfterRound_AnimatesThenShowsTotals()
        {
            _flow.StartMatch(FourPlayers, 5);
            SkipToPlaying();
            _flow.ReportRoundResult(InOrder(3, 1, 4, 2));
            Advance(_settings.RoundResultSeconds + 0.01f);
            yield return null;

            Assert.That(_screens.CurrentScreen, Is.EqualTo(MatchScreen.Scoreboard));
            Assert.That(_screens.IsListAnimating, Is.True);

            _screens.SkipListAnimation();
            Assert.That(_screens.IsListAnimating, Is.False);
            Assert.That(TextOf("Row1"), Does.StartWith("1.").And.Contain("3"), "oyuncu 3, 3 puan");
            Assert.That(GameObject.Find("Row1").transform.localScale.x, Is.EqualTo(1f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator Eliminated_ShowsSpectatedPlayerAndHint_WhenSpectating()
        {
            _flow.StartMatch(FourPlayers, 5);
            SkipToPlaying();
            _screens.ShowEliminated(3);
            Assert.That(TextOf("PlayingText"), Does.Not.Contain(MatchTexts.SpectateHint));

            SpectatorView.Set(true, 2);
            yield return null;
            Assert.That(TextOf("PlayingText"), Does.Contain("2"), "izlenen oyuncu yazılır");
            Assert.That(TextOf("PlayingText"), Does.Not.Contain(MatchTexts.SpectateHint), "ipucu anahtar değil çeviri");

            SpectatorView.Set(true, SpectatorView.Overview);
            yield return null;
            Assert.That(TextOf("PlayingText"), Does.Not.Contain(MatchTexts.SpectatingOverview));
            SpectatorView.Clear();
        }

        [UnityTest]
        public IEnumerator Playing_ShowsRemainingTime_OnlyWhenSourceGivesIt()
        {
            _flow.StartMatch(FourPlayers, 5);
            SkipToPlaying();
            yield return null;
            Assert.That(_screens.IsTimerVisible, Is.False, "kaynak yokken süre gösterilmez");

            float remaining = 65f;
            _screens.SetRemainingTimeSource(() => remaining);
            yield return null;
            Assert.That(_screens.IsTimerVisible, Is.True);
            Assert.That(_screens.TimerLabel, Is.EqualTo("1:05"));

            remaining = -1f; // süre sınırı yok
            yield return null;
            Assert.That(_screens.IsTimerVisible, Is.False);

            remaining = 5f;
            _flow.ReportRoundResult(InOrder(1, 2, 3, 4));
            yield return null;
            Assert.That(_screens.IsTimerVisible, Is.False, "oyun bitince kapanır");
            _screens.SetRemainingTimeSource(null);
        }

        [UnityTest]
        public IEnumerator FullFlow_InEveryLanguage_ShowsNoUntranslatedKeys()
        {
            var original = LocalizationSettings.SelectedLocale;
            foreach (var locale in LocalizationSettings.AvailableLocales.Locales)
            {
                LocalizationSettings.SelectedLocale = locale;
                yield return null;

                _flow.StartMatch(FourPlayers, 5);
                AssertNoRawKeys(locale.Identifier.Code, "tanıtım"); // Intro
                Advance(5f);
                AssertNoRawKeys(locale.Identifier.Code, "geri sayım");
                SkipToPlaying();
                _screens.ShowEliminated(2);
                SpectatorView.Set(true, 3);
                AssertNoRawKeys(locale.Identifier.Code, "izleyici");
                SpectatorView.Clear();
                _screens.ShowPlaying();
                _flow.ReportRoundResult(InOrder(1, 2, 3, 4));
                _screens.SkipListAnimation();
                AssertNoRawKeys(locale.Identifier.Code, "tur sonucu");
                Advance(_settings.RoundResultSeconds + 0.01f);
                _screens.SkipListAnimation();
                AssertNoRawKeys(locale.Identifier.Code, "skor tablosu");
                _screens.ShowFinal(new[] { new MatchStanding(1, 1, 9), new MatchStanding(2, 2, 3) });
                yield return null;
                AssertNoRawKeys(locale.Identifier.Code, "final");

                // Sıradaki dil için akışı baştan kur (final dışında lobiye dönülemez).
                _presenter.Dispose();
                _flow = new MatchFlow(_settings, 1, seed: 1);
                _presenter = new MatchFlowPresenter(_flow, new[] { _arena }, _screens);
                yield return null;
            }

            LocalizationSettings.SelectedLocale = original;
        }

        private void AssertNoRawKeys(string language, string screen)
        {
            var rawKey = new System.Text.RegularExpressions.Regex(@"^[a-z0-9_]+\.[a-z0-9_.]+$");
            foreach (TMP_Text text in _screens.GetComponentsInChildren<TMP_Text>(false))
            {
                string value = text.text ?? string.Empty;
                Assert.That(rawKey.IsMatch(value.Trim()), Is.False, $"{language} / {screen}: çevrilmemiş anahtar görünüyor: {value}");
                Assert.That(value, Does.Not.Contain("No translation"), $"{language} / {screen}: çeviri yok: {value}");
            }
        }

        [UnityTest]
        public IEnumerator TwoPlayers_HidesUnusedRows()
        {
            _flow.StartMatch(new[] { 1, 2 }, 5);
            SkipToPlaying();
            _flow.ReportRoundResult(InOrder(2, 1));
            yield return null;

            Assert.That(GameObject.Find("Row2"), Is.Not.Null);
            Assert.That(GameObject.Find("Row3"), Is.Null);
            Assert.That(GameObject.Find("Row4"), Is.Null);
        }

        [UnityTest]
        public IEnumerator TiedLeaders_ShowTiebreaker_ThenFinalWithButtons()
        {
            _flow.StartMatch(FourPlayers, 5);
            var tiedTop = RankingCalculator.FromGroups(new[] { new[] { 1, 2 }, new[] { 3 }, new[] { 4 } });
            for (int round = 0; round < 5; round++)
            {
                SkipToPlaying();
                _flow.ReportRoundResult(tiedTop);
                Advance(8f);
            }

            Assert.That(_screens.CurrentScreen, Is.EqualTo(MatchScreen.Tiebreaker));
            Assert.That(GameObject.Find("Row2"), Is.Not.Null);
            Assert.That(GameObject.Find("Row3"), Is.Null, "düello duyurusunda yalnızca berabere kalanlar");

            Advance(3f);
            Assert.That(_screens.CurrentScreen, Is.EqualTo(MatchScreen.Intro));
            Assert.That(TextOf("RoundLabel"), Is.Not.EqualTo(MatchTexts.TiebreakerLabel));

            SkipToPlaying();
            _flow.ReportRoundResult(InOrder(2, 1));
            Advance(4f);
            yield return null;

            Assert.That(_screens.CurrentScreen, Is.EqualTo(MatchScreen.Final));
            Assert.That(_screens.PodiumWinnerId, Is.EqualTo(2), "düelloyu 2 kazandı");
            Assert.That(TextOf("Row1"), Does.StartWith("4."), "listede yalnızca kürsüye çıkamayan 4. sıra kalır");
            Assert.That(GameObject.Find("FinalButtons"), Is.Not.Null);
            Assert.That(_screens.IsPodiumVisible, Is.True, "finalde kürsü görünür");
            Assert.That(_screens.PodiumColumnCount, Is.EqualTo(3));
            Assert.That(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name,
                Is.EqualTo("PlayAgainButton"), "gamepad için ilk düğme seçili");

            _flow.ReturnToLobby();
            _presenter.Refresh();
            yield return null;
            Assert.That(_screens.IsPodiumVisible, Is.False, "lobiye dönünce kürsü kapanır");
        }

        [UnityTest]
        public IEnumerator FinalButtons_RaiseEvents()
        {
            bool again = false, lobby = false;
            _screens.PlayAgainRequested += () => again = true;
            _screens.LobbyRequested += () => lobby = true;
            _screens.ShowFinal(new[] { new MatchStanding(1, 1, 9), new MatchStanding(2, 2, 3) });
            yield return null;

            GameObject.Find("PlayAgainButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            GameObject.Find("LobbyButton").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();

            Assert.That(again, Is.True);
            Assert.That(lobby, Is.True);
            Assert.That(TextOf("Label"), Is.Not.Empty.And.Not.EqualTo(MatchTexts.PlayAgain));
        }

        [UnityTest]
        public IEnumerator LanguageChange_RedrawsOpenScreen()
        {
            var original = LocalizationSettings.SelectedLocale;
            var tr = LocalizationSettings.AvailableLocales.GetLocale("tr");
            var en = LocalizationSettings.AvailableLocales.GetLocale("en");
            try
            {
                LocalizationSettings.SelectedLocale = tr;
                yield return LocalizationSettings.InitializationOperation;
                _flow.StartMatch(FourPlayers, 5);
                string turkish = TextOf("NameText");

                LocalizationSettings.SelectedLocale = en;
                yield return LocalizationSettings.InitializationOperation;
                yield return null;

                Assert.That(TextOf("NameText"), Is.Not.EqualTo(turkish), "dil değişince metin değişmeli");
                Assert.That(TextOf("NameText"), Is.EqualTo("Empty Arena"));
            }
            finally
            {
                LocalizationSettings.SelectedLocale = original;
            }
        }

        [UnityTest]
        public IEnumerator Panels_HaveRealSizeOnScreen()
        {
            _flow.StartMatch(FourPlayers, 5);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var intro = (RectTransform)GameObject.Find("IntroPanel").transform;
            Assert.That(intro.rect.width, Is.GreaterThan(0f));
            Assert.That(intro.rect.height, Is.GreaterThan(100f), "içerik paneli büyütmeli");

            SkipToPlaying();
            _flow.ReportRoundResult(InOrder(1, 2, 3, 4));
            yield return null;
            Canvas.ForceUpdateCanvases();
            var list = (RectTransform)GameObject.Find("ListPanel").transform;
            var row = (RectTransform)GameObject.Find("Row4").transform;
            Assert.That(list.rect.height, Is.GreaterThan(300f));
            Assert.That(row.rect.height, Is.GreaterThan(0f));
        }
    }
}
