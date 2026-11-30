using System;
using System.Collections.Generic;

namespace Kaos.UI
{
    /// <summary>
    /// Ekran yığını (F09.1): en üstteki ekran görünür ve gamepad odağını alır. Aç = üste koy, Geri = üsttekini kapat.
    /// Kökteki ekran (ör. ana menü) geri ile kapanmaz. Unity'ye bağlı değildir; UIScreenManager bunu sahnedeki ekranlara uygular.
    /// </summary>
    public sealed class ScreenStack<T> where T : class
    {
        private readonly List<T> _items = new List<T>();

        /// <summary>Üstteki ekran değişince (eski üst, yeni üst; ikisi de null olabilir).</summary>
        public event Action<T, T> TopChanged;

        public int Count => _items.Count;

        public T Top => _items.Count > 0 ? _items[_items.Count - 1] : null;

        public bool Contains(T screen) => _items.Contains(screen);

        /// <summary>Ekranı üste koyar. Zaten yığındaysa üstündekiler kapanır (aynı ekran iki kez açılmaz).</summary>
        public void Push(T screen)
        {
            if (screen == null)
            {
                throw new ArgumentNullException(nameof(screen));
            }

            T old = Top;
            int index = _items.IndexOf(screen);
            if (index >= 0)
            {
                _items.RemoveRange(index + 1, _items.Count - index - 1);
            }
            else
            {
                _items.Add(screen);
            }

            Notify(old);
        }

        /// <summary>Geri: üstteki ekranı kapatır. Tek (kök) ekran kaldıysa kapatmaz; kapattıysa true.</summary>
        public bool Back()
        {
            if (_items.Count <= 1)
            {
                return false;
            }

            T old = Top;
            _items.RemoveAt(_items.Count - 1);
            Notify(old);
            return true;
        }

        /// <summary>Yığını tek ekrana indirir (ör. odadan çıkınca ana menü). null verilirse hepsi kapanır.</summary>
        public void Reset(T root)
        {
            T old = Top;
            _items.Clear();
            if (root != null)
            {
                _items.Add(root);
            }

            Notify(old);
        }

        private void Notify(T old)
        {
            if (!ReferenceEquals(old, Top))
            {
                TopChanged?.Invoke(old, Top);
            }
        }
    }
}
