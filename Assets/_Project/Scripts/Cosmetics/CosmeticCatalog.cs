using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Cosmetics
{
    /// <summary>
    /// Oyundaki tüm kostüm parçalarının listesi (F12.2). Her bilgisayarda aynı dosyadır; ağda parça kimliği yerine
    /// yuvadaki sıra numarası gönderilir (<see cref="CharacterLoadout"/>). Bu yüzden yeni parçalar yuvasının sonuna eklenir.
    /// </summary>
    [CreateAssetMenu(menuName = "KAOS/Cosmetic Catalog", fileName = "CosmeticCatalog")]
    public sealed class CosmeticCatalog : ScriptableObject
    {
        /// <summary>Oyunun kullandığı katalog (Resources'tan okunur).</summary>
        public const string ResourcePath = "CosmeticCatalog";

        [SerializeField] private List<CosmeticItem> items = new List<CosmeticItem>();

        private static CosmeticCatalog _loaded;

        public IReadOnlyList<CosmeticItem> Items => items;

        /// <summary>Resources'taki katalog (yoksa null; görsel eksikliği oyunu bozmaz).</summary>
        public static CosmeticCatalog Load()
        {
            if (_loaded == null)
            {
                _loaded = Resources.Load<CosmeticCatalog>(ResourcePath);
            }

            return _loaded;
        }

        /// <summary>Testler ve editör araçları için: listeyi değiştirir.</summary>
        public void SetItems(IEnumerable<CosmeticItem> newItems)
        {
            items = new List<CosmeticItem>(newItems);
        }

        /// <summary>Bir yuvanın parçaları, katalogdaki sırayla.</summary>
        public List<CosmeticItem> ItemsOf(CosmeticSlot slot)
        {
            var list = new List<CosmeticItem>();
            foreach (CosmeticItem item in items)
            {
                if (item != null && item.slot == slot)
                {
                    list.Add(item);
                }
            }

            return list;
        }

        public CosmeticItem Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            foreach (CosmeticItem item in items)
            {
                if (item != null && item.id == id)
                {
                    return item;
                }
            }

            return null;
        }

        /// <summary>Parçanın yuvasındaki sırası; yoksa -1.</summary>
        public int IndexInSlot(string id)
        {
            CosmeticItem target = Find(id);
            if (target == null)
            {
                return -1;
            }

            List<CosmeticItem> list = ItemsOf(target.slot);
            return list.IndexOf(target);
        }

        /// <summary>Yuvadaki sıraya göre parça; aralık dışındaysa yuvanın ilk parçası (ya da null).</summary>
        public CosmeticItem At(CosmeticSlot slot, int index)
        {
            List<CosmeticItem> list = ItemsOf(slot);
            if (list.Count == 0)
            {
                return null;
            }

            return index >= 0 && index < list.Count ? list[index] : list[0];
        }
    }
}
