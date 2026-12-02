using System.Collections.Generic;
using Fusion;
using Fusion.Addons.SimpleKCC;
using Kaos.Network.Spike;
using Kaos.Player.Grab;
using UnityEngine;

namespace Kaos.Network.Grab
{
    /// <summary>
    /// Oyuncunun tut-fırlat durumu (ağda). Kurallar ve hesaplar Faz 3 ön adımlarındaki saf sınıflardan gelir
    /// (GrabRules, ThrowMath, GrabTargeting); bu sınıf onları ağ adımına bağlar.
    /// Tuş kuralı (botlarla aynı): Tut'a bas → tutar; bırak; yeniden basılı tut → güç dolar; bırak → fırlatır.
    /// Tutulan oyuncu Tut ya da Zıpla'ya basarak kurtulur.
    /// İki nesneyi birlikte değiştiren kararları (tut, fırlat, bırak, kurtul) yalnızca host verir; istemci sonucu alır.
    /// Karakter bu sınıfı kendi FixedUpdateNetwork'ünden Simulate ile çağırır (sıra belli olsun diye).
    /// </summary>
    public sealed class PlayerGrab : NetworkBehaviour, IGrabbable
    {
        // Fırlatılan oyuncu bundan önce yere değse bile "indi" sayılmaz (kalkış anında hâlâ yerde görünebilir).
        private const float MinFlightTime = 0.15f;

        [SerializeField] private GrabThrowSettings settings;


        [Networked] public CharacterAction Action { get; private set; }
        [Networked] private float ActionTimer { get; set; }
        [Networked] private int EscapePresses { get; set; }
        [Networked] private NetworkObject Partner { get; set; }
        [Networked] private NetworkBool ThrowArmed { get; set; }
        [Networked] private float ChargeSeconds { get; set; }
        [Networked] private NetworkButtons PreviousButtons { get; set; }

        private readonly Collider[] _hits = new Collider[16];

        /// <summary>Gecikme telafili tutma için tutulabilir her şeyin son adımlardaki konumu (yalnızca host doldurur).</summary>
        public static readonly GrabHistory History = new GrabHistory();

        /// <summary>Geri sarılınca hedef en fazla bu kadar uzakta olabilir (m); hile/haksızlık sınırı.</summary>
        private const float MaxRewindReach = 2.5f;
        private readonly List<IGrabbable> _candidates = new List<IGrabbable>();
        private readonly List<Vector3> _candidatePoints = new List<Vector3>();

        private GrabRules _rules;
        private SimpleKCC _kcc;
        private IKnockbackTarget _body;

        public GrabThrowSettings Settings => settings;

        /// <summary>
        /// Host: bir karakter (oyuncu, bot ya da NPC) başka bir karakteri tuttu (tutan, tutulan). Mini oyunlar puanlama için dinler
        /// (ör. Kalabalık). Yalnızca host'ta, tutma tamamlandığında tetiklenir.
        /// </summary>
        public static event System.Action<PlayerGrab, PlayerGrab> CharacterGrabbed;

        /// <summary>Host: bir karakter tuttuğu karakteri fırlattı (fırlatan, fırlatılan). Maç ödülleri sayar.</summary>
        public static event System.Action<PlayerGrab, PlayerGrab> CharacterThrown;

        /// <summary>Host: tutulan karakter kurtuldu. Maç ödülleri sayar.</summary>
        public static event System.Action<PlayerGrab> CharacterEscaped;

        /// <summary>Bu karakterin oyuncu kimliği (yoksa 0).</summary>
        public int OwnerId => TryGetComponent(out Spike.PlayerCharacterKcc body) ? body.PlayerId : 0;

        /// <summary>Host: bu karakter tuttuğunu bırakır ve sersemler (ör. Kalabalık'ta yanlış kişiyi tutmanın cezası).</summary>
        public void ForceStun()
        {
            if (!HasStateAuthority)
            {
                return;
            }

            DropPartner();
            SetState(CharacterActionState.Of(CharacterAction.Stunned));
        }

        /// <summary>Fırlatma gücü (0-1): güç halkası gibi görseller için.</summary>
        public float Charge01 => Action == CharacterAction.Holding && ThrowArmed && settings != null
            ? ThrowMath.Charge01(ChargeSeconds, settings.ChargeTime)
            : 0f;

        /// <summary>Tutulan şeyin konacağı nokta (tutanın başının üstü).</summary>
        public Vector3 CarryAnchor => FootPosition + Vector3.up * settings.CarryHeight;

        private Vector3 FootPosition => _kcc != null ? _kcc.Position : transform.position;

        public override void Spawned()
        {
            _rules = new GrabRules(settings);
            _kcc = GetComponent<SimpleKCC>();
            _body = GetComponent<IKnockbackTarget>();
        }

        // ---------------- IGrabbable (oyuncunun kendisi tutulurken) ----------------

        public bool CanBeGrabbed => GrabRules.CanBeGrabbed(Action);
        public Vector3 GrabPoint => FootPosition + Vector3.up;
        public NetworkObject GrabObject => Object;

        public void OnGrabbed(PlayerGrab holder)
        {
            // Elimde bir şey varsa bırakırım (GrabRules: tutan tutulursa elindekini bırakır).
            DropPartner();
            SetState(CharacterActionState.Of(CharacterAction.Held));
            Partner = holder.Object;
        }

        public void OnDropped()
        {
            bool wasHeld = Action == CharacterAction.Held;
            PlayerGrab holder = wasHeld && Partner != null ? Partner.GetComponent<PlayerGrab>() : null;
            if (wasHeld)
            {
                SetState(CharacterActionState.Normal);
            }

            Partner = null;

            // Tutanın başının üstüne düşüp orada kalmasın: önüne doğru kısa bir itişle iner.
            if (holder != null)
            {
                PushAwayFrom(holder);
            }
        }

        public void OnThrown(Vector3 velocity)
        {
            SetState(CharacterActionState.Of(CharacterAction.Thrown));
            Partner = null;
            _body?.ApplyKnockback(velocity);
        }

        // ---------------- Ağ adımı ----------------

        /// <summary>Bir ağ adımı: girdiyi tut-fırlat kurallarına göre işler, harekete ne yapacağını söyler.</summary>
        public GrabStep Simulate(NetworkInputData input, bool hasInput, bool grounded, Vector3 facing)
        {
            bool grabPressed = hasInput && input.Buttons.WasPressed(PreviousButtons, InputButton.Grab);
            bool jumpPressed = hasInput && input.Buttons.WasPressed(PreviousButtons, InputButton.Jump);
            bool grabHeld = hasInput && input.Buttons.IsSet(InputButton.Grab);
            if (hasInput)
            {
                PreviousButtons = input.Buttons;
            }

            if (HasStateAuthority && Runner.IsForward)
            {
                History.Record(Object.Id.Raw, Runner.Tick.Raw, GrabPoint);
            }

            float dt = Runner.DeltaTime;
            CharacterActionState state = GetState();
            bool holdTimeUp = _rules.Step(ref state, dt);
            SetState(state);

            // Ortak ayrıldıysa ya da yok olduysa (oyundan çıktı) serbest kal.
            if ((Action == CharacterAction.Holding || Action == CharacterAction.Held) && Partner == null && HasStateAuthority)
            {
                SetState(CharacterActionState.Normal);
            }

            switch (Action)
            {
                case CharacterAction.Normal:
                    if (grabPressed && HasStateAuthority)
                    {
                        TryGrab(facing);
                    }

                    break;

                case CharacterAction.Holding:
                    if (holdTimeUp && HasStateAuthority)
                    {
                        DropPartner();
                        break;
                    }

                    if (!grabHeld)
                    {
                        if (ThrowArmed && ChargeSeconds > 0f && HasStateAuthority)
                        {
                            ThrowPartner(facing);
                            break;
                        }

                        // Tutma basışı bitti: bundan sonraki basılı tutuş fırlatma gücü doldurur.
                        ThrowArmed = true;
                        ChargeSeconds = 0f;
                    }
                    else if (ThrowArmed)
                    {
                        ChargeSeconds += dt;
                    }

                    break;

                case CharacterAction.Held:
                    if ((grabPressed || jumpPressed) && HasStateAuthority)
                    {
                        RegisterEscapePress();
                    }

                    break;

                case CharacterAction.Thrown:
                    if (grounded && ActionTimer > MinFlightTime)
                    {
                        state = GetState();
                        _rules.Land(ref state);
                        SetState(state);
                    }

                    break;
            }

            return BuildStep();
        }

        /// <summary>Düşüp yeniden doğunca ya da elenince: elindekini bırakır, durumu sıfırlar.</summary>
        public void ResetState()
        {
            if (!HasStateAuthority)
            {
                return;
            }

            if (Action == CharacterAction.Held && Partner != null && Partner.TryGetComponent(out PlayerGrab holder))
            {
                holder.ForgetPartner();
            }

            DropPartner();
            SetState(CharacterActionState.Normal);
            Partner = null;
        }

        private GrabStep BuildStep()
        {
            switch (Action)
            {
                case CharacterAction.Holding:
                    return new GrabStep { CanMove = true, CanJump = false, MoveScale = settings.HoldingSpeedFactor };
                case CharacterAction.Held:
                    var step = new GrabStep();
                    if (Partner != null && Partner.TryGetComponent(out PlayerGrab holder))
                    {
                        step.FollowAnchor = true;
                        step.AnchorPosition = holder.CarryAnchor;
                    }

                    return step;
                case CharacterAction.Thrown:
                    return new GrabStep { Ballistic = true };
                case CharacterAction.Stunned:
                case CharacterAction.Eliminated:
                    return new GrabStep();
                default:
                    return GrabStep.Free;
            }
        }

        // ---------------- Host kararları ----------------

        private void TryGrab(Vector3 facing)
        {
            if (!GrabRules.CanStartGrab(Action))
            {
                return;
            }

            Vector3 self = FootPosition + Vector3.up;
            CollectCandidates(self);
            int pick = GrabTargeting.SelectTarget(self, facing, _candidatePoints, settings.GrabRadius, settings.GrabMaxAngle);
            if (pick < 0)
            {
                return;
            }

            IGrabbable target = _candidates[pick];
            target.OnGrabbed(this);
            SetState(CharacterActionState.Of(CharacterAction.Holding));
            Partner = target.GrabObject;
            ThrowArmed = false;
            ChargeSeconds = 0f;

            if (target is PlayerGrab victim)
            {
                CharacterGrabbed?.Invoke(this, victim);
            }
        }

        /// <summary>Host'ta, bu karakteri uzaktaki bir oyuncu oynuyorsa geri sarılacak adım sayısı; host'un kendi oyuncusu ve botlar için 0.</summary>
        private int RewindTicks()
        {
            PlayerRef owner = Object.InputAuthority;
            if (!HasStateAuthority || owner == PlayerRef.None || owner == Runner.LocalPlayer)
            {
                return 0;
            }

            return GrabHistory.LagTicks(Runner.GetPlayerRtt(owner), Runner.DeltaTime);
        }

        private void CollectCandidates(Vector3 center)
        {
            _candidates.Clear();
            _candidatePoints.Clear();

            // Gecikme telafisi: uzaktaki oyuncu hedefleri ekranda biraz geçmişte görür; onları o ana geri sararak seçeriz.
            int lag = RewindTicks();
            float reach = settings.GrabRadius + 0.5f + (lag > 0 ? MaxRewindReach : 0f);
            int count = Runner.GetPhysicsScene().OverlapSphere(center, reach, _hits, ~0,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var grabbable = _hits[i].GetComponentInParent<IGrabbable>();
                if (grabbable == null || ReferenceEquals(grabbable, this) || !grabbable.CanBeGrabbed ||
                    _candidates.Contains(grabbable))
                {
                    continue;
                }

                Vector3 point = grabbable.GrabPoint;
                if (lag > 0 && grabbable.GrabObject != null &&
                    History.TrySample(grabbable.GrabObject.Id.Raw, Runner.Tick.Raw - lag, out Vector3 past))
                {
                    point = past;
                }

                _candidates.Add(grabbable);
                _candidatePoints.Add(point);
            }
        }

        private void ThrowPartner(Vector3 facing)
        {
            IGrabbable partner = PartnerGrabbable();
            float charge = ThrowMath.Charge01(ChargeSeconds, settings.ChargeTime);
            Vector3 velocity = ThrowMath.Velocity(facing, charge, settings);

            SetState(CharacterActionState.Normal);
            Partner = null;
            ThrowArmed = false;
            ChargeSeconds = 0f;
            partner?.OnThrown(velocity);
            if (partner is PlayerGrab victim)
            {
                CharacterThrown?.Invoke(this, victim);
            }
        }

        /// <summary>Elindekini fırlatmadan bırakır (host).</summary>
        private void DropPartner()
        {
            if (Action != CharacterAction.Holding)
            {
                return;
            }

            IGrabbable partner = PartnerGrabbable();
            SetState(CharacterActionState.Normal);
            Partner = null;
            ThrowArmed = false;
            ChargeSeconds = 0f;
            partner?.OnDropped();
        }

        /// <summary>Tuttuğum oyuncu yeniden doğdu ya da ayrıldı: ona dokunmadan ellerimi boşaltırım.</summary>
        private void ForgetPartner()
        {
            if (Action == CharacterAction.Holding)
            {
                SetState(CharacterActionState.Normal);
            }

            Partner = null;
        }

        private void RegisterEscapePress()
        {
            CharacterActionState state = GetState();
            if (!_rules.RegisterEscapePress(ref state))
            {
                SetState(state);
                return;
            }

            // Kurtuldu: ikimiz de serbest; tutanın önüne doğru kısa bir itişle düşerim.
            if (Partner != null && Partner.TryGetComponent(out PlayerGrab holder))
            {
                holder.ForgetPartner();
                SetState(CharacterActionState.Normal);
                Partner = null;
                PushAwayFrom(holder);
                CharacterEscaped?.Invoke(this);
                return;
            }

            SetState(CharacterActionState.Normal);
            Partner = null;
        }

        private void PushAwayFrom(PlayerGrab holder)
        {
            _body?.ApplyKnockback(holder.transform.forward * settings.EscapePush.x + Vector3.up * settings.EscapePush.y);
        }

        private IGrabbable PartnerGrabbable()
        {
            return Partner != null ? Partner.GetComponent<IGrabbable>() : null;
        }

        private CharacterActionState GetState()
        {
            return new CharacterActionState { Action = Action, Timer = ActionTimer, EscapePresses = EscapePresses };
        }

        private void SetState(CharacterActionState state)
        {
            Action = state.Action;
            ActionTimer = state.Timer;
            EscapePresses = state.EscapePresses;
        }
    }
}
