using Kaos.Player.Grab;
using UnityEngine;

namespace Kaos.Player
{
    /// <summary>Karakter modelinin animasyon durumu (Animator'daki "State" tamsayısı).</summary>
    public enum CharacterAnimState
    {
        Locomotion = 0,
        Airborne = 1,
        Held = 2,
        Thrown = 3,
        Stunned = 4,
        Celebrate = 5,
        Wave = 6,
        PushUps = 7,
        SitFloor = 8,
        LieDown = 9,
        SitUps = 10,
        Taunt = 11,
        Spin = 12,
        Kick = 13,
        PlayDead = 14,
    }

    /// <summary>
    /// Oynanış durumundan animasyon durumunu seçer (F11.5). Yalnızca görüntüdür: oynanışı etkilemez, her bilgisayar kendi karesinde hesaplar.
    /// Unity bileşenlerine bağlı değildir (testli).
    /// </summary>
    public static class CharacterAnimationRules
    {
        /// <summary>Tutulan, uçan ve sersemleyen karakterin animasyonu oyuncunun hareketinden önce gelir.</summary>
        /// <param name="celebrating">Tur kazananı sonuç ekranında: yerdeyken ve bir şeye karışmıyorken sevinç dansı yapar.</param>
        public static CharacterAnimState StateFor(CharacterAction action, bool grounded, bool celebrating = false)
        {
            switch (action)
            {
                case CharacterAction.Held: return CharacterAnimState.Held;
                case CharacterAction.Thrown: return CharacterAnimState.Thrown;
                case CharacterAction.Stunned: return CharacterAnimState.Stunned;
                default:
                    if (!grounded)
                    {
                        return CharacterAnimState.Airborne;
                    }

                    return celebrating && action == CharacterAction.Normal ? CharacterAnimState.Celebrate : CharacterAnimState.Locomotion;
            }
        }

        /// <summary>Emote sayısı (1 selam, 2 sevinç, 3 şınav, 4 yere otur, 5 uzan, 6 mekik, 7 alay, 8 fırıldak, 9 tekme, 10 ölü taklidi).</summary>
        public const int EmoteCount = 10;

        /// <summary>
        /// Emote'u da hesaba katar: 1 selam, 2 sevinç, 3 şınav, 4 yere otur, 5 uzan, 6 mekik, 7 alay, 8 fırıldak, 9 tekme,
        /// 10 ölü taklidi (yalnızca yerde ve serbestken; hareket ağ tarafında emote'u bitirir).
        /// </summary>
        public static CharacterAnimState StateFor(CharacterAction action, bool grounded, bool celebrating, int emote)
        {
            CharacterAnimState state = StateFor(action, grounded, celebrating || emote == 2);
            if (state != CharacterAnimState.Locomotion || action != CharacterAction.Normal)
            {
                return state;
            }

            switch (emote)
            {
                case 1: return CharacterAnimState.Wave;
                case 3: return CharacterAnimState.PushUps;
                case 4: return CharacterAnimState.SitFloor;
                case 5: return CharacterAnimState.LieDown;
                case 6: return CharacterAnimState.SitUps;
                case 7: return CharacterAnimState.Taunt;
                case 8: return CharacterAnimState.Spin;
                case 9: return CharacterAnimState.Kick;
                case 10: return CharacterAnimState.PlayDead;
                default: return state;
            }
        }

        /// <summary>Kollar katmanının hedef ağırlığı: bir şey/birini tutarken kollar öne uzanır.</summary>
        public static float ArmsWeight(CharacterAction action) => action == CharacterAction.Holding ? 1f : 0f;

        /// <summary>Koşu karışımının değeri (0 = durma, 1 = en yüksek hız): yalnızca yatay hız sayılır.</summary>
        public static float SpeedParam(Vector3 velocity, float maxSpeed)
        {
            if (maxSpeed <= 0.0001f)
            {
                return 0f;
            }

            float horizontal = new Vector2(velocity.x, velocity.z).magnitude;
            return Mathf.Clamp01(horizontal / maxSpeed);
        }

        /// <summary>Tutarken bıraktı mı (tutma → normal): fırlatma animasyonu oynatılır.</summary>
        public static bool IsThrowRelease(CharacterAction previous, CharacterAction current)
        {
            return previous == CharacterAction.Holding && current == CharacterAction.Normal;
        }
    }
}
