using Fusion;
using Fusion.Addons.SimpleKCC;
using Kaos.Player;
using UnityEngine;

namespace Kaos.Network.Spike
{
    /// <summary>
    /// F01 Adım 9 denemesi: aynı karakter, Photon Simple KCC ile.
    /// Yatay hızı bizim CharacterMotor'umuz hesaplar (aynı his); yerçekimi, zıplama itkisi, çarpışma,
    /// ağ eşlemesi ve tahmin düzeltmesini Simple KCC yapar. İtiş, KCC'nin "dinamik hızı" olarak verilir.
    /// </summary>
    [RequireComponent(typeof(SimpleKCC))]
    public sealed class PlayerCharacterKcc : NetworkBehaviour, ICharacterMotionSource, IKnockbackTarget
    {
        [SerializeField] private CharacterMovementSettings movement;

        [Tooltip("Gövdenin görünen parçası; oyuncu rengi buna verilir.")]
        [SerializeField] private Renderer bodyRenderer;

        [Tooltip("Oyuncu renkleri (oyuncu sırasına göre). Faz 12'ye kadar geçici.")]
        [SerializeField] private Material[] playerMaterials;

        [Tooltip("Bu yüksekliğin altına düşen karakter doğduğu yere geri konur.")]
        [SerializeField] private float respawnBelowY = -10f;

        [Tooltip("İtildikten sonra girdinin yok sayıldığı süre (sn): oyuncu savrulmayı hemen iptal edemesin.")]
        [SerializeField] private float knockbackControlLock = 0.35f;

        [Networked] private NetworkButtons PreviousButtons { get; set; }
        [Networked] private float Yaw { get; set; }
        [Networked] private Vector3 HorizontalVelocity { get; set; }
        [Networked] private float SinceGrounded { get; set; }
        [Networked] private float SincePressed { get; set; }
        [Networked] private float SinceJumped { get; set; }
        [Networked] private Vector3 SpawnPosition { get; set; }
        [Networked] private TickTimer KnockbackLock { get; set; }
        [Networked] private float PendingLift { get; set; }

        private SimpleKCC _kcc;
        private CharacterMotor _motor;

        public Vector3 Velocity => _kcc != null ? _kcc.RealVelocity : Vector3.zero;
        public bool IsGrounded => _kcc != null && _kcc.IsGrounded;
        public float MaxSpeed => movement != null ? movement.MaxSpeed : 0f;

        public override void Spawned()
        {
            _kcc = GetComponent<SimpleKCC>();
            _motor = new CharacterMotor(movement);
            _kcc.SetGravity(movement.Gravity);

            if (HasStateAuthority)
            {
                Yaw = transform.eulerAngles.y;
                SpawnPosition = transform.position;
                SinceGrounded = JumpState.Never;
                SincePressed = JumpState.Never;
                SinceJumped = JumpState.Never;
            }

            _kcc.SetLookRotation(0f, Yaw);
            ApplyPlayerColor();
        }

        public override void FixedUpdateNetwork()
        {
            Vector2 move = Vector2.zero;
            bool jumpPressed = false;
            if (GetInput(out NetworkInputData input))
            {
                move = input.Move;
                jumpPressed = input.Buttons.WasPressed(PreviousButtons, InputButton.Jump);
                PreviousButtons = input.Buttons;
            }

            bool locked = !KnockbackLock.ExpiredOrNotRunning(Runner);
            if (locked)
            {
                move = Vector2.zero;
                jumpPressed = false;
            }

            float dt = Runner.DeltaTime;
            bool grounded = _kcc.IsGrounded;

            // Yatay hız bizim hesabımız; dikey hızı KCC kendi yerçekimiyle yürütür.
            Vector3 horizontal = _motor.StepVelocity(HorizontalVelocity, move, grounded && !locked, dt);
            horizontal.y = 0f;
            HorizontalVelocity = horizontal;

            // Zıplama kararı (coyote time + jump buffer) bizim hesabımızdan; sonucu KCC'ye itki olarak verilir.
            var jump = new JumpState { SinceGrounded = SinceGrounded, SincePressed = SincePressed, SinceJumped = SinceJumped };
            _motor.StepVertical(_kcc.RealVelocity.y, grounded, jumpPressed, ref jump, dt, out bool jumped);
            SinceGrounded = jump.SinceGrounded;
            SincePressed = jump.SincePressed;
            SinceJumped = jump.SinceJumped;

            Yaw = _motor.StepYaw(Yaw, move, dt);
            _kcc.SetLookRotation(0f, Yaw);
            float impulse = jumped ? _motor.JumpVelocity : 0f;
            impulse += PendingLift;
            PendingLift = 0f;
            _kcc.Move(horizontal, impulse);

            if (transform.position.y < respawnBelowY)
            {
                _kcc.SetPosition(SpawnPosition, true);
                _kcc.ResetVelocity();
                HorizontalVelocity = Vector3.zero;
            }
        }

        public void ApplyKnockback(Vector3 velocity)
        {
            // Yatay savrulma bizim hızımıza; yukarı savrulma bir sonraki adımda KCC'ye zıplama itkisi olarak verilir
            // (Simple KCC dikey hızı dışarıdan ayarlatmıyor).
            HorizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
            PendingLift = Mathf.Max(0f, velocity.y);
            KnockbackLock = TickTimer.CreateFromSeconds(Runner, knockbackControlLock);
        }

        private void ApplyPlayerColor()
        {
            if (bodyRenderer == null || playerMaterials == null || playerMaterials.Length == 0)
            {
                return;
            }

            bodyRenderer.sharedMaterial = playerMaterials[PlayerSlot.Of(Object.InputAuthority, playerMaterials.Length)];
        }
    }
}
