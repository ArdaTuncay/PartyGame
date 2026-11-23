using UnityEngine;

namespace Kaos.Player
{
    /// <summary>
    /// Ham cihaz girdisinden InputFrame üretir. Unity bileşenlerine bağlı değildir, bu yüzden testle denenebilir.
    /// </summary>
    public static class InputFrameBuilder
    {
        /// <summary>
        /// Ekran yönündeki hareketi (W = ekranın yukarısı) kameranın yatay açısına göre dünya yönüne çevirir.
        /// Kamera eğik baktığı için yalnızca Y eksenindeki dönüşü (yaw) dikkate alınır.
        /// </summary>
        /// <param name="rawMove">Cihazdan gelen hareket (x = sağ, y = yukarı/ileri).</param>
        /// <param name="cameraYawDegrees">Kameranın Y eksenindeki açısı (derece).</param>
        public static InputFrame Build(Vector2 rawMove, float cameraYawDegrees, bool jumpHeld, bool grabHeld)
        {
            Vector2 move = Vector2.ClampMagnitude(rawMove, 1f);
            Vector3 world = Quaternion.Euler(0f, cameraYawDegrees, 0f) * new Vector3(move.x, 0f, move.y);

            return new InputFrame
            {
                Move = new Vector2(world.x, world.z),
                JumpHeld = jumpHeld,
                GrabHeld = grabHeld,
            };
        }
    }
}
