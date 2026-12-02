using System;
using System.Collections.Generic;
using Kaos.Progress;

namespace Kaos.Cosmetics
{
    /// <summary>Bir parçanın bu oyuncu için durumu (dolap ekranı buna göre düğme gösterir).</summary>
    public enum CosmeticState
    {
        /// <summary>Açık ve kuşanılabilir.</summary>
        Owned,

        /// <summary>Seviye yetmiyor.</summary>
        LockedByLevel,

        /// <summary>Altınla alınabilir (yeterli altın var).</summary>
        Buyable,

        /// <summary>Altınla alınır ama altın yetmiyor.</summary>
        TooExpensive,

        /// <summary>Gerçek parayla satılacak (Steam mağazası gelince); şimdilik alınamaz.</summary>
        ComingSoon,

        /// <summary>Sezon ödülü: kendi sezonunda görev puanıyla açılır (B4).</summary>
        LockedBySeason,
    }

    /// <summary>
    /// Kostüm kilitleri, altın satın alma ve kuşanma kuralları (F12.7, karar 2026-12-01 #5). Unity'ye bağlı değildir (testli).
    /// Profil yalnızca bu bilgisayarın sahibine aittir; host bu kararlara karışmaz.
    /// </summary>
    public sealed class CosmeticRules : IUnlockProvider
    {
        private readonly CosmeticCatalog _catalog;
        private readonly ProfileData _profile;

        public CosmeticRules(CosmeticCatalog catalog, ProfileData profile)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _profile = profile ?? throw new ArgumentNullException(nameof(profile));
        }

        public bool IsUnlocked(string itemId) => StateOf(itemId) == CosmeticState.Owned;

        public CosmeticState StateOf(string itemId)
        {
            CosmeticItem item = _catalog.Find(itemId);
            if (item == null)
            {
                return CosmeticState.LockedByLevel;
            }

            if (_profile.OwnsCosmetic(item.id))
            {
                return CosmeticState.Owned;
            }

            switch (item.unlock)
            {
                case CosmeticUnlock.Free:
                    return CosmeticState.Owned;
                case CosmeticUnlock.Level:
                    return _profile.Level >= item.value ? CosmeticState.Owned : CosmeticState.LockedByLevel;
                case CosmeticUnlock.Gold:
                    return _profile.gold >= item.value ? CosmeticState.Buyable : CosmeticState.TooExpensive;
                case CosmeticUnlock.Season:
                    return CosmeticState.LockedBySeason;
                default:
                    return CosmeticState.ComingSoon;
            }
        }

        /// <summary>Altınla satın alır. Başarılıysa altın düşer ve parça profile yazılır (kaydetmek çağıranın işi).</summary>
        public bool TryBuy(string itemId)
        {
            CosmeticItem item = _catalog.Find(itemId);
            if (item == null || StateOf(itemId) != CosmeticState.Buyable)
            {
                return false;
            }

            _profile.gold -= item.value;
            _profile.AddOwnedCosmetic(item.id);
            return true;
        }

        /// <summary>Açık bir parçayı kuşanır. Kilitliyse false.</summary>
        public bool TryEquip(string itemId)
        {
            CosmeticItem item = _catalog.Find(itemId);
            if (item == null || !IsUnlocked(itemId))
            {
                return false;
            }

            _profile.SetEquipped(item.slot, item.id);
            return true;
        }

        /// <summary>
        /// Profilde kuşanılı parçalardan ağ paketi. Kuşanılan parça yoksa, katalogda yoksa ya da artık kilitliyse
        /// (ör. elle düzenlenmiş dosya) yuvanın ilk açık parçası kullanılır.
        /// </summary>
        public CharacterLoadout CurrentLoadout()
        {
            var loadout = new CharacterLoadout(0, 0, 0, 0, 0);
            foreach (CosmeticSlot slot in (CosmeticSlot[])Enum.GetValues(typeof(CosmeticSlot)))
            {
                loadout = loadout.With(slot, EquippedIndex(slot));
            }

            return loadout;
        }

        public int EquippedIndex(CosmeticSlot slot)
        {
            List<CosmeticItem> list = _catalog.ItemsOf(slot);
            string equipped = _profile.EquippedIn(slot);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].id == equipped && IsUnlocked(equipped))
                {
                    return i;
                }
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (IsUnlocked(list[i].id))
                {
                    return i;
                }
            }

            return 0;
        }

        /// <summary>Seviye atlayınca yeni açılan parçalar (bildirim için).</summary>
        public List<CosmeticItem> UnlockedBetween(int levelBefore, int levelAfter)
        {
            var list = new List<CosmeticItem>();
            foreach (CosmeticItem item in _catalog.Items)
            {
                if (item != null && item.unlock == CosmeticUnlock.Level && item.value > levelBefore && item.value <= levelAfter)
                {
                    list.Add(item);
                }
            }

            return list;
        }
    }
}
