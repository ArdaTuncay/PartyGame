using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kaos.Cosmetics;
using Kaos.Progress;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Kostüm sistemini denetler (F12): ağ paketi, kilit/altın/kuşanma kuralları, profil alanları, katalog dosyası, giydirme.</summary>
    public sealed class CosmeticTests
    {
        private const string CatalogPath = "Assets/_Project/Resources/CosmeticCatalog.asset";

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void Cleanup()
        {
            foreach (Object o in _created)
            {
                if (o != null)
                {
                    Object.DestroyImmediate(o);
                }
            }

            _created.Clear();
            CosmeticService.CatalogOverride = null;
        }

        private static CosmeticItem Item(string id, CosmeticSlot slot, CosmeticUnlock unlock = CosmeticUnlock.Free, int value = 0) =>
            new CosmeticItem { id = id, slot = slot, unlock = unlock, value = value };

        private CosmeticCatalog TestCatalog()
        {
            var catalog = ScriptableObject.CreateInstance<CosmeticCatalog>();
            _created.Add(catalog);
            catalog.SetItems(new[]
            {
                Item("b0", CosmeticSlot.Body),
                Item("b1", CosmeticSlot.Body, CosmeticUnlock.Level, 5),
                Item("b2", CosmeticSlot.Body, CosmeticUnlock.Gold, 100),
                Item("b3", CosmeticSlot.Body, CosmeticUnlock.Premium),
                Item("r0", CosmeticSlot.RightHand),
                Item("r1", CosmeticSlot.RightHand, CosmeticUnlock.Gold, 50),
                Item("l0", CosmeticSlot.LeftHand),
                Item("h0", CosmeticSlot.Head),
                Item("k0", CosmeticSlot.Back),
            });
            return catalog;
        }

        // ---- Ağ paketi ----

        [Test]
        public void Loadout_PackUnpack_RoundTrips()
        {
            var loadout = new CharacterLoadout(5, 9, 10, 4, 7);
            Assert.That(CharacterLoadout.TryUnpack(loadout.Pack(), out CharacterLoadout back), Is.True);
            Assert.That(back, Is.EqualTo(loadout));

            var zeros = new CharacterLoadout(0, 0, 0, 0, 0);
            Assert.That(zeros.Pack(), Is.Not.EqualTo(0), "Her şeyi 0. parça olan kostüm de 'kostüm yok'tan ayrılmalı");
            Assert.That(CharacterLoadout.TryUnpack(zeros.Pack(), out back) && back.Equals(zeros), Is.True);
            Assert.That(CharacterLoadout.TryUnpack(0, out _), Is.False);
        }

        [Test]
        public void Loadout_ClampsIndices_AndWithChangesOneSlot()
        {
            var loadout = new CharacterLoadout(-3, 99, 1, 2, 3);
            Assert.That(loadout.Body, Is.EqualTo(0));
            Assert.That(loadout.RightHand, Is.EqualTo(CharacterLoadout.MaxIndex));

            CharacterLoadout changed = loadout.With(CosmeticSlot.Head, 7);
            Assert.That(changed.Head, Is.EqualTo(7));
            Assert.That(changed.Back, Is.EqualTo(3));
            Assert.That(changed[CosmeticSlot.LeftHand], Is.EqualTo(1));
        }

        [Test]
        public void Loadout_DefaultForSeat_GivesDifferentCharacters()
        {
            var bodies = Enumerable.Range(0, 4).Select(seat => CharacterLoadout.DefaultForSeat(seat, 6).Body).ToList();
            Assert.That(bodies.Distinct().Count(), Is.EqualTo(4));
        }

        [Test]
        public void Service_Clamp_ReplacesOutOfRangeIndices()
        {
            CosmeticCatalog catalog = TestCatalog();
            CharacterLoadout clamped = CosmeticService.Clamp(catalog, new CharacterLoadout(3, 9, 0, 5, 0));
            Assert.That(clamped.Body, Is.EqualTo(3));
            Assert.That(clamped.RightHand, Is.EqualTo(0));
            Assert.That(clamped.Head, Is.EqualTo(0));
        }

        // ---- Kurallar ----

        [Test]
        public void Rules_StatesFollowLevelGoldAndPremium()
        {
            var profile = new ProfileData();
            var rules = new CosmeticRules(TestCatalog(), profile);

            Assert.That(rules.StateOf("b0"), Is.EqualTo(CosmeticState.Owned));
            Assert.That(rules.StateOf("b1"), Is.EqualTo(CosmeticState.LockedByLevel));
            Assert.That(rules.StateOf("b2"), Is.EqualTo(CosmeticState.TooExpensive));
            Assert.That(rules.StateOf("b3"), Is.EqualTo(CosmeticState.ComingSoon));
            Assert.That(rules.StateOf("unknown"), Is.EqualTo(CosmeticState.LockedByLevel));

            profile.totalXp = ProgressRules.XpToReach(5);
            profile.gold = 100;
            Assert.That(rules.StateOf("b1"), Is.EqualTo(CosmeticState.Owned));
            Assert.That(rules.StateOf("b2"), Is.EqualTo(CosmeticState.Buyable));
        }

        [Test]
        public void Rules_Buy_SpendsGoldOnce_AndOwns()
        {
            var profile = new ProfileData { gold = 120 };
            var rules = new CosmeticRules(TestCatalog(), profile);

            Assert.That(rules.TryBuy("b2"), Is.True);
            Assert.That(profile.gold, Is.EqualTo(20));
            Assert.That(rules.StateOf("b2"), Is.EqualTo(CosmeticState.Owned));
            Assert.That(rules.TryBuy("b2"), Is.False, "İkinci kez satın alınmaz");
            Assert.That(rules.TryBuy("r1"), Is.False, "Altın yetmiyor");
            Assert.That(rules.TryBuy("b3"), Is.False, "Mağaza parçası altınla alınmaz");
            Assert.That(rules.TryBuy("b0"), Is.False, "Ücretsiz parça satın alınmaz");
            Assert.That(profile.gold, Is.EqualTo(20));
        }

        [Test]
        public void Rules_Equip_OnlyUnlocked_AndCurrentLoadoutFallsBack()
        {
            var profile = new ProfileData();
            var rules = new CosmeticRules(TestCatalog(), profile);

            Assert.That(rules.TryEquip("b1"), Is.False);
            Assert.That(rules.CurrentLoadout().Body, Is.EqualTo(0));

            profile.totalXp = ProgressRules.XpToReach(5);
            Assert.That(rules.TryEquip("b1"), Is.True);
            Assert.That(rules.CurrentLoadout().Body, Is.EqualTo(1));

            // Elle düzenlenmiş dosya: kilitli parça kuşanılı görünse de kullanılmaz.
            profile.SetEquipped(CosmeticSlot.Body, "b3");
            Assert.That(rules.CurrentLoadout().Body, Is.EqualTo(0));
        }

        [Test]
        public void Rules_UnlockedBetween_ListsLevelItems()
        {
            var rules = new CosmeticRules(TestCatalog(), new ProfileData());
            Assert.That(rules.UnlockedBetween(4, 5).Select(i => i.id), Is.EquivalentTo(new[] { "b1" }));
            Assert.That(rules.UnlockedBetween(5, 9), Is.Empty);
        }

        // ---- Profil ----

        [Test]
        public void Profile_RoundsAndMatches_GiveGold_HalfWithBotsOnly()
        {
            var data = new ProfileData();
            ProgressResult round = data.ApplyRound("ring", 1, 4, true);
            Assert.That(round.GoldGained, Is.EqualTo(ProgressRules.GoldForRound(1, 4, true)));
            Assert.That(data.gold, Is.EqualTo(round.GoldGained));

            ProgressResult match = data.ApplyMatch(1, 4, false);
            Assert.That(match.GoldGained, Is.EqualTo(ProgressRules.GoldForMatch(1, 4, false)));
            Assert.That(ProgressRules.GoldForMatch(1, 4, false), Is.LessThan(ProgressRules.GoldForMatch(1, 4, true)));
            Assert.That(ProgressRules.GoldForRound(0, 4, true), Is.EqualTo(0));
            Assert.That(ProgressRules.AddGold(ProgressRules.MaxGold, 100), Is.EqualTo(ProgressRules.MaxGold));
        }

        [Test]
        public void Profile_OldVersionFile_LoadsWithEmptyCosmetics()
        {
            string path = Path.Combine(Path.GetTempPath(), "kaos_cosmetic_v1_" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllText(path, "{\"version\":1,\"totalXp\":300,\"gold\":-5}");
                ProfileData data = ProfileStore.Load(path);
                Assert.That(data.version, Is.EqualTo(ProfileData.CurrentVersion));
                Assert.That(data.gold, Is.EqualTo(0));
                Assert.That(data.ownedCosmetics, Is.Not.Null.And.Empty);
                Assert.That(data.EquippedIn(CosmeticSlot.Head), Is.Empty);

                data.AddOwnedCosmetic("x");
                data.AddOwnedCosmetic("x");
                data.SetEquipped(CosmeticSlot.Back, "k0");
                ProfileStore.Save(path, data);
                ProfileData again = ProfileStore.Load(path);
                Assert.That(again.ownedCosmetics, Is.EquivalentTo(new[] { "x" }));
                Assert.That(again.EquippedIn(CosmeticSlot.Back), Is.EqualTo("k0"));
            }
            finally
            {
                foreach (string f in new[] { path, path + ".bak", path + ".tmp" })
                {
                    if (File.Exists(f))
                    {
                        File.Delete(f);
                    }
                }
            }
        }

        // ---- Katalog dosyası ----

        [Test]
        public void Catalog_IsValid()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null, "Katalog Resources'ta olmalı");

            var ids = catalog.Items.Select(i => i.id).ToList();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Count), "Kimlikler tekil olmalı");

            foreach (CosmeticSlot slot in System.Enum.GetValues(typeof(CosmeticSlot)))
            {
                List<CosmeticItem> items = catalog.ItemsOf(slot);
                Assert.That(items.Count, Is.InRange(1, CharacterLoadout.MaxIndex + 1), slot.ToString());
                Assert.That(items[0].unlock, Is.EqualTo(CosmeticUnlock.Free), slot + " yuvasının ilk parçası ücretsiz olmalı (varsayılan)");
            }

            Assert.That(catalog.ItemsOf(CosmeticSlot.Head)[0].keepOwn, Is.True);
            Assert.That(catalog.ItemsOf(CosmeticSlot.Back)[0].keepOwn, Is.True);
            Assert.That(catalog.ItemsOf(CosmeticSlot.Body).Count(i => i.unlock == CosmeticUnlock.Free), Is.GreaterThanOrEqualTo(4),
                "Koltuk başına farklı varsayılan karakter için 4 ücretsiz karakter gerekli");

            foreach (CosmeticItem item in catalog.Items)
            {
                if (item.slot == CosmeticSlot.Body)
                {
                    Assert.That(item.prefab, Is.Not.Null, item.id);
                }

                if (item.prefab != null && (item.slot == CosmeticSlot.Head || item.slot == CosmeticSlot.Back))
                {
                    Assert.That(item.PartNameList, Is.Not.Empty, item.id);
                    foreach (string part in item.PartNameList)
                    {
                        Assert.That(item.prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.name == part), Is.True,
                            item.id + " içinde parça yok: " + part);
                        Assert.That(CharacterAppearance.PartSlotOf(part), Is.EqualTo(item.slot), part);
                    }
                }

                if (item.unlock == CosmeticUnlock.Level)
                {
                    Assert.That(item.value, Is.InRange(2, ProgressRules.MaxLevel), item.id);
                }

                if (item.unlock == CosmeticUnlock.Gold)
                {
                    Assert.That(item.value, Is.GreaterThan(0), item.id);
                }
            }
        }

        [Test]
        public void Catalog_EveryItemAndKeyIsTranslated()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>(CatalogPath);
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            var keys = CosmeticTexts.All.Concat(catalog.Items.Select(i => i.NameKey)).ToList();
            foreach (var table in collection.StringTables)
            {
                var missing = keys.Where(k => string.IsNullOrEmpty(table.GetEntry(k)?.Value)).ToList();
                Assert.That(missing, Is.Empty, table.LocaleIdentifier.Code + ": " + string.Join(", ", missing));
            }
        }

        // ---- Giydirme ----

        [Test]
        public void Appearance_PartSlots()
        {
            Assert.That(CharacterAppearance.PartSlotOf("Mage_Hat"), Is.EqualTo(CosmeticSlot.Head));
            Assert.That(CharacterAppearance.PartSlotOf("Knight_HelmetVisor"), Is.EqualTo(CosmeticSlot.Head));
            Assert.That(CharacterAppearance.PartSlotOf("Ranger_Quiver"), Is.EqualTo(CosmeticSlot.Back));
            Assert.That(CharacterAppearance.PartSlotOf("Knight_Body"), Is.EqualTo(CosmeticSlot.Body));
            Assert.That(CharacterAppearance.PartSlotOf(null), Is.EqualTo(CosmeticSlot.Body));
        }

        [Test]
        public void Appearance_Build_SwapsHeadwear_AttachesHandItems_NoColliders()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CosmeticCatalog>(CatalogPath);
            var parent = new GameObject("AppearanceTest");
            _created.Add(parent);

            int knight = catalog.IndexInSlot("body_knight");
            int mageHat = catalog.IndexInSlot("head_mage_hat");
            int sword = catalog.IndexInSlot("right_sword");
            int shield = catalog.IndexInSlot("left_shield_round");
            int noBack = catalog.IndexInSlot("back_none");
            GameObject model = CharacterAppearance.Build(catalog, new CharacterLoadout(knight, sword, shield, mageHat, noBack), parent.transform);

            Assert.That(model, Is.Not.Null);
            var visible = model.GetComponentsInChildren<SkinnedMeshRenderer>(false).Select(r => r.name).ToList();
            Assert.That(visible, Has.None.EqualTo("Knight_Helmet"), "Kendi kaskı gizlenmeli");
            Assert.That(visible, Has.None.EqualTo("Knight_Cape"), "Sırt 'yok'");
            Assert.That(visible.Any(n => n.StartsWith("Mage_Hat")), Is.True, "Büyücü şapkası aktarılmalı");

            var hat = model.GetComponentsInChildren<SkinnedMeshRenderer>(false).First(r => r.name.StartsWith("Mage_Hat"));
            Assert.That(hat.bones.All(b => b != null && b.IsChildOf(model.transform)), Is.True, "Şapka kemikleri yeni iskelete bağlanmalı");

            Transform right = model.GetComponentsInChildren<Transform>(true).First(t => t.name == CharacterAppearance.RightHandBone);
            Assert.That(right.Find("right_sword"), Is.Not.Null);
            Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty);
        }
    }
}
