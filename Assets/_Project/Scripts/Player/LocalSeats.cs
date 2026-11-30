using System.Collections.Generic;

namespace Kaos.Player
{
    /// <summary>
    /// Yerel oyun koltukları (F18): aynı bilgisayarda en çok 4 oyuncu, her biri bir cihazla (gamepad ya da klavye) oynar.
    /// Cihaz katılma tuşuna basınca ilk boş koltuğu alır; aynı cihaz iki koltuk alamaz. Koltuk numarası (0-3) oyuncu kimliğini belirler
    /// (koltuk 0 = oyuncu 1, koltuk 1 = oyuncu 2...). Unity'ye bağlı değildir; cihazlar yalnızca tamsayı kimliğiyle tanınır.
    /// </summary>
    public sealed class LocalSeats
    {
        public const int MaxSeats = 4;

        // Koltuk sırası = liste sırası; boşalan koltuk -1 olarak kalır (sonradan katılan oraya oturur, kimlikler kaymaz).
        private readonly int[] _devices = { Empty, Empty, Empty, Empty };

        public const int Empty = -1;

        /// <summary>Koltuk dolduğunda (koltuk numarası, cihaz kimliği).</summary>
        public event System.Action<int, int> Joined;

        /// <summary>Koltuk boşaldığında (koltuk numarası, cihaz kimliği).</summary>
        public event System.Action<int, int> Left;

        public int Count
        {
            get
            {
                int count = 0;
                foreach (int d in _devices)
                {
                    if (d != Empty)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool IsFull => Count == MaxSeats;

        /// <summary>Cihazın koltuğu; oturmuyorsa -1.</summary>
        public int SeatOf(int deviceId)
        {
            for (int i = 0; i < MaxSeats; i++)
            {
                if (_devices[i] == deviceId)
                {
                    return i;
                }
            }

            return Empty;
        }

        /// <summary>Koltuktaki cihaz; boşsa -1.</summary>
        public int DeviceAt(int seat) => seat >= 0 && seat < MaxSeats ? _devices[seat] : Empty;

        public bool IsOccupied(int seat) => DeviceAt(seat) != Empty;

        /// <summary>
        /// Cihaz katılır: ilk boş koltuğa oturur. Zaten oturuyorsa, koltuk kalmadıysa ya da kimlik geçersizse false.
        /// </summary>
        public bool TryJoin(int deviceId, out int seat)
        {
            seat = Empty;
            if (deviceId < 0 || SeatOf(deviceId) != Empty)
            {
                return false;
            }

            for (int i = 0; i < MaxSeats; i++)
            {
                if (_devices[i] == Empty)
                {
                    _devices[i] = deviceId;
                    seat = i;
                    Joined?.Invoke(i, deviceId);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Cihaz ayrılır (ör. gamepad çıkarıldı). Oturmuyorsa false.</summary>
        public bool Leave(int deviceId)
        {
            int seat = SeatOf(deviceId);
            if (seat == Empty)
            {
                return false;
            }

            _devices[seat] = Empty;
            Left?.Invoke(seat, deviceId);
            return true;
        }

        public void Clear()
        {
            for (int i = 0; i < MaxSeats; i++)
            {
                _devices[i] = Empty;
            }
        }

        /// <summary>Koltuktaki oyuncunun kimliği (koltuk 0 = oyuncu 1): maçtaki insan oyuncu kimlikleri 1'den başlar.</summary>
        public static int PlayerIdOf(int seat) => seat + 1;

        /// <summary>Oyuncu kimliğinin koltuğu; yerel koltuk kimliği değilse -1.</summary>
        public static int SeatOfPlayer(int playerId) => playerId >= 1 && playerId <= MaxSeats ? playerId - 1 : Empty;

        /// <summary>Dolu koltukların oyuncu kimlikleri (koltuk sırasıyla).</summary>
        public IReadOnlyList<int> PlayerIds()
        {
            var ids = new List<int>();
            for (int i = 0; i < MaxSeats; i++)
            {
                if (_devices[i] != Empty)
                {
                    ids.Add(PlayerIdOf(i));
                }
            }

            return ids;
        }
    }
}
