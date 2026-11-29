using System;

namespace Kaos.UI
{
    /// <summary>Duraklatma menüsünün ekranı: kapalı, ana menü ya da "odadan çıkılsın mı?" onayı.</summary>
    public enum PauseState
    {
        Closed,
        Pause,
        ConfirmLeave,
    }

    /// <summary>
    /// Duraklatma menüsünün durum makinesi (F09 Adım 10; Unity'siz, testlenebilir).
    /// Çevrimiçi oyunda oyun durmaz; menü yalnızca bir üst katmandır. Geri (Esc / B): kapalıysa menüyü açar,
    /// menüdeyse kapatır, onaydaysa önceki yere döner. "Ayrıl" düğmesi menüyü atlayıp doğrudan onaya gider.
    /// </summary>
    public sealed class PauseMenuFlow
    {
        private PauseState _returnTo = PauseState.Closed;

        public PauseState State { get; private set; } = PauseState.Closed;

        public bool IsOpen => State != PauseState.Closed;

        public event Action Changed;

        /// <summary>Geri tuşu (Esc / B).</summary>
        public void Back()
        {
            switch (State)
            {
                case PauseState.Closed:
                    Set(PauseState.Pause);
                    break;
                case PauseState.Pause:
                    Set(PauseState.Closed);
                    break;
                case PauseState.ConfirmLeave:
                    Set(_returnTo);
                    break;
            }
        }

        /// <summary>"Devam" düğmesi.</summary>
        public void Resume() => Set(PauseState.Closed);

        /// <summary>"Odadan Çık" / "Ayrıl" düğmesi: onay sorusunu açar, vazgeçilince geldiği yere döner.</summary>
        public void AskLeave()
        {
            if (State == PauseState.ConfirmLeave)
            {
                return;
            }

            _returnTo = State;
            Set(PauseState.ConfirmLeave);
        }

        /// <summary>"Vazgeç" düğmesi.</summary>
        public void DeclineLeave()
        {
            if (State == PauseState.ConfirmLeave)
            {
                Set(_returnTo);
            }
        }

        /// <summary>Onay verildi; menü kapanır (çıkışı çağıran yapar).</summary>
        public void ConfirmLeave() => Set(PauseState.Closed);

        private void Set(PauseState next)
        {
            if (next == State)
            {
                return;
            }

            State = next;
            Changed?.Invoke();
        }
    }
}
