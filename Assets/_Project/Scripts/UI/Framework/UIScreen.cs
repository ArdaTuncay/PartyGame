using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Bir arayüz ekranı (F09.1): görünür kökü açılıp kapanır; açılınca gamepad için ilk düğme seçili gelir.
    /// Ekranlar UIScreenManager üzerinden açılır. Türeyen ekran OnShown/OnHidden'da kendi metinlerini çizer.
    /// </summary>
    public class UIScreen : MonoBehaviour
    {
        [Tooltip("Açılıp kapanan kök (boşsa bu nesne).")]
        [SerializeField] private GameObject root;

        [Tooltip("Açılınca seçili gelecek düğme (gamepad/klavye ile gezinmek için).")]
        [SerializeField] private Selectable firstSelected;

        [Tooltip("Geri (Esc / B) bu ekranı kapatabilir mi? Ör. maç sonu ekranında hayır.")]
        [SerializeField] private bool closesOnBack = true;

        private GameObject _lastSelected;

        public bool ClosesOnBack => closesOnBack;

        public bool IsVisible => Root.activeSelf;

        private GameObject Root => root != null ? root : gameObject;

        /// <summary>Yönetici çağırır: ekranı gösterir ve odağı verir.</summary>
        public void Show()
        {
            Root.SetActive(true);
            OnShown();
            Focus();
        }

        /// <summary>Yönetici çağırır: ekranı gizler (son seçili düğme hatırlanır, geri dönünce oraya gelinir).</summary>
        public void Hide()
        {
            EventSystem events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null &&
                events.currentSelectedGameObject.transform.IsChildOf(Root.transform))
            {
                _lastSelected = events.currentSelectedGameObject;
            }

            Root.SetActive(false);
            OnHidden();
        }

        private void Focus()
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return;
            }

            GameObject target = _lastSelected != null && _lastSelected.activeInHierarchy
                ? _lastSelected
                : firstSelected != null ? firstSelected.gameObject : null;
            events.SetSelectedGameObject(target);
        }

        protected virtual void OnShown() { }

        protected virtual void OnHidden() { }
    }
}
