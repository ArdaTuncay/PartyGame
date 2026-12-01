using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Kaos.Audio
{
    /// <summary>
    /// Arayüz sesleri (F11.6): seçili düğme değişince gezinme sesi, onay (Enter / A / tıklama) ile tıklama sesi, Esc / B ile geri sesi.
    /// Her düğmeye tek tek bağlanmaz; sahnedeki arayüz girdi modülünü dinler (sahne değişince yenisini bulur).
    /// </summary>
    public sealed class UiSounds : MonoBehaviour
    {
        private InputSystemUIInputModule _module;
        private InputAction _submit;
        private InputAction _cancel;
        private InputAction _click;
        private GameObject _lastSelected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindFirstObjectByType<UiSounds>() != null)
            {
                return;
            }

            var go = new GameObject("UiSounds");
            DontDestroyOnLoad(go);
            go.AddComponent<UiSounds>();
        }

        private void Update()
        {
            EventSystem system = EventSystem.current;
            if (system == null)
            {
                return;
            }

            if (system.currentInputModule != _module)
            {
                Bind(system.currentInputModule as InputSystemUIInputModule);
            }

            GameObject selected = system.currentSelectedGameObject;
            if (selected != _lastSelected)
            {
                // Ekran ilk açılırken (önceki seçim yokken) ses çıkmaz; yalnızca oyuncunun gezinmesi.
                if (_lastSelected != null && selected != null && _lastSelected.activeInHierarchy)
                {
                    AudioService.Play(SoundId.UiMove, 0.6f);
                }

                _lastSelected = selected;
            }
        }

        private void OnDisable() => Bind(null);

        private void Bind(InputSystemUIInputModule module)
        {
            if (_submit != null)
            {
                _submit.performed -= OnSubmit;
            }

            if (_cancel != null)
            {
                _cancel.performed -= OnCancel;
            }

            if (_click != null)
            {
                _click.performed -= OnClick;
            }

            _module = module;
            _submit = module != null && module.submit != null ? module.submit.action : null;
            _cancel = module != null && module.cancel != null ? module.cancel.action : null;
            _click = module != null && module.leftClick != null ? module.leftClick.action : null;
            if (_submit != null)
            {
                _submit.performed += OnSubmit;
            }

            if (_cancel != null)
            {
                _cancel.performed += OnCancel;
            }

            if (_click != null)
            {
                _click.performed += OnClick;
            }
        }

        private void OnSubmit(InputAction.CallbackContext _)
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != null && selected.TryGetComponent(out Selectable s) && s.IsInteractable())
            {
                AudioService.Play(SoundId.UiClick);
            }
        }

        private void OnCancel(InputAction.CallbackContext _) => AudioService.Play(SoundId.UiBack, 0.8f);

        private void OnClick(InputAction.CallbackContext context)
        {
            // Yalnızca basış anı (bırakış değil) ve imleç bir arayüz öğesinin üstündeyse.
            if (context.ReadValue<float>() > 0.5f && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                AudioService.Play(SoundId.UiClick);
            }
        }
    }
}
