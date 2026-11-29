using System;
using System.Collections.Generic;
using System.Linq;

namespace Kaos.Settings
{
    /// <summary>Ayar ekranındaki "tıkla, sıradaki değere geç" düğmelerinin saf hesapları (F10.4).</summary>
    public static class SettingsMath
    {
        /// <summary>Ses basamağı: yüzde 10'luk adımlar.</summary>
        public const int VolumeSteps = 10;

        /// <summary>Sıradaki ses değeri (0, 0,1 ... 1); en üstten sonra sıfıra döner.</summary>
        public static float NextVolume(float volume)
        {
            int step = (int)Math.Round(Math.Max(0f, Math.Min(1f, volume)) * VolumeSteps);
            return (step + 1) % (VolumeSteps + 1) / (float)VolumeSteps;
        }

        /// <summary>Sesi "%70" gibi yüzde sayısına çevirir.</summary>
        public static int ToPercent(float volume) => (int)Math.Round(Math.Max(0f, Math.Min(1f, volume)) * 100f);

        /// <summary>Listede sıradaki eleman (sona gelince başa döner); liste boşsa 0.</summary>
        public static int NextIndex(int current, int count)
        {
            return count <= 0 ? 0 : (current + 1) % count;
        }

        /// <summary>Çözünürlük listesini tekilleştirir (yenileme hızı farkları atılır) ve küçükten büyüğe dizer.</summary>
        public static List<(int Width, int Height)> DistinctResolutions(IEnumerable<(int Width, int Height)> all)
        {
            return all.Distinct().OrderBy(r => r.Width).ThenBy(r => r.Height).ToList();
        }

        /// <summary>Verilen çözünürlüğün listedeki yeri; yoksa listenin sonu (en büyük).</summary>
        public static int IndexOfResolution(IReadOnlyList<(int Width, int Height)> list, int width, int height)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Width == width && list[i].Height == height)
                {
                    return i;
                }
            }

            return Math.Max(0, list.Count - 1);
        }
    }
}
