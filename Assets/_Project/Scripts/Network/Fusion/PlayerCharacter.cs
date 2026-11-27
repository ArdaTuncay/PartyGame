using Fusion;
using Kaos.Player;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Ağdaki oyuncu karakteri (Faz 1 kapsülü).
    /// Hareket yalnızca FixedUpdateNetwork'te, CharacterMotor'un test edilmiş hesabıyla yapılır:
    /// host girdiye göre kesin sonucu hesaplar, girdinin sahibi olan istemci aynı hesabı tahmin olarak yapar.
    /// Konum ve dönüşü Fusion'ın NetworkCharacterController'ı eşler ve geri sarar (resimülasyon).
    /// </summary>
    [RequireComponent(typeof(NetworkCharacterController))]
    public sealed class PlayerCharacter : NetworkBehaviour, ICharacterMotionSource
    {
        [SerializeField] private CharacterMovementSettings movement;

        [Tooltip("Gövdenin görünen parçası; oyuncu rengi buna verilir.")]
        [SerializeField] private Renderer bodyRenderer;

        [Tooltip("Oyuncu renkleri (oyuncu sırasına göre). Faz 12'ye kadar geçici.")]
        [SerializeField] private Material[] playerMaterials;

        [Tooltip("Yerdeyken karakteri zemine bastıran küçük hız. CharacterController ancak aşağı doğru hareket ederken yeri algılar.")]
        [Min(0f)] [SerializeField] private float groundStickSpeed = 2f;

        [Tooltip("Bu yüksekliğin altına düşen karakter doğduğu yere geri konur (Faz 1 test kolaylığı).")]
        [SerializeField] private float respawnBelowY = -10f;

        [Networked] private NetworkButtons PreviousButtons { get; set; }
        [Networked] private float Yaw { get; set; }
        [Networked] private float SinceGrounded { get; set; }
        [Networked] private float SincePressed { get; set; }
        [Networked] private float SinceJumped { get; set; }
        [Networked] private Vector3 SpawnPosition { get; set; }

        private NetworkCharacterController _network;
        private CharacterController _controller;
        private CharacterMotor _motor;

        public Vector3 Velocity => _network != null ? _network.Velocity : Vector3.zero;
        public bool IsGrounded => _network != null && _network.Grounded;
        public float MaxSpeed => movement != null ? movement.MaxSpeed : 0f;

        public override void Spawned()
        {
            _network = GetComponent<NetworkCharacterController>();
            _controller = GetComponent<CharacterController>();
            _motor = new CharacterMotor(movement);

            if (HasStateAuthority)
            {
                Yaw = transform.eulerAngles.y;
                SpawnPosition = transform.position;
                SinceGrounded = JumpState.Never;
                SincePressed = JumpState.Never;
                SinceJumped = JumpState.Never;
            }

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

            float dt = Runner.DeltaTime;
            bool wasGrounded = _network.Grounded;

            Vector3 velocity = _motor.StepVelocity(_network.Velocity, move, wasGrounded, dt);

            var jump = new JumpState
            {
                SinceGrounded = SinceGrounded,
                SincePressed = SincePressed,
                SinceJumped = SinceJumped,
            };
            velocity.y = _motor.StepVertical(velocity.y, wasGrounded, jumpPressed, ref jump, dt, out bool jumped);
            SinceGrounded = jump.SinceGrounded;
            SincePressed = jump.SincePressed;
            SinceJumped = jump.SinceJumped;

            Yaw = _motor.StepYaw(Yaw, move, dt);
            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);

            Vector3 displacement = velocity * dt;
            if (wasGrounded && !jumped && velocity.y <= 0f)
            {
                displacement.y = -groundStickSpeed * dt;
            }

            CollisionFlags hits = _controller.Move(displacement);
            bool grounded = _controller.isGrounded;
            if ((grounded && velocity.y < 0f) || ((hits & CollisionFlags.Above) != 0 && velocity.y > 0f))
            {
                velocity.y = 0f;
            }

            _network.Velocity = velocity;
            _network.Grounded = grounded;

            if (transform.position.y < respawnBelowY)
            {
                _network.Teleport(SpawnPosition);
                _network.Velocity = Vector3.zero;
            }
        }

        private void ApplyPlayerColor()
        {
            if (bodyRenderer == null || playerMaterials == null || playerMaterials.Length == 0)
            {
                return;
            }

            PlayerRef owner = Object.InputAuthority;
            int index = owner.IsRealPlayer ? owner.AsIndex : 0;
            bodyRenderer.sharedMaterial = playerMaterials[Mathf.Abs(index) % playerMaterials.Length];
        }
    }
}
