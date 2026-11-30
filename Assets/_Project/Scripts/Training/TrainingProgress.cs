using System;

namespace Kaos.Training
{
    /// <summary>Antrenmandaki görevler (sırası ekrandaki liste sırasıdır).</summary>
    public enum TrainingTask
    {
        Move = 0,
        Jump = 1,
        Grab = 2,
        Throw = 3,
        Target = 4,
    }

    /// <summary>
    /// Antrenman ilerlemesi (F17.1): hareket et, zıpla, bir şey tut, fırlat, kuklayı hedef halkaya fırlat. Görevler sırasız yapılabilir
    /// (oyuncu istediğini dener); hepsi bitince antrenman tamamdır. Unity'ye ve ağa bağlı değildir: gözlemleri antrenman sahnesi verir.
    /// </summary>
    public sealed class TrainingProgress
    {
        public const int TaskCount = 5;

        /// <summary>Hareket görevi için yürünmesi gereken toplam mesafe (m).</summary>
        public const float MoveDistance = 4f;

        /// <summary>Tek karede bu kadar (m) uzaklaşma ışınlanma sayılır, hareket görevine eklenmez.</summary>
        public const float TeleportLimit = 3f;

        private readonly bool[] _done = new bool[TaskCount];
        private float _moved;

        /// <summary>Bir görev yeni tamamlandı.</summary>
        public event Action<TrainingTask> TaskCompleted;

        public int DoneCount
        {
            get
            {
                int count = 0;
                foreach (bool d in _done)
                {
                    if (d)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool IsComplete => DoneCount == TaskCount;

        public float MovedMeters => _moved;

        public bool IsDone(TrainingTask task) => _done[(int)task];

        /// <summary>Bu karede yatayda kat edilen mesafe (m). Işınlanma boyutundaki sıçramalar sayılmaz.</summary>
        public void ObserveMove(float distance)
        {
            if (distance <= 0f || distance > TeleportLimit)
            {
                return;
            }

            _moved += distance;
            if (_moved >= MoveDistance)
            {
                Complete(TrainingTask.Move);
            }
        }

        /// <summary>Oyuncu havada (zıplayarak yerden kesildi).</summary>
        public void ObserveJump() => Complete(TrainingTask.Jump);

        /// <summary>Oyuncu bir şey tutuyor.</summary>
        public void ObserveHolding() => Complete(TrainingTask.Grab);

        /// <summary>Oyuncu tuttuğunu güç doldurup bıraktı (fırlattı); otomatik bırakma sayılmaz.</summary>
        public void ObserveThrow() => Complete(TrainingTask.Throw);

        /// <summary>Fırlatılan kukla hedef halkaya girdi.</summary>
        public void ObserveTargetHit() => Complete(TrainingTask.Target);

        private void Complete(TrainingTask task)
        {
            if (_done[(int)task])
            {
                return;
            }

            _done[(int)task] = true;
            TaskCompleted?.Invoke(task);
        }
    }
}
