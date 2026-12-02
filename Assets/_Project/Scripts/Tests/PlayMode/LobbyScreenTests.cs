using System.Collections;
using System.Linq;
using Kaos.Match;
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
    /// MatchFlowDemo sahnesinde lobi ekranını denetler (F04 Adım 7): tur seçimi, "Hazırım" ile maçın başlaması,
    /// finalden lobiye dönüş. Yerel oyuncu Oyuncu 1 (oda sahibi); diğerleri hep hazır.
    /// </summary>
    public sealed class LobbyScreenTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/MatchFlowDemo.unity";

        private MatchFlowDemo _demo;
        private LobbyScreen _lobbyScreen;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Bu test sahneyi editör yoluyla açar; yalnızca editörde çalışır.");
#endif
            yield return LocalizationSettings.InitializationOperation;
            yield return null; // MatchFlowDemo.Start() çalışsın

            _demo = Object.FindFirstObjectByType<MatchFlowDemo>();
            _lobbyScreen = Object.FindFirstObjectByType<LobbyScreen>();
            Assert.That(_demo, Is.Not.Null);
            Assert.That(_lobbyScreen, Is.Not.Null);
        }

        private static string TextOf(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            Assert.That(go, Is.Not.Null, objectName + " görünmüyor");
            return go.GetComponent<TMP_Text>().text;
        }

        private static void Click(string buttonName)
        {
            GameObject.Find(buttonName).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator BotButtons_RemoveFill_AndCycleLevel()
        {
            Assert.That(_demo.Lobby.BotCount, Is.EqualTo(3));
            Click("BotsButton");
            Assert.That(_demo.Lobby.BotCount, Is.Zero, "botları çıkar");
            Assert.That(GameObject.Find("PlayerRow2"), Is.Null);

            Click("BotsButton");
            Assert.That(_demo.Lobby.BotCount, Is.EqualTo(3), "botla doldur");
            Assert.That(TextOf("PlayerRow2"), Does.Contain("Bot"));

            Assert.That(_demo.Lobby.BotLevel, Is.EqualTo(Kaos.Bots.BotLevel.Medium));
            string before = TextOf("BotLevelButton/Label");
            Click("BotLevelButton");
            Assert.That(_demo.Lobby.BotLevel, Is.EqualTo(Kaos.Bots.BotLevel.Hard));
            Assert.That(TextOf("BotLevelButton/Label"), Is.Not.EqualTo(before));
            yield break;
        }

        [UnityTest]
        public IEnumerator StartsInLobby_ListsFourPlayers_HostFirst()
        {
            Assert.That(_lobbyScreen.IsVisible, Is.True);
            Assert.That(_demo.Flow.State, Is.EqualTo(MatchState.Lobby));
            Assert.That(GameObject.Find("PlayerRow4"), Is.Not.Null);

            string hostRow = TextOf("PlayerRow1");
            string otherRow = TextOf("PlayerRow2");
            Assert.That(hostRow, Does.Contain("1"));
            Assert.That(hostRow.Length, Is.GreaterThan(otherRow.Length), "oda sahibi etiketi");
            Assert.That(_demo.Lobby.IsReady(1), Is.False, "yerel oyuncu henüz hazır değil");
            Assert.That(_demo.Lobby.Players.Where(_demo.Lobby.IsBot).All(_demo.Lobby.IsReady), Is.True, "botlar hazır");
            Assert.That(_demo.Lobby.BotCount, Is.EqualTo(_demo.Lobby.Players.Count - 1), "boş koltuklar botla dolu");
            Assert.That(otherRow, Is.EqualTo(TextOf("PlayerRow3").Replace("2", "1")), "bot satırları aynı biçimde (Bot 1, Bot 2)");
            Assert.That(GameObject.Find("ReadyButton").GetComponentInChildren<TMP_Text>().text, Is.Not.Empty);
            Assert.That(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("ReadyButton"));
            yield break;
        }

        [Test]
        public void FormatCode_SplitsInMiddle()
        {
            Assert.That(LobbyScreen.FormatCode("042917"), Is.EqualTo("042 917"));
            Assert.That(LobbyScreen.FormatCode("12"), Is.EqualTo("12"));
            Assert.That(LobbyScreen.FormatCode(null), Is.Null);
        }

        [UnityTest]
        public IEnumerator PlayerCards_ShowColorsAndReadyTint()
        {
            Color Bg(int n) => GameObject.Find("PlayerCard" + n).GetComponent<UnityEngine.UI.Image>().color;
            Color Swatch(int n) => GameObject.Find("PlayerCard" + n).transform.Find("Swatch").GetComponent<UnityEngine.UI.Image>().color;

            Assert.That(Swatch(1), Is.EqualTo(LobbyScreen.PlayerColors[0]));
            Assert.That(Swatch(2), Is.EqualTo(LobbyScreen.PlayerColors[1]));
            Color waiting = Bg(1); // yerel oyuncu henüz hazır değil
            Assert.That(Bg(2), Is.Not.EqualTo(waiting), "botlar hazır: kartları farklı renkte");
            yield break;
        }

        [UnityTest]
        public IEnumerator RoomCode_ShownFormatted_CopyButtonCopiesPlainCode_AndHidesWithoutCode()
        {
            GameObject group = GameObject.Find("RoomCodeGroup");
            Assert.That(group, Is.Null, "kod verilmedi: grup gizli (ağsız oyun)");

            string copied = null;
            var previous = LobbyScreen.CopyToClipboard;
            LobbyScreen.CopyToClipboard = text => copied = text;
            try
            {
                _lobbyScreen.SetRoomCode("042917");
                group = GameObject.Find("RoomCodeGroup");
                Assert.That(group, Is.Not.Null);
                string shown = GameObject.Find("RoomCodeText").GetComponent<TMP_Text>().text;
                Assert.That(shown, Does.Contain("042 917"));

                string before = GameObject.Find("CopyButton").GetComponentInChildren<TMP_Text>().text;
                Click("CopyButton");
                Assert.That(copied, Does.Contain("042917"), "panoya davet metni ve boşluksuz kod gider");
                Assert.That(Kaos.Network.RoomCode.TryExtract(copied, out string extracted), Is.True);
                Assert.That(extracted, Is.EqualTo("042917"), "katılma ekranı davet metninden kodu çıkarır");
                Assert.That(GameObject.Find("CopyButton").GetComponentInChildren<TMP_Text>().text, Is.Not.EqualTo(before), "\"Kopyalandı\" geri bildirimi");

                _lobbyScreen.SetRoomCode(null);
                Assert.That(GameObject.Find("RoomCodeGroup"), Is.Null);
            }
            finally
            {
                LobbyScreen.CopyToClipboard = previous;
            }

            yield break;
        }

        [UnityTest]
        public IEnumerator HostChoosesTenRounds_ButtonHighlighted()
        {
            Click("Rounds10Button");
            yield return null;

            Assert.That(_demo.Lobby.RoundCount, Is.EqualTo(10));
            var ten = GameObject.Find("Rounds10Button").GetComponent<UnityEngine.UI.Image>().color;
            var five = GameObject.Find("Rounds5Button").GetComponent<UnityEngine.UI.Image>().color;
            Assert.That(ten, Is.Not.EqualTo(five), "seçili düğme farklı renkte");
            Assert.That(GameObject.Find("Rounds15Button").GetComponentInChildren<TMP_Text>().text, Is.EqualTo("15"));
        }

        [UnityTest]
        public IEnumerator Ready_StartsMatchWithChosenRounds()
        {
            Click("Rounds15Button");
            Click("ReadyButton");
            yield return null;

            Assert.That(_lobbyScreen.IsVisible, Is.False);
            Assert.That(_demo.Flow.State, Is.EqualTo(MatchState.Intro));
            Assert.That(_demo.Flow.RoundCount, Is.EqualTo(15));
            Assert.That(_demo.Flow.Participants.Count, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator Final_BackToLobby_ShowsLobbyWithLocalNotReady()
        {
            Click("ReadyButton");
            MatchFlow flow = _demo.Flow;
            var inOrder = RankingCalculator.FromGroups(flow.Participants.Select(p => new[] { p }));
            for (int guard = 0; guard < 200 && flow.State != MatchState.Final; guard++)
            {
                if (flow.State == MatchState.Playing)
                {
                    flow.ReportRoundResult(inOrder);
                }
                else
                {
                    flow.Update(1f);
                }
            }

            Assert.That(flow.State, Is.EqualTo(MatchState.Final));
            yield return null;

            Click("LobbyButton");
            yield return null;

            Assert.That(flow.State, Is.EqualTo(MatchState.Lobby));
            Assert.That(_lobbyScreen.IsVisible, Is.True);
            Assert.That(_demo.Lobby.IsReady(1), Is.False, "lobiye dönünce yeniden hazır olmalı");
            Assert.That(GameObject.Find("ListPanel"), Is.Null, "maç ekranları kapanmalı");
        }
    }
}
