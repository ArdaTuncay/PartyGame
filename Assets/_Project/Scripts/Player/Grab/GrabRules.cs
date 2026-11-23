using System;

namespace Kaos.Player.Grab
{
    /// <summary>
    /// Tutma, fırlatma, kurtulma ve sersemleme kuralları. İki karakteri birlikte değiştiren işlemler
    /// (tut, fırlat, bırak) burada tek yerde yapılır; böylece ağda host iki tarafı hep tutarlı günceller.
    /// Unity bileşenlerine bağlı değildir; testle denenir.
    /// </summary>
    public sealed class GrabRules
    {
        private readonly GrabThrowSettings _settings;

        public GrabRules(GrabThrowSettings settings)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>Bu durumda karakter yürüyüp zıplayabilir mi?</summary>
        public static bool CanMove(CharacterAction action)
        {
            return action == CharacterAction.Normal || action == CharacterAction.Holding;
        }

        /// <summary>Bu durumda karakter birini tutmaya başlayabilir mi? (Elleri boş ve ayakta olmalı.)</summary>
        public static bool CanStartGrab(CharacterAction action)
        {
            return action == CharacterAction.Normal;
        }

        /// <summary>
        /// Bu durumdaki karakter tutulabilir mi? Tutulan, uçan ya da elenmiş olan tutulamaz;
        /// sersem olan ve birini tutan tutulabilir.
        /// </summary>
        public static bool CanBeGrabbed(CharacterAction action)
        {
            return action == CharacterAction.Normal || action == CharacterAction.Holding || action == CharacterAction.Stunned;
        }

        /// <summary>
        /// Tutmayı dener. Hedef o an birini tutuyorsa onu bırakmak zorunda kalır:
        /// <paramref name="targetDroppedSomething"/> true olur ve çağıran o üçüncü kişiyi Release ile serbest bırakır.
        /// </summary>
        public bool TryGrab(ref CharacterActionState holder, ref CharacterActionState target, out bool targetDroppedSomething)
        {
            targetDroppedSomething = false;
            if (!CanStartGrab(holder.Action) || !CanBeGrabbed(target.Action))
            {
                return false;
            }

            targetDroppedSomething = target.Action == CharacterAction.Holding;
            holder = CharacterActionState.Of(CharacterAction.Holding);
            target = CharacterActionState.Of(CharacterAction.Held);
            return true;
        }

        /// <summary>Fırlatır: tutan normale döner, tutulan uçmaya başlar (hızı ThrowMath verir).</summary>
        public bool Throw(ref CharacterActionState holder, ref CharacterActionState held)
        {
            if (holder.Action != CharacterAction.Holding || held.Action != CharacterAction.Held)
            {
                return false;
            }

            holder = CharacterActionState.Normal;
            held = CharacterActionState.Of(CharacterAction.Thrown);
            return true;
        }

        /// <summary>Fırlatmadan bırakır (kurtulma, süre dolması, tutanın elenmesi): ikisi de normale döner.</summary>
        public void Release(ref CharacterActionState holder, ref CharacterActionState held)
        {
            if (holder.Action == CharacterAction.Holding)
            {
                holder = CharacterActionState.Normal;
            }

            if (held.Action == CharacterAction.Held)
            {
                held = CharacterActionState.Normal;
            }
        }

        /// <summary>Tutulan oyuncunun bir kurtulma basışı. Yeterince basınca true döner; çağıran Release yapar.</summary>
        public bool RegisterEscapePress(ref CharacterActionState held)
        {
            if (held.Action != CharacterAction.Held)
            {
                return false;
            }

            held.EscapePresses++;
            return held.EscapePresses >= _settings.EscapePresses;
        }

        /// <summary>Fırlatılan oyuncu yere değdi: sersemler.</summary>
        public void Land(ref CharacterActionState state)
        {
            if (state.Action == CharacterAction.Thrown)
            {
                state = CharacterActionState.Of(CharacterAction.Stunned);
            }
        }

        /// <summary>Oyuncu elendi (Faz 4). Tuttuğu ya da onu tutan kişiyi serbest bırakmak çağıranın işidir.</summary>
        public static void Eliminate(ref CharacterActionState state)
        {
            state = CharacterActionState.Of(CharacterAction.Eliminated);
        }

        /// <summary>
        /// Zamanı ilerletir. Sersemlik süresi dolunca karakter normale döner.
        /// Tutma süresi dolduysa true döner: çağıran Release ile bırakır (sonsuz tutmayı önler).
        /// </summary>
        public bool Step(ref CharacterActionState state, float deltaTime)
        {
            state.Timer += deltaTime;

            if (state.Action == CharacterAction.Stunned && state.Timer >= _settings.StunDuration)
            {
                state = CharacterActionState.Normal;
                return false;
            }

            return state.Action == CharacterAction.Holding
                   && _settings.MaxHoldTime > 0f
                   && state.Timer >= _settings.MaxHoldTime;
        }
    }
}
