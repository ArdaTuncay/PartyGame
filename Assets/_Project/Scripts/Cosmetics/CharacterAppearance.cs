using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Cosmetics
{
    /// <summary>
    /// Kostümü bir modele giydirir (F12.3): karakter modelini kurar, başlık/sırtlık parçalarını gizler ya da başka bir karakterden
    /// aktarır (hepsi aynı KayKit iskeletini kullanır; kemikler adla eşlenir), el yuvalarına (handslot.r / handslot.l) nesne takar.
    /// Yalnızca görüntüdür: eklenen hiçbir parçada çarpışma kutusu kalmaz (kural: kozmetikte çarpışma yasak).
    /// Hem oyundaki karakter (CharacterModelView) hem dolap önizlemesi bunu kullanır.
    /// </summary>
    public static class CharacterAppearance
    {
        public const string RightHandBone = "handslot.r";
        public const string LeftHandBone = "handslot.l";

        private static readonly string[] HeadSuffixes = { "_Helmet", "_HelmetVisor", "_Hat", "_BearHat", "_Mask" };
        private static readonly string[] BackSuffixes = { "_Cape", "_Quiver" };

        /// <summary>Parça adı hangi yuvaya ait (ör. Mage_Hat → Head)? Hiçbiri değilse Body (gövdenin kalıcı parçası).</summary>
        public static CosmeticSlot PartSlotOf(string partName)
        {
            if (string.IsNullOrEmpty(partName))
            {
                return CosmeticSlot.Body;
            }

            foreach (string suffix in HeadSuffixes)
            {
                if (partName.EndsWith(suffix, System.StringComparison.Ordinal))
                {
                    return CosmeticSlot.Head;
                }
            }

            foreach (string suffix in BackSuffixes)
            {
                if (partName.EndsWith(suffix, System.StringComparison.Ordinal))
                {
                    return CosmeticSlot.Back;
                }
            }

            return CosmeticSlot.Body;
        }

        /// <summary>
        /// Modeli kurar ve kostümü giydirir. <paramref name="parent"/> altına yeni bir model nesnesi koyar ve onu döndürür
        /// (eski modeli silmek çağıranın işi). Katalog ya da karakter parçası yoksa null.
        /// </summary>
        public static GameObject Build(CosmeticCatalog catalog, CharacterLoadout loadout, Transform parent)
        {
            if (catalog == null || parent == null)
            {
                return null;
            }

            CosmeticItem body = catalog.At(CosmeticSlot.Body, loadout.Body);
            if (body == null || body.prefab == null)
            {
                return null;
            }

            GameObject model = Object.Instantiate(body.prefab, parent, false);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            Dress(catalog, loadout, model);
            return model;
        }

        /// <summary>Kurulmuş bir modele baş, sırt ve el parçalarını giydirir.</summary>
        public static void Dress(CosmeticCatalog catalog, CharacterLoadout loadout, GameObject model)
        {
            ApplyPartSlot(catalog, CosmeticSlot.Head, loadout.Head, model);
            ApplyPartSlot(catalog, CosmeticSlot.Back, loadout.Back, model);
            AttachHandItem(catalog.At(CosmeticSlot.RightHand, loadout.RightHand), model, RightHandBone);
            AttachHandItem(catalog.At(CosmeticSlot.LeftHand, loadout.LeftHand), model, LeftHandBone);
            StripColliders(model);
            AddOutline(model);
            ApplySignature(model);
        }

        /// <summary>Kafa büyütme oranı (KAOS'un sevimli, iri kafalı görünümü).</summary>
        public const float HeadScale = 1.18f;

        /// <summary>
        /// KAOS imzası (Aşama A2): biraz daha iri kafa ve oynak gözler. Hem oyundaki karakterde hem menü/dolap önizlemesinde.
        /// </summary>
        public static void ApplySignature(GameObject model)
        {
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "head")
                {
                    t.localScale = Vector3.one * HeadScale;
                    break;
                }
            }

            if (model.GetComponentInChildren<Kaos.Effects.GooglyEyes>(true) == null)
            {
                Kaos.Effects.GooglyEyes.Attach(model);
            }
        }

        private static Material _outline;

        /// <summary>Toon kenar çizgisi (F11.1): her görünen parçaya ikinci malzeme olarak eklenir (Resources/KaosOutline).</summary>
        public static void AddOutline(GameObject model)
        {
            if (_outline == null)
            {
                _outline = Resources.Load<Material>("KaosOutline");
            }

            if (_outline == null || model == null)
            {
                return;
            }

            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is SkinnedMeshRenderer || r is MeshRenderer))
                {
                    continue;
                }

                Material[] current = r.sharedMaterials;
                if (System.Array.IndexOf(current, _outline) >= 0)
                {
                    continue;
                }

                var next = new Material[current.Length + 1];
                current.CopyTo(next, 0);
                next[current.Length] = _outline;
                r.sharedMaterials = next;
            }
        }

        private static void ApplyPartSlot(CosmeticCatalog catalog, CosmeticSlot slot, int index, GameObject model)
        {
            CosmeticItem item = catalog.At(slot, index);
            if (item == null || item.keepOwn)
            {
                return; // Karakterin kendi başlığı/sırtlığı kalır.
            }

            // Kendi parçalarını gizle.
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (PartSlotOf(r.name) == slot)
                {
                    r.gameObject.SetActive(false);
                }
            }

            if (item.prefab == null)
            {
                return; // "Yok".
            }

            SkinnedMeshRenderer anyTarget = model.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Dictionary<string, Transform> bones = BonesByName(model.transform);
            foreach (string partName in item.PartNameList)
            {
                SkinnedMeshRenderer source = FindPart(item.prefab, partName);
                if (source != null && anyTarget != null)
                {
                    TransplantPart(source, anyTarget.transform.parent, bones);
                }
            }
        }

        private static SkinnedMeshRenderer FindPart(GameObject prefab, string partName)
        {
            foreach (SkinnedMeshRenderer r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.name == partName)
                {
                    return r;
                }
            }

            return null;
        }

        /// <summary>İskeletli bir parçayı başka karakterin iskeletine takar: kemikler adla eşlenir.</summary>
        private static void TransplantPart(SkinnedMeshRenderer source, Transform targetParent, Dictionary<string, Transform> bones)
        {
            var go = new GameObject(source.name + "_Cosmetic");
            go.transform.SetParent(targetParent, false);
            go.transform.localPosition = source.transform.localPosition;
            go.transform.localRotation = source.transform.localRotation;
            go.transform.localScale = source.transform.localScale;

            var renderer = go.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = source.sharedMesh;
            renderer.sharedMaterials = source.sharedMaterials;
            renderer.localBounds = source.localBounds;

            var mapped = new Transform[source.bones.Length];
            for (int i = 0; i < mapped.Length; i++)
            {
                Transform sourceBone = source.bones[i];
                mapped[i] = sourceBone != null && bones.TryGetValue(sourceBone.name, out Transform t) ? t : null;
            }

            renderer.bones = mapped;
            if (source.rootBone != null && bones.TryGetValue(source.rootBone.name, out Transform root))
            {
                renderer.rootBone = root;
            }

            renderer.updateWhenOffscreen = false;
        }

        private static void AttachHandItem(CosmeticItem item, GameObject model, string boneName)
        {
            if (item == null || item.prefab == null)
            {
                return;
            }

            Transform bone = FindDeep(model.transform, boneName);
            if (bone == null)
            {
                return;
            }

            GameObject prop = Object.Instantiate(item.prefab, bone, false);
            prop.name = item.id;
            prop.transform.localPosition = Vector3.zero;
            prop.transform.localRotation = Quaternion.identity;
            prop.transform.localScale = Vector3.one;
        }

        private static Dictionary<string, Transform> BonesByName(Transform root)
        {
            var map = new Dictionary<string, Transform>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!map.ContainsKey(t.name))
                {
                    map.Add(t.name, t);
                }
            }

            return map;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            return null;
        }

        private static void StripColliders(GameObject model)
        {
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(c);
                }
                else
                {
                    Object.DestroyImmediate(c);
                }
            }
        }
    }
}
