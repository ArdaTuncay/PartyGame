using System.Collections;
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
    /// DevLobby sahnesini açıp düğmelere basarak geliştirici menüsünün davranışını denetler.
    /// Ağ olmadan: istekler olay olarak yayınlanır; dinleyen yoksa "ağ henüz yok" mesajı çıkar.
    /// </summary>
    public sealed class DevLobbyMenuTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DevLobby.unity";

        private DevLobbyMenu _menu;
        private UnityEngine.UI.Button _hostButton;
        private UnityEngine.UI.Button _joinButton;
        private TMP_InputField _codeInput;

        [UnitySetUp]
        public IEnumerator LoadDevLobby()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Bu test sahneyi editör yoluyla açar; yalnızca editörde çalışır.");
#endif
            yield return LocalizationSettings.InitializationOperation;

            // Sahnedeki gerçek bağlantı parçalarını kapat: bu testler menüyü ağsız denetler ve internete çıkmamalı
            // (yoksa "Oda Kur" gerçek Photon odası açar, arkada kalan bağlantı sonraki testleri bozar).
            RemoveNetworkComponents();
            yield return null; // DevLobbyMenu.Start() çalışsın, silinenler gitsin

            _menu = Object.FindFirstObjectByType<DevLobbyMenu>();
            Assert.That(_menu, Is.Not.Null, "Sahnede DevLobbyMenu yok");
            _hostButton = GameObject.Find("HostButton").GetComponent<UnityEngine.UI.Button>();
            _joinButton = GameObject.Find("JoinButton").GetComponent<UnityEngine.UI.Button>();
            _codeInput = GameObject.Find("CodeInput").GetComponent<TMP_InputField>();
        }

        [TearDown]
        public void CleanUp()
        {
            // ConnectionManager sahneler arası yaşar (DontDestroyOnLoad); sonraki testlere kalmasın.
            RemoveNetworkComponents();
        }

        // Test derlemesi Fusion'a bağlı değil; ağ bileşenleri tür adıyla bulunur.
        private static readonly string[] NetworkComponentNames = { "DevLobbyConnector", "ConnectionManager" };

        private static void RemoveNetworkComponents()
        {
            foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (System.Array.IndexOf(NetworkComponentNames, behaviour.GetType().Name) < 0)
                {
                    continue;
                }

                behaviour.enabled = false; // OnDisable hemen çalışır: menü olaylarından ayrılır
                Object.Destroy(behaviour.GetType().Name == "ConnectionManager" ? (Object)behaviour.gameObject : behaviour);
            }
        }

        [UnityTest]
        public IEnumerator Starts_Idle_WithRoomCodeHidden()
        {
            Assert.That(_menu.StatusKey, Is.EqualTo(DevLobbyTexts.StatusIdle));
            Assert.That(GameObject.Find("RoomCodeGroup"), Is.Null, "oda kodu başta gizli olmalı");
            Assert.That(_hostButton.interactable, Is.True);
            yield break;
        }

        [UnityTest]
        public IEnumerator Join_WithInvalidCode_ShowsTranslatedError()
        {
            _codeInput.text = "12345";
            _joinButton.onClick.Invoke();

            Assert.That(_menu.StatusKey, Is.EqualTo(DevLobbyTexts.ErrorInvalidCode));
            yield return null; // metin bir sonraki karede tablodan gelir

            string shown = GameObject.Find("StatusText").GetComponent<TMP_Text>().text;
            Assert.That(shown, Is.Not.Empty.And.Not.EqualTo(DevLobbyTexts.ErrorInvalidCode), "anahtar değil, çeviri görünmeli");
        }

        [UnityTest]
        public IEnumerator Host_WithoutNetwork_SaysNetworkMissing_AndKeepsButtonsEnabled()
        {
            _hostButton.onClick.Invoke();

            Assert.That(_menu.StatusKey, Is.EqualTo(DevLobbyTexts.StatusNetworkMissing));
            Assert.That(_hostButton.interactable, Is.True);
            Assert.That(_joinButton.interactable, Is.True);
            yield break;
        }

        [UnityTest]
        public IEnumerator Join_WithListener_SendsCode_AndShowsConnecting()
        {
            string received = null;
            _menu.JoinRequested += code => received = code;

            _codeInput.text = "042917";
            _joinButton.onClick.Invoke();

            Assert.That(received, Is.EqualTo("042917"));
            Assert.That(_menu.StatusKey, Is.EqualTo(DevLobbyTexts.StatusConnecting));
            Assert.That(_joinButton.interactable, Is.False, "bağlanırken düğmeler kapalı");
            yield break;
        }

        [UnityTest]
        public IEnumerator Host_WithListener_RaisesRequest_ThenShowsRoomCode()
        {
            bool requested = false;
            _menu.HostRequested += () => requested = true;

            _hostButton.onClick.Invoke();
            Assert.That(requested, Is.True);
            Assert.That(_menu.StatusKey, Is.EqualTo(DevLobbyTexts.StatusConnecting));

            _menu.ShowRoomCode("042917");
            Assert.That(GameObject.Find("RoomCodeGroup"), Is.Not.Null, "oda kodu görünmeli");
            Assert.That(GameObject.Find("RoomCodeValue").GetComponent<TMP_Text>().text, Is.EqualTo("042917"));
            yield break;
        }
    }
}
