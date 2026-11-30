using Kaos.Settings;
using Unity.Cinemachine;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>Cinemachine kamerasına eklenen sarsıntı: kamera konumunun en sonuna küçük bir kayma ve yuvarlanma ekler.</summary>
    [AddComponentMenu("")] // Menüde görünmesin; LocalPlayerCamera çalışırken ekler.
    public sealed class ScreenShakeExtension : CinemachineExtension
    {
        private int _steppedFrame = -1;

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage,
            ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize)
            {
                return;
            }

            if (_steppedFrame != Time.frameCount)
            {
                _steppedFrame = Time.frameCount;
                ScreenShake.Model.Step(Time.unscaledDeltaTime);
            }

            if (GameSettings.Current.reduceMotion)
            {
                ScreenShake.Model.Clear();
                return;
            }

            Vector3 offset = ScreenShake.Model.Offset(out float roll);
            if (roll == 0f && offset == Vector3.zero)
            {
                return;
            }

            Quaternion orientation = state.GetFinalOrientation();
            state.PositionCorrection += orientation * offset;
            state.OrientationCorrection *= Quaternion.Euler(0f, 0f, roll);
        }
    }
}
