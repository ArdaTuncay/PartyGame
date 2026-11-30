using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Tek düğmeli bilgi/hata penceresi (F09 Adım 11): "Bir sorun var" + mesaj + "Tamam". Panel ortak arayüz
    /// prefab'larından ilk gösterimde koddan kurulur; tam ekran karartma arkadaki düğmelere tıklamayı engeller.
    /// Kapanınca <see cref="Closed"/> olayı gelir (çağıran odağı geri verir).
    /// </summary>
    public sealed class MessageDialog : MonoBehaviour
    {
        [SerializeField] private GameObject panelPrefab;
        [SerializeField] private GameObject titlePrefab;
        [SerializeField] private GameObject bodyPrefab;
        [SerializeField] private GameObject buttonPrefab;

        private RectTransform _dim;
        private RectTransform _panel;

        /// <summary>Pencere "Tamam" ile kapandı.</summary>
        public event Action Closed;

        public bool IsOpen => _dim != null && _dim.gameObject.activeSelf;

        /// <summary>Şu an gösterilen mesajın çeviri anahtarı (testler için).</summary>
        public string BodyKey { get; private set; }

        private void Awake()
        {
            if (panelPrefab == null || titlePrefab == null || bodyPrefab == null || buttonPrefab == null)
            {
                Debug.LogError("MessageDialog: Inspector'da bağlanmamış prefab var.", this);
                enabled = false;
            }
        }

        /// <summary>Mesajı gösterir (UI tablosundan anahtar). Başlık her zaman genel "Bir sorun var".</summary>
        public void Show(string bodyKey)
        {
            if (!enabled)
            {
                return;
            }

            BodyKey = bodyKey;
            EnsureBuilt();
            for (int i = _panel.childCount - 1; i >= 0; i--)
            {
                Destroy(_panel.GetChild(i).gameObject);
            }

            Instantiate(titlePrefab, _panel).GetComponentInChildren<TMP_Text>(true).text = UiText.Get(DialogTexts.ErrorTitle);
            Instantiate(bodyPrefab, _panel).GetComponentInChildren<TMP_Text>(true).text = UiText.Get(bodyKey);
            GameObject ok = Instantiate(buttonPrefab, _panel);
            ok.GetComponentInChildren<TMP_Text>(true).text = UiText.Get(DialogTexts.Ok);
            ok.GetComponent<Button>().onClick.AddListener(Close);

            _dim.gameObject.SetActive(true);
            _dim.SetAsLastSibling();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(ok);
            }
        }

        /// <summary>Pencereyi kapatır.</summary>
        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _dim.gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private void EnsureBuilt()
        {
            if (_dim != null)
            {
                return;
            }

            var go = new GameObject("DialogDim", typeof(RectTransform), typeof(Image));
            _dim = (RectTransform)go.transform;
            _dim.SetParent(transform, false);
            _dim.anchorMin = Vector2.zero;
            _dim.anchorMax = Vector2.one;
            _dim.offsetMin = _dim.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.88f);

            GameObject panel = Instantiate(panelPrefab, _dim);
            _panel = (RectTransform)panel.transform;
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(0.5f, 0.5f);
            _panel.anchoredPosition = Vector2.zero;
        }
    }
}
