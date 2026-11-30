using System.Collections.Generic;
using Fusion;
using Fusion.Addons.Physics;
using UnityEngine;

namespace Kaos.Network.Spike
{
    /// <summary>
    /// F01 Adım 9 denemesi: Tut düğmesi (E / gamepad) önündeki oyuncuları ve fizik kutularını iter.
    /// İtme kararını yalnızca host verir; istemci sonucu host'tan alır. Amaç, iki karakter yönteminde
    /// (CharacterController ve Simple KCC) itişin gecikmede tutarlı ve titremesiz görünüp görünmediğini görmek.
    /// </summary>
    public sealed class SpikePusher : NetworkBehaviour
    {
        [Tooltip("İtişin ulaştığı mesafe (karakterin önünde, metre).")]
        [SerializeField] private float reach = 1.2f;

        [Tooltip("İtiş alanının yarıçapı (metre).")]
        [SerializeField] private float radius = 0.9f;

        [Tooltip("İtilen karaktere verilen yatay hız (m/sn).")]
        [SerializeField] private float playerPushSpeed = 12f;

        [Tooltip("İtilen karaktere verilen yukarı hız (m/sn).")]
        [SerializeField] private float playerPushLift = 4f;

        [Tooltip("İtilen kutuya verilen hız değişimi (m/sn).")]
        [SerializeField] private float propPushSpeed = 9f;

        [Tooltip("İki itiş arasındaki en kısa süre (sn).")]
        [SerializeField] private float cooldown = 0.4f;

        [Networked] private NetworkButtons PreviousButtons { get; set; }
        [Networked] private TickTimer Cooldown { get; set; }

        private readonly Collider[] _hits = new Collider[16];
        private readonly HashSet<UnityEngine.Object> _pushed = new HashSet<UnityEngine.Object>();

        public override void FixedUpdateNetwork()
        {
            if (!GetInput(out NetworkInputData input))
            {
                return;
            }

            bool pressed = input.Buttons.WasPressed(PreviousButtons, InputButton.Grab);
            PreviousButtons = input.Buttons;

            // İtişin sonucuna yalnızca host karar verir.
            if (!pressed || !HasStateAuthority || !Cooldown.ExpiredOrNotRunning(Runner))
            {
                return;
            }

            Cooldown = TickTimer.CreateFromSeconds(Runner, cooldown);
            Push();
        }

        private void Push()
        {
            Vector3 forward = transform.forward;
            Vector3 center = transform.position + Vector3.up * 0.9f + forward * reach;
            int count = Runner.GetPhysicsScene().OverlapSphere(center, radius, _hits, ~0, QueryTriggerInteraction.Ignore);

            _pushed.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider hit = _hits[i];
                if (hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                var target = hit.GetComponentInParent<IKnockbackTarget>();
                if (target != null && _pushed.Add((UnityEngine.Object)target))
                {
                    target.ApplyKnockback(forward * playerPushSpeed + Vector3.up * playerPushLift);
                    continue;
                }

                Rigidbody body = hit.attachedRigidbody;
                if (body != null && !body.isKinematic && hit.GetComponentInParent<NetworkRigidbody>() != null && _pushed.Add(body))
                {
                    body.AddForce((forward + Vector3.up * 0.4f).normalized * propPushSpeed, ForceMode.VelocityChange);
                }
            }
        }
    }
}
