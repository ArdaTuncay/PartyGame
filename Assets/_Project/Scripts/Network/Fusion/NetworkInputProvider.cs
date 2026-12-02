using Fusion;
using Kaos.Player;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Bu bilgisayardaki oyuncunun girdisini (PlayerInputReader) Fusion'a verir.
    /// Girdi oyuncu başına kalır: her yerel oyuncunun kendi PlayerInputReader'ı vardır (CLAUDE.md).
    /// </summary>
    public sealed class NetworkInputProvider : MonoBehaviour
    {
        [SerializeField] private ConnectionManager connection;
        [SerializeField] private PlayerInputReader reader;

        private void OnEnable()
        {
            if (connection == null || reader == null)
            {
                Debug.LogError("NetworkInputProvider: Inspector'da bağlanmamış alan var.", this);
                enabled = false;
                return;
            }

            connection.InputRequested += OnInputRequested;
        }

        private void OnDisable()
        {
            if (connection != null)
            {
                connection.InputRequested -= OnInputRequested;
            }
        }

        private void OnInputRequested(NetworkRunner runner, NetworkInput input)
        {
            InputFrame frame = reader.ReadFrame();
            var data = new NetworkInputData { Move = frame.Move };
            data.Buttons.Set(InputButton.Jump, frame.JumpHeld);
            data.Buttons.Set(InputButton.Grab, frame.GrabHeld);
            data.Buttons.Set(InputButton.EmoteWave, frame.EmoteWaveHeld);
            data.Buttons.Set(InputButton.EmoteCheer, frame.EmoteCheerHeld);
            data.Emote = (byte)Mathf.Clamp(frame.EmoteRequest, 0, 255);
            input.Set(data);
        }
    }
}
