using UnityEngine;

namespace Kaos.Player
{
    /// <summary>
    /// Karakterin görsel alt nesnesine esneme, öne eğilme, adım sıçraması ve nefes alma uygular.
    /// Yalnızca bu nesneyi (modeli) etkiler; çarpışma kutusu kök nesnededir ve değişmez.
    /// Hareket bilgisini üst nesnelerdeki ICharacterMotionSource'tan okur.
    /// Not: Bu nesnenin merkezi ayak hizasında olmalı (model bir alt nesne olarak yukarı kaydırılır);
    /// böylece basılırken ayaklar yerde kalır.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterVisual : MonoBehaviour
    {
        [Tooltip("Görsel hareket ayarları. Play sırasında değiştirip anında deneyebilirsin.")]
        [SerializeField] private CharacterVisualTuning tuning = CharacterVisualTuning.Default;

        private readonly CharacterVisualSimulator _simulator = new CharacterVisualSimulator();
        private ICharacterMotionSource _source;
        private Vector3 _baseScale;
        private Vector3 _basePosition;
        private Quaternion _baseRotation;

        private void Awake()
        {
            _source = GetComponentInParent<ICharacterMotionSource>();
            if (_source == null)
            {
                Debug.LogWarning("CharacterVisual: üst nesnelerde ICharacterMotionSource yok; efekt kapalı.", this);
                enabled = false;
                return;
            }

            _baseScale = transform.localScale;
            _basePosition = transform.localPosition;
            _baseRotation = transform.localRotation;
        }

        // Görüntü her karede güncellenir; oynanışı ve ağ simülasyonunu etkilemez.
        private void Update()
        {
            VisualPose pose = _simulator.Step(Time.deltaTime, _source.Velocity, _source.IsGrounded, _source.MaxSpeed, tuning);

            transform.localScale = Vector3.Scale(_baseScale, pose.Scale);
            transform.localPosition = _basePosition + Vector3.up * pose.BobOffset;
            transform.localRotation = _baseRotation * Quaternion.Euler(pose.LeanPitch, 0f, 0f);
        }
    }
}
