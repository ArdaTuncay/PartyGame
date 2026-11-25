using System.Collections.Generic;
using Kaos.Player.Grab;
using UnityEngine;

namespace Kaos.Bots
{
    /// <summary>
    /// Botun bir adımda "gördüğü" dünya. Ağda host her tick'te doldurur (karakter konumları ağ durumundan).
    /// Bot yalnızca bunu görür ve yalnızca InputFrame üretir: insanın göremeyeceği bir şeye dayanamaz, hile yapamaz (vizyon 9).
    /// Konumlar dünya düzleminde (x, z); arena merkezi (0, 0).
    /// </summary>
    public readonly struct BotSnapshot
    {
        public readonly Vector2 SelfPosition;
        public readonly CharacterAction SelfAction;

        /// <summary>Elenmemiş rakiplerin konumları.</summary>
        public readonly IReadOnlyList<Vector2> Rivals;

        /// <summary>Merkezden güvenle durulabilecek en uzak mesafe (m). İtiş Ringi'nde titreyen halkanın içi.</summary>
        public readonly float SafeRadius;

        /// <summary>Ayak yüksekliği (m). Katlı arenalarda (Çöken Zemin) hangi katta olunduğunu bulmak için.</summary>
        public readonly float SelfHeight;

        public BotSnapshot(Vector2 selfPosition, CharacterAction selfAction, IReadOnlyList<Vector2> rivals, float safeRadius,
            float selfHeight = 0f)
        {
            SelfPosition = selfPosition;
            SelfAction = selfAction;
            Rivals = rivals ?? System.Array.Empty<Vector2>();
            SafeRadius = safeRadius;
            SelfHeight = selfHeight;
        }
    }
}
