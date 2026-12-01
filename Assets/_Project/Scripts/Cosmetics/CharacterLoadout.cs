using System;

namespace Kaos.Cosmetics
{
    /// <summary>
    /// Bir oyuncunun kuşandığı kostüm (F12.2): her yuva için katalogdaki sıra numarası. Ağda tek bir tamsayı olarak gider
    /// (<see cref="Pack"/>): yuva başına 6 bit (yuvada en çok 64 parça). 0 = paket yok (varsayılan görünüm).
    /// </summary>
    public readonly struct CharacterLoadout : IEquatable<CharacterLoadout>
    {
        public const int SlotCount = 5;
        public const int MaxIndex = 63;
        private const int Bits = 6;

        /// <summary>Pakete eklenen işaret biti: "geçerli kostüm var" (böylece "her şey 0. parça" da 0'dan ayrılır).</summary>
        private const int PresentBit = 1 << 30;

        public readonly int Body;
        public readonly int RightHand;
        public readonly int LeftHand;
        public readonly int Head;
        public readonly int Back;

        public CharacterLoadout(int body, int rightHand, int leftHand, int head = 0, int back = 0)
        {
            Body = Clamp(body);
            RightHand = Clamp(rightHand);
            LeftHand = Clamp(leftHand);
            Head = Clamp(head);
            Back = Clamp(back);
        }

        public int this[CosmeticSlot slot]
        {
            get
            {
                switch (slot)
                {
                    case CosmeticSlot.Body: return Body;
                    case CosmeticSlot.RightHand: return RightHand;
                    case CosmeticSlot.LeftHand: return LeftHand;
                    case CosmeticSlot.Head: return Head;
                    case CosmeticSlot.Back: return Back;
                    default: return 0;
                }
            }
        }

        public CharacterLoadout With(CosmeticSlot slot, int index)
        {
            switch (slot)
            {
                case CosmeticSlot.Body: return new CharacterLoadout(index, RightHand, LeftHand, Head, Back);
                case CosmeticSlot.RightHand: return new CharacterLoadout(Body, index, LeftHand, Head, Back);
                case CosmeticSlot.LeftHand: return new CharacterLoadout(Body, RightHand, index, Head, Back);
                case CosmeticSlot.Head: return new CharacterLoadout(Body, RightHand, LeftHand, index, Back);
                case CosmeticSlot.Back: return new CharacterLoadout(Body, RightHand, LeftHand, Head, index);
                default: return this;
            }
        }

        /// <summary>Ağ için tek tamsayı.</summary>
        public int Pack() =>
            PresentBit | Body | (RightHand << Bits) | (LeftHand << (2 * Bits)) | (Head << (3 * Bits)) | (Back << (4 * Bits));

        /// <summary>Paketten çözer. 0 ya da işaretsiz değer için false (varsayılan görünüm kullanılır).</summary>
        public static bool TryUnpack(int packed, out CharacterLoadout loadout)
        {
            if ((packed & PresentBit) == 0)
            {
                loadout = default;
                return false;
            }

            loadout = new CharacterLoadout(packed & MaxIndex, (packed >> Bits) & MaxIndex, (packed >> (2 * Bits)) & MaxIndex,
                (packed >> (3 * Bits)) & MaxIndex, (packed >> (4 * Bits)) & MaxIndex);
            return true;
        }

        /// <summary>
        /// Koltuğa göre varsayılan kostüm (kostümü bilinmeyen oyuncular için): her koltuk farklı karakter; başlık ve sırtlık
        /// karakterin kendisi, eller boş.
        /// </summary>
        public static CharacterLoadout DefaultForSeat(int seat, int bodyCount)
        {
            int s = Math.Max(0, seat);
            return new CharacterLoadout(bodyCount > 0 ? s % Math.Min(bodyCount, 4) : 0, 0, 0, 0, 0);
        }

        /// <summary>Botlar için rastgele kostüm (yuva başına parça sayısıyla; sayı 0 ise 0).</summary>
        public static CharacterLoadout Random(Random random, int bodyCount, int rightCount, int leftCount, int headCount, int backCount)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            int Pick(int count) => count > 0 ? random.Next(count) : 0;
            return new CharacterLoadout(Pick(bodyCount), Pick(rightCount), Pick(leftCount), Pick(headCount), Pick(backCount));
        }

        private static int Clamp(int value) => value < 0 ? 0 : (value > MaxIndex ? MaxIndex : value);

        public bool Equals(CharacterLoadout other) =>
            Body == other.Body && RightHand == other.RightHand && LeftHand == other.LeftHand && Head == other.Head && Back == other.Back;

        public override bool Equals(object obj) => obj is CharacterLoadout other && Equals(other);

        public override int GetHashCode() => Pack();

        public override string ToString() => $"Body {Body}, Right {RightHand}, Left {LeftHand}, Head {Head}, Back {Back}";
    }
}
