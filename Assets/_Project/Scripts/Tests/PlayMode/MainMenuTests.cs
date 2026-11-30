using System.Collections;
using Kaos.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Kaos.Tests.PlayMode
{
    /// <summary>
    /// Menü sahnesini (DevLobby) açıp düğmelere basarak ana menünün davranışını denetler (F09.3).
    /// Ağ olmadan: istekler olay olarak yayınlanır; dinleyen yoksa "ağ henüz yok" mesajı çıkar.
    /// </summary>
    public sealed class MainMenuTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DevLobby.unity";

        private MainMenu _menu;
        private UIScreenManager _screens;
        private Button _host;
        private Button _openJoin;
        private Button _join;
        private Button _back;
        private TMP_InputField _code;

        [UnitySetUp]
        public IEnumerator LoadMenu()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("Bu test sahneyi editör yoluyla açar; yalnızca editörde çalışır.");
#endif
            yield return LocalizationSettings.InitializationOperation;

            // Sahnedeki gerçek bağlantı parçalarını kapat: bu testler menüyü ağsız denetler ve internete çıkmamalı.
            RemoveNetworkComponents();
            yield return null; // MainMenu.Start() çalışsın, silinenler gitsin

            _menu = Object.FindFirstObjectByType<MainMenu>();
            Assert.That(_menu, Is.Not.Null, "Sahnede MainMenu yok");
            _screens = Object.FindFirstObjectByType<UIScreenManager>();
            _host = Find<Button>("HostButton");
            _openJoin = Find<Button>("OpenJoinButton");
            _join = Find<Button>("JoinButton");
            _back = Find<Button>("BackButton");
            _code = Find<TMP_InputField>("CodeInput");
        }

        [TearDown]
        public void CleanUp()
        {
            // ConnectionManager sahneler arası yaşar (DontDestroyOnLoad); sonraki testlere kalmasın.
            RemoveNetworkComponents();
        }

        // Test derlemesi Fusion'a bağlı değil; ağ bileşenleri tür adıyla bulunur.
        private static readonly string[] NetworkComponentNames = { "MainMenuConnector", "ConnectionManager" };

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

        /// <summary>Gizli ekranlardaki nesneler de bulunsun diye pasifler dahil arar.</summary>
        private static T Find<T>(string name) where T : Component
        {
            foreach (T c in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (c.name == name)
                {
                    return c;
                }
            }

            Assert.Fail($"Sahnede {name} yok");
            return null;
        }

        [UnityTest]
        public IEnumerator Starts_OnMainScreen_Idle()
        {
            yield return null;
            Assert.That(_menu.StatusKey, Is.EqualTo(DevLobbyTexts.StatusIdle));
            Assert.That(_host.gameObject.activeInHierarchy, Is.True, "ana ekran açık olmalı");
            Assert.That(_join.gameObject.activeInHierarchy, Is.False, "katıl ekranı başta kapalı");
        }

        [UnityTest]
        public IEnumerator Join_OpensCodeScreen_BackReturns()
        {
            _openJoin.onClick.Invoke();
            yield return null;
            Assert.That(_join.gameObject.activeInHierarchy, Is.True);
            Assert.That(_host.gameObject.activeInHierarchy, Is.False);

            _back.onClick.Invoke();
            yield return null;
            Assert.That(_host.gameObject.activeInHierarchy, Is.True);
            Assert.That(_join.gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator Join_WithInvalidCode_ShowsTranslatedError()
        {
            _openJoin.onClick.Invoke();
            _code.text = "12a";
            _join.onClick.Invoke();
            yield return null;

            Assert.That(_menu.StatusKey, Is.EqualTo(DevLobbyTexts.ErrorInvalidCode));
            string shown = GameObject.Find("StatusText").GetComponent<TMP_Text>().text;
            Assert.That(shown, Is.Not.Empty.And.Not.EqualTo(DevLobbyTexts.ErrorInvalidCode), "anahtar değil, çeviri görünmeli");
        }

        [UnityTest]
        public IEnumerator Host_WithoutNetwork_SaysNetworkMissing_AndKeepsButtonsEnabled()
        {
            _host.onClick.Invoke();
            yield return null;
            Assert.That(_menu.StatusKey, Is.EqualTo(DevLobbyTexts.StatusNetworkMissing));
            Assert.That(_host.interactable, Is.True);
        }

        [UnityTest]
        public IEnumerator Join_WithListener_SendsCode_AndShowsConnecting()
        {
            string received = null;
            _menu.JoinRequested += code => received = code;
            _openJoin.onClick.Invoke();
            _code.text = "042 917";
            _join.onClick.Invoke();
            yield return null;

            Assert.That(received, Is.EqualTo("042917"));
            Assert.That(_menu.StatusKey, Is.EqualTo(DevLobbyTexts.StatusConnecting));
            Assert.That(_join.interactable, Is.False, "bağlanırken düğmeler kapalı");
        }

        [UnityTest]
        public IEnumerator Solo_WithListener_RaisesRequest()
        {
            bool requested = false;
            _menu.SoloRequested += () => requested = true;
            Find<Button>("SoloButton").onClick.Invoke();
            yield return null;
            Assert.That(requested, Is.True);
            Assert.That(_menu.StatusKey, Is.EqualTo(DevLobbyTexts.StatusConnecting));
        }
    }
}
