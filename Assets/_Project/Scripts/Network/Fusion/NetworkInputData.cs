using Fusion;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>Ağ girdisindeki düğmeler (NetworkButtons bit sırası).</summary>
    public enum InputButton
    {
        Jump = 0,
        Grab = 1,
        EmoteWave = 2,
        EmoteCheer = 3,
    }

    /// <summary>
    /// Bir oyuncunun bir ağ adımındaki girdisi. İstemci bunu host'a gönderir; host bununla karakteri yürütür,
    /// istemci de aynı girdiyle tahmin yapar (gecikme hissedilmesin diye).
    /// Move dünya düzlemindedir (kamera yönü istemcide hesaplanmış olarak gelir).
    /// </summary>
    public struct NetworkInputData : INetworkInput
    {
        public Vector2 Move;
        public NetworkButtons Buttons;

        /// <summary>İstenen emote (0 = yok, 1-6).</summary>
        public byte Emote;
    }
}
