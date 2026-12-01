using System;
using Kaos.Progress;

namespace Kaos.Cosmetics
{
    /// <summary>
    /// Bu bilgisayarın oyuncusunun kostüm işleri (F12): katalog + profil üzerinden kurallar, satın alma ve kuşanma; değişince haber verir
    /// (ağ tarafı yeni kostümü odaya gönderir). Katalog yoksa (test sahnesi) her şey sessizce devre dışıdır.
    /// </summary>
    public static class CosmeticService
    {
        /// <summary>Kuşanılan kostüm değişti (yeni paket).</summary>
        public static event Action<CharacterLoadout> LoadoutChanged;

        /// <summary>Testler başka katalog verebilir.</summary>
        public static CosmeticCatalog CatalogOverride { get; set; }

        public static CosmeticCatalog Catalog => CatalogOverride != null ? CatalogOverride : CosmeticCatalog.Load();

        /// <summary>Kurallar (katalog yoksa null).</summary>
        public static CosmeticRules Rules
        {
            get
            {
                CosmeticCatalog catalog = Catalog;
                return catalog != null ? new CosmeticRules(catalog, ProfileService.Current) : null;
            }
        }

        /// <summary>Şu an kuşanılı kostüm; katalog yoksa false.</summary>
        public static bool TryGetCurrent(out CharacterLoadout loadout)
        {
            CosmeticRules rules = Rules;
            loadout = rules != null ? rules.CurrentLoadout() : default;
            return rules != null;
        }

        public static bool TryEquip(string itemId)
        {
            CosmeticRules rules = Rules;
            if (rules == null || !rules.TryEquip(itemId))
            {
                return false;
            }

            ProfileService.Save();
            LoadoutChanged?.Invoke(rules.CurrentLoadout());
            return true;
        }

        /// <summary>Altınla satın alır ve hemen kuşanır.</summary>
        public static bool TryBuy(string itemId)
        {
            CosmeticRules rules = Rules;
            if (rules == null || !rules.TryBuy(itemId))
            {
                return false;
            }

            rules.TryEquip(itemId);
            Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.Purchase);
            ProfileService.Save();
            LoadoutChanged?.Invoke(rules.CurrentLoadout());
            return true;
        }

        /// <summary>Paketin parça sıralarını katalogdaki parça sayısına sığdırır (bozuk ya da kötü niyetli paket için).</summary>
        public static CharacterLoadout Clamp(CosmeticCatalog catalog, CharacterLoadout loadout)
        {
            if (catalog == null)
            {
                return loadout;
            }

            foreach (CosmeticSlot slot in (CosmeticSlot[])Enum.GetValues(typeof(CosmeticSlot)))
            {
                int count = catalog.ItemsOf(slot).Count;
                if (loadout[slot] >= count)
                {
                    loadout = loadout.With(slot, 0);
                }
            }

            return loadout;
        }

        /// <summary>Bot ya da ek yerel oyuncu için rastgele (yalnızca ücretsiz ve seviyeli parçalar değil, hepsinden) kostüm.</summary>
        public static CharacterLoadout RandomFor(CosmeticCatalog catalog, Random random)
        {
            if (catalog == null)
            {
                return default;
            }

            return CharacterLoadout.Random(random,
                catalog.ItemsOf(CosmeticSlot.Body).Count,
                catalog.ItemsOf(CosmeticSlot.RightHand).Count,
                catalog.ItemsOf(CosmeticSlot.LeftHand).Count,
                catalog.ItemsOf(CosmeticSlot.Head).Count,
                catalog.ItemsOf(CosmeticSlot.Back).Count);
        }
    }
}
