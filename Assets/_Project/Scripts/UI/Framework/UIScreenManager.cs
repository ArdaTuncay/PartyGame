using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Kaos.UI
{
    /// <summary>
    /// Ekran yöneticisi (F09.1): ekranları yığınla açar, "Geri" (Esc / B) üstteki ekranı kapatır.
    /// Yalnızca üstteki ekran görünür. Geri tuşu sahnedeki InputSystemUIInputModule'ün "Cancel" eyleminden okunur
    /// (arayüz gezinmesiyle aynı girdi; oyuncu karakterinin girdisinden ayrıdır).
    /// </summary>
    public sealed class UIScreenManager : MonoBehaviour
    {
        [Tooltip("Başta açık olacak ekran (ör. ana menü). Boşsa hiçbiri.")]
        [SerializeField] private UIScreen rootScreen;

        [Tooltip("Bu yöneticinin ekranları (başta hepsi gizlenir).")]
        [SerializeField] private UIScreen[] screens;

        private readonly ScreenStack<UIScreen> _stack = new ScreenStack<UIScreen>();
        private InputAction _cancel;

        public UIScreen Top => _stack.Top;

        private void Awake()
        {
            if (screens != null)
            {
                foreach (UIScreen screen in screens)
                {
                    if (screen != null)
                    {
                        screen.Hide();
                    }
                }
            }

            _stack.TopChanged += OnTopChanged;
            _stack.Reset(rootScreen);
        }

        private void OnEnable()
        {
            var module = FindFirstObjectByType<InputSystemUIInputModule>();
            _cancel = module != null && module.cancel != null ? module.cancel.action : null;
            if (_cancel != null)
            {
                _cancel.performed += OnCancel;
            }
        }

        private void OnDisable()
        {
            if (_cancel != null)
            {
                _cancel.performed -= OnCancel;
            }
        }

        private void OnDestroy()
        {
            _stack.TopChanged -= OnTopChanged;
        }

        /// <summary>Ekranı açar (üste koyar).</summary>
        public void Open(UIScreen screen) => _stack.Push(screen);

        /// <summary>Üstteki ekranı kapatır (kök hariç). Düğmelerden de çağrılabilir.</summary>
        public void Back()
        {
            if (_stack.Top != null && _stack.Top.ClosesOnBack)
            {
                _stack.Back();
            }
        }

        /// <summary>Yığını tek ekrana indirir (ör. odadan çıkınca ana menü); null = hepsini kapat.</summary>
        public void ResetTo(UIScreen screen) => _stack.Reset(screen);

        private void OnCancel(InputAction.CallbackContext _) => Back();

        private static void OnTopChanged(UIScreen previous, UIScreen next)
        {
            if (previous != null)
            {
                previous.Hide();
            }

            if (next != null)
            {
                next.Show();
            }
        }
    }
}
