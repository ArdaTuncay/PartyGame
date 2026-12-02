using System.Collections.Generic;
using System.Linq;
using Kaos.Bots;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Yeni dalga mini oyunlarının (Tepe Kralı, Kaos Futbolu, Paket Teslimatı, Kaos Koşusu) ortak yardımcıları: yerde renkli bölge
    /// işaretleri (yalnızca görüntü, ağ nesnesi değil), karakter listesi ve bot görüşü.
    /// </summary>
    public static class ArenaMarkers
    {
        /// <summary>Yerde yuvarlak bölge ve kenar halkası.</summary>
        public static Transform Disc(string name, float radius, Color color, Material baseMaterial)
        {
            var root = new GameObject(name).transform;
            Piece(PrimitiveType.Cylinder, root, new Vector3(0f, 0.03f, 0f), new Vector3(radius * 2f, 0.02f, radius * 2f), color, baseMaterial);
            const int segments = 18;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                Transform post = Piece(PrimitiveType.Cube, root, new Vector3(Mathf.Cos(a) * radius, 0.15f, Mathf.Sin(a) * radius),
                    new Vector3(0.18f, 0.3f, 2f * Mathf.PI * radius / segments * 0.9f), Color.Lerp(color, Color.white, 0.4f), baseMaterial);
                post.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
            }

            return root;
        }

        /// <summary>Yerde dikdörtgen bölge (kale, üs, bitiş çizgisi).</summary>
        public static Transform Rect(string name, Vector3 center, Vector2 size, Color color, Material baseMaterial)
        {
            var root = new GameObject(name).transform;
            root.position = center;
            Piece(PrimitiveType.Cube, root, new Vector3(0f, 0.03f, 0f), new Vector3(size.x, 0.02f, size.y), color, baseMaterial);
            return root;
        }

        public static Transform Piece(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 scale, Color color, Material baseMaterial)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            Material m = baseMaterial != null ? new Material(baseMaterial) : renderer.material;
            m.color = color;
            if (m.HasProperty("_BaseColor"))
            {
                m.SetColor("_BaseColor", color);
            }

            renderer.sharedMaterial = m;
            return go.transform;
        }

        public static IEnumerable<PlayerCharacterKcc> Characters()
        {
            return Object.FindObjectsByType<PlayerCharacterKcc>(FindObjectsSortMode.None)
                .Where(c => c.Object != null && c.Object.IsValid && c.PlayerId != 0);
        }

        public static IEnumerable<GrabbableProp> Props()
        {
            return Object.FindObjectsByType<GrabbableProp>(FindObjectsSortMode.None).Where(p => p.Object != null && p.Object.IsValid);
        }

        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        /// <summary>Oyuncu rengi (takım modunda takım rengi).</summary>
        public static Color ColorOf(int playerId)
        {
            MatchManager match = MatchManager.Instance;
            int slot = match != null ? match.SlotOf(playerId) : 0;
            int colorSlot = match != null ? match.ColorSlotOf(playerId, Mathf.Max(0, slot)) : 0;
            return Kaos.Settings.PlayerPalette.ColorOf(colorSlot);
        }

        /// <summary>Bot görüşü: kovalanacak noktalar dışarıdan verilir (rakip, top, paket...).</summary>
        public static BotSnapshot See(PlayerCharacterKcc body, Player.Grab.CharacterAction action, IEnumerable<Vector2> targets, float halfSize) =>
            new BotSnapshot(Flat(body.transform.position), action, targets.ToList(), halfSize);
    }
}
