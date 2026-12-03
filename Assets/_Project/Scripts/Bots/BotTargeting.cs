using UnityEngine;

namespace Kaos.Bots
{
    /// <summary>
    /// Botların ortak hedef seçimi (2026-12-04). Eskiden her adımda "en yakın rakip" yeniden seçiliyordu; iki rakip benzer
    /// uzaklıktayken bot ikisi arasında her adımda yön değiştirip yerinde titriyordu. İnsan bir hedefe kilitlenir ve ancak
    /// başka biri belirgin şekilde daha yakına gelince vazgeçer.
    /// </summary>
    public static class BotTargeting
    {
        /// <summary>Başka bir rakibe geçmek için onun bu kadar metre daha yakın olması gerekir.</summary>
        public const float SwitchMargin = 1.5f;

        /// <summary>
        /// Hedefi seçer: önceki hedef hâlâ <paramref name="range"/> içindeyse ve kimse ondan <see cref="SwitchMargin"/> daha yakın
        /// değilse onu korur. Hedef yoksa -1. <paramref name="current"/> güncellenir.
        /// </summary>
        public static int Sticky(BotSnapshot world, ref int current, float range, out float distance)
        {
            int nearest = -1;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < world.Rivals.Count; i++)
            {
                float d = Vector2.Distance(world.SelfPosition, world.Rivals[i]);
                if (d < nearestDistance)
                {
                    nearestDistance = d;
                    nearest = i;
                }
            }

            if (current >= 0 && current < world.Rivals.Count)
            {
                float currentDistance = Vector2.Distance(world.SelfPosition, world.Rivals[current]);
                if (currentDistance <= range && currentDistance - nearestDistance < SwitchMargin)
                {
                    distance = currentDistance;
                    return current;
                }
            }

            current = nearestDistance <= range ? nearest : -1;
            distance = current >= 0 ? nearestDistance : float.MaxValue;
            return current;
        }
    }
}
