using Fusion;
using Fusion.Addons.Physics;
using UnityEngine;

namespace Kaos.Network.Grab
{
    /// <summary>
    /// Tutulabilen fizik nesnesi (kutu; ileride bomba). Tutulunca fiziği kapanır ve tutanın başının üstünde taşınır,
    /// fırlatılınca fiziğe verilen hızla uçar. Konumu NetworkRigidbody eşler; kararları host verir.
    /// </summary>
    [RequireComponent(typeof(NetworkRigidbody))]
    public sealed class GrabbableProp : NetworkBehaviour, IGrabbable
    {
        [Tooltip("Fırlatılınca kendi ekseninde dönme hızı (rad/sn); uçuş daha canlı görünsün diye.")]
        [SerializeField] private float throwSpin = 6f;

        [Tooltip("Fırlatılmadan bırakılınca tutanın önüne doğru verilen hız (m/sn).")]
        [SerializeField] private float dropForwardSpeed = 3f;

        [Networked] private NetworkObject Holder { get; set; }

        /// <summary>En son tutan oyuncunun kimliği (bırakılınca/fırlatılınca da kalır; gol, teslimat için). 0 = kimse.</summary>
        [Networked] public int LastHolderId { get; private set; }

        /// <summary>Şu an biri tutuyor mu?</summary>
        public bool IsHeld => Holder != null;

        /// <summary>Tutan oyuncunun kimliği (tutulmuyorsa 0).</summary>
        public int HolderId => Holder != null && Holder.TryGetComponent(out Spike.PlayerCharacterKcc body) ? body.PlayerId : 0;

        private Rigidbody _body;

        public bool CanBeGrabbed => Holder == null;
        public Vector3 GrabPoint => transform.position;
        public NetworkObject GrabObject => Object;

        public override void Spawned()
        {
            _body = GetComponent<Rigidbody>();
        }

        public void OnGrabbed(PlayerGrab holder)
        {
            Holder = holder.Object;
            LastHolderId = holder.TryGetComponent(out Spike.PlayerCharacterKcc body) ? body.PlayerId : 0;
            _body.isKinematic = true;
        }

        public void OnDropped()
        {
            // Tutanın başında kalmasın: önüne doğru hafifçe düşer.
            Vector3 forward = Holder != null ? Holder.transform.forward : Vector3.zero;
            Holder = null;
            _body.isKinematic = false;
            _body.linearVelocity = forward * dropForwardSpeed;
        }

        public void OnThrown(Vector3 velocity)
        {
            Holder = null;
            _body.isKinematic = false;
            _body.linearVelocity = velocity;
            _body.angularVelocity = transform.right * throwSpin;
        }

        /// <summary>Host: yerine geri koyar (gol/teslimattan sonra). Tutuluyorsa bir şey yapmaz.</summary>
        public void ResetTo(Vector3 position)
        {
            if (!HasStateAuthority || Holder != null)
            {
                return;
            }

            LastHolderId = 0;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.position = position;
            transform.position = position;
        }

        public override void FixedUpdateNetwork()
        {
            if (HasStateAuthority && Runner.IsForward)
            {
                PlayerGrab.History.Record(Object.Id.Raw, Runner.Tick.Raw, transform.position);
            }

            if (!HasStateAuthority || Holder == null)
            {
                return;
            }

            if (!Holder.TryGetComponent(out PlayerGrab holder) || holder.Action != Kaos.Player.Grab.CharacterAction.Holding)
            {
                // Tutan oyundan çıktı ya da elleri boşaldı: düş.
                OnDropped();
                return;
            }

            Vector3 anchor = holder.CarryAnchor + Vector3.up * 0.4f;
            _body.position = anchor;
            _body.rotation = holder.transform.rotation;
            transform.SetPositionAndRotation(anchor, holder.transform.rotation);
        }
    }
}
