using Fusion;
using Fusion.Addons.SimpleKCC;
using Kaos.Network.Grab;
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


        [Networked] private NetworkButtons PreviousButtons { get; set; }
        [Networked] private float Yaw { get; set; }
        [Networked] private Vector3 HorizontalVelocity { get; set; }
        [Networked] private float SinceGrounded { get; set; }
        [Networked] private float SincePressed { get; set; }
        [Networked] private float SinceJumped { get; set; }
        [Networked] private Vector3 SpawnPosition { get; set; }
        [Networked] private TickTimer KnockbackLock { get; set; }
        [Networked] private float PendingLift { get; set; }
        [Networked] private Vector3 RequestedHorizontal { get; set; } // Geçen adımda KCC'ye verilen yatay hız (duvar algısı).
        [Networked] private NetworkBool SkipBlockCheck { get; set; }   // Savrulmanın ilk adımı: karşılaştıracak önceki hız yok.
        [Networked] private float IdleSeconds { get; set; }             // Girdisiz geçen süre (F17.5; yalnızca host yazar).

        /// <summary>Oyuncu oyun sırasında uzun süredir hiçbir şey yapmıyor (F17.5); sahibine uyarı gösterilir.</summary>
        [Networked] public NetworkBool IsIdle { get; private set; }

        /// <summary>Maçtaki oyuncu kimliği: insanlar Fusion oyuncu numarası, botlar 1001+ (spawner doğururken verir).</summary>
        [Networked] public int PlayerId { get; private set; }

        /// <summary>Maçtaki koltuk sırası (0-3): renk ve doğma noktası.</summary>
        [Networked] private int Slot { get; set; }

        /// <summary>Oyuncu renginin sırası (isim etiketi ve arayüz aynı rengi kullansın diye açık).</summary>
        public int ColorSlot => Slot;

        /// <summary>Doğmadan hemen önce host çağırır (Runner.Spawn onBeforeSpawned).</summary>
        public void InitIdentity(int playerId, int slot)
        {
            PlayerId = playerId;
            Slot = slot;
        }

        private SimpleKCC _kcc;
        private CharacterMotor _motor;
        private PlayerGrab _grab;
        private ICharacterInputSource _botBrain;

        /// <summary>Düşünce doğduğu yere geri gelsin mi? Merkez sahnede evet; mini oyunda hayır (düşen elenir).</summary>
        private bool respawnWhenFallen => FindFirstObjectByType<SpawnPoints>() == null;

        public Vector3 Velocity => _kcc != null ? _kcc.RealVelocity : Vector3.zero;
        public bool IsGrounded => _kcc != null && _kcc.IsGrounded;
        public float MaxSpeed => movement != null ? movement.MaxSpeed : 0f;

        public override void Spawned()
        {
            _kcc = GetComponent<SimpleKCC>();
            _grab = GetComponent<PlayerGrab>();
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

        /// <summary>Maçın tanıtım ya da geri sayım aşamasında mı? (Merkez/lobi sahnesinde maç yokken kilit yok.)</summary>
        private static bool IsInputLockedByMatch
        {
            get
            {
                Match.MatchManager match = Match.MatchManager.Instance;
                return match != null &&
                       (match.State == Kaos.Match.MatchState.Intro || match.State == Kaos.Match.MatchState.Countdown);
            }
        }

        public override void FixedUpdateNetwork()
        {
            Vector2 move = Vector2.zero;
            bool jumpPressed = false;
            bool hasInput = GetInput(out NetworkInputData input);
            bool humanInput = hasInput;

            // Yerel oyun (F18): bu oyuncunun cihazı bu bilgisayardaysa girdi doğrudan cihazdan okunur (ek oyuncularda Fusion girdisi yoktur;
            // ana oyuncuda da, başka oyuncunun gamepad'i onu oynatmasın diye).
            if (HasStateAuthority && PlayerId != 0 && LocalPlayers.TryGetSource(PlayerId, out ICharacterInputSource localSource))
            {
                InputFrame local = localSource.ReadFrame();
                bool wave = hasInput && input.Buttons.IsSet(InputButton.EmoteWave);
                bool cheer = hasInput && input.Buttons.IsSet(InputButton.EmoteCheer);
                input = default;
                input.Buttons.Set(InputButton.EmoteWave, wave || local.EmoteWaveHeld); // Emote: cihazdan ya da ağ girdisinden.
                input.Buttons.Set(InputButton.EmoteCheer, cheer || local.EmoteCheerHeld);
                input.Move = local.Move;
                input.Buttons.Set(InputButton.Jump, local.JumpHeld);
                input.Buttons.Set(InputButton.Grab, local.GrabHeld);
                hasInput = true;
                humanInput = true;
            }
            else if ((!hasInput || Match.MatchManager.DebugAutoPlayHost) && HasStateAuthority && IsBotControlled)
            {
                hasInput = TryReadBotInput(out input);
                humanInput = false;
            }

            // Tanıtım ve 3-2-1 sırasında karakter hareket edemez, zıplayamaz, tutamaz ("Başla!" denene kadar kilit).
            if (hasInput && IsInputLockedByMatch)
            {
                input = default;
            }

            TrackIdle(humanInput, input);

            if (hasInput)
            {
                move = input.Move;
                jumpPressed = input.Buttons.WasPressed(PreviousButtons, InputButton.Jump);
                UpdateEmote(input, move, jumpPressed);
                PreviousButtons = input.Buttons;
            }

            // Mini oyun Tut tuşunu kendisi kullanıyorsa (ör. bombayı fırlatmak) tut-fırlat onu görmez.
            Match.MinigameBase minigame = Match.MatchManager.ActiveMinigame;
            float speedScale = 1f;
            if (minigame != null && PlayerId != 0)
            {
                speedScale = minigame.SpeedMultiplier(PlayerId);
                if (Match.MatchManager.Instance != null)
                {
                    speedScale *= Match.MatchManager.Instance.ModifierSpeedMultiplier; // Kaos Kuralı: hızlı/yavaş tur.
                }

                if (hasInput && minigame.CapturesGrab(PlayerId))
                {
                    if (HasStateAuthority)
                    {
                        minigame.OnCapturedGrab(this, input.Buttons.IsSet(InputButton.Grab));
                    }

                    input.Buttons.Set(InputButton.Grab, false);
                }
            }

            float dt = Runner.DeltaTime;
            bool grounded = _kcc.IsGrounded;
            Vector3 facing = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;

            // Tut-fırlat durumu harekete ne yapacağını söyler (tutuluyor, uçuyor, sersem...).
            GrabStep grab = _grab != null ? _grab.Simulate(input, hasInput, grounded, facing) : GrabStep.Free;
            if (grab.FollowAnchor)
            {
                FollowHolder(grab.AnchorPosition);
                return;
            }

            bool knockedBack = !KnockbackLock.ExpiredOrNotRunning(Runner);
            bool locked = knockedBack || !grab.CanMove;
            Vector2 steer = move;          // Havada yön kontrolü için kilitlenmeden önceki girdi.
            bool recoveryPressed = jumpPressed || BotWantsRecovery(grounded);
            if (locked)
            {
                move = Vector2.zero;
            }

            if (locked || !grab.CanJump)
            {
                jumpPressed = false;
            }

            move *= grab.MoveScale;

            // Yatay hız bizim hesabımız; dikey hızı KCC kendi yerçekimiyle yürütür.
            // Fırlatılan ya da itilen oyuncu (kilit süresince) yavaşlamaz: savrulma mesafesi tutarlı olsun.
            // Uçarken duvara çarptıysa (F03.3) o yöndeki hız silinir: duvara yapışık kalmaz, duvar boyunca kayar.
            Vector3 horizontal = grab.Ballistic || knockedBack
                ? SkipBlockCheck
                    ? HorizontalVelocity
                    : Kaos.Player.Grab.ThrowMath.RemoveBlocked(HorizontalVelocity, RequestedHorizontal, _kcc.RealVelocity)
                : _motor.StepVelocity(HorizontalVelocity, move, grounded && !locked, dt, speedScale);
            SkipBlockCheck = false;

            // Havada yön kontrolü (2026-12-02): fırlatılan/savrulan karakter havadayken biraz yön verebilir; tamamen çaresiz kalmaz.
            if ((grab.Ballistic || knockedBack) && !grounded)
            {
                horizontal += new Vector3(steer.x, 0f, steer.y) * (AirSteerAcceleration * dt);
            }

            // Kurtarma zıplaması: kenarın dışına düşerken bir kez Zıpla ile arenaya geri sıçrar (yere değince yenilenir).
            bool recovered = false;
            if (grounded)
            {
                RecoveryUsed = false;
            }
            else if (!RecoveryUsed && recoveryPressed && TryRecover(ref horizontal))
            {
                recovered = true;
                jumpPressed = false;
            }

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
            if (recovered)
            {
                _kcc.ResetVelocity(); // Düşüş hızı sıfırlanır; kurtarma itkisi her seferinde aynı yüksekliğe çıkarır.
                impulse = RecoveryLift;
            }
            _kcc.Move(horizontal, impulse);
            RequestedHorizontal = horizontal;

            if (transform.position.y < respawnBelowY && respawnWhenFallen)
            {
                _kcc.SetPosition(SpawnPosition, true);
                _kcc.ResetVelocity();
                HorizontalVelocity = Vector3.zero;
                PendingLift = 0f;
                _grab?.ResetState();
            }
        }

        /// <summary>
        /// Bot karakteri (yalnızca host): girdiyi mini oyunun bot beyninden okur ve insan girdisiyle aynı yapıya çevirir.
        /// Beyin oyun başlayınca bir kez kurulur; oyun dışında (tanıtım, sonuç) bot durur.
        /// </summary>
        /// <summary>Bot mu oynatıyor (gerçek bot ya da maç sırasında çıkan oyuncu; yalnızca host'ta anlamlı)?</summary>
        private bool IsBotControlled => PlayerId != 0 && Match.MatchManager.Instance != null &&
                                        (Match.MatchManager.Instance.IsBotControlled(PlayerId) ||
                                         (Match.MatchManager.ActiveMinigame != null && Match.MatchManager.ActiveMinigame.IsNpc(PlayerId)));

        private bool TryReadBotInput(out NetworkInputData input)
        {
            input = default;
            Match.MinigameBase minigame = Match.MatchManager.ActiveMinigame;
            if (minigame == null || !minigame.IsPlaying)
            {
                return false;
            }

            _botBrain ??= minigame.IsNpc(PlayerId)
                ? minigame.CreateNpcBrain(PlayerId, this)
                : minigame.CreateBotBrain(PlayerId, this);
            if (_botBrain == null)
            {
                return false;
            }

            InputFrame frame = _botBrain.ReadFrame();
            input.Move = frame.Move;
            input.Buttons.Set(InputButton.Jump, frame.JumpHeld);
            // Denge (2026-12-01): tur başında botlar kısa süre kimseyi tutmaz; ilk saniyede fırlatılıp elenme olmasın.
            input.Buttons.Set(InputButton.Grab, frame.GrabHeld && minigame.PlayElapsed >= minigame.BotGrabDelaySeconds);
            return true;
        }

        /// <summary>Tutulurken: kendi hareketi yok, tutanın başının üstünde durur.</summary>
        private void FollowHolder(Vector3 anchor)
        {
            HorizontalVelocity = Vector3.zero;
            PendingLift = 0f;
            SkipBlockCheck = true;
            _kcc.Move(Vector3.zero, 0f);
            _kcc.ResetVelocity();
            _kcc.SetPosition(anchor, false);
        }

        private const float AirSteerAcceleration = 7f;
        private const float RecoveryLift = 14f;
        private const float RecoverySpeed = 6.5f;

        [Networked] private NetworkBool RecoveryUsed { get; set; }

        private bool _botRecoveryRolled;
        private bool _botRecoveryWanted;

        /// <summary>
        /// Bot kurtarma kararı (yalnızca host): her havaya kalkışta bir kez zorluğa göre zar atar
        /// (Kolay %30, Orta %60, Zor %90). Böylece botlar da kenardan dönebilir ama her seferinde değil.
        /// </summary>
        private bool BotWantsRecovery(bool grounded)
        {
            if (grounded)
            {
                _botRecoveryRolled = false;
                return false;
            }

            if (!HasStateAuthority || !IsBotControlled || Match.MatchManager.Instance == null)
            {
                return false;
            }

            if (!_botRecoveryRolled)
            {
                _botRecoveryRolled = true;
                float chance = Match.MatchManager.Instance.LobbyBotLevel == Kaos.Bots.BotLevel.Easy ? 0.3f
                    : Match.MatchManager.Instance.LobbyBotLevel == Kaos.Bots.BotLevel.Hard ? 0.9f : 0.6f;
                _botRecoveryWanted = Random.value < chance;
            }

            return _botRecoveryWanted;
        }

        /// <summary>Arenanın kenarındaysa içeri doğru kurtarma sıçraması hazırlar (host ve tahmin eden istemci aynı hesaplar).</summary>
        private bool TryRecover(ref Vector3 horizontal)
        {
            Match.ArenaBarrier arena = Match.ArenaBarrier.For(transform.position);
            if (arena == null || !arena.AllowRecovery)
            {
                return false;
            }

            Vector3 p = transform.position;
            if (!Kaos.Minigames.ArenaRules.CanRecover(p, _kcc.RealVelocity.y, arena.Center, arena.Shape, arena.Size, arena.TopY))
            {
                return false;
            }

            RecoveryUsed = true;
            Vector2 inward = Kaos.Minigames.ArenaRules.InwardDirection(new Vector2(p.x, p.z), arena.Center, arena.Shape);
            horizontal = new Vector3(inward.x, 0f, inward.y) * RecoverySpeed;
            SkipBlockCheck = true;
            KnockbackLock = TickTimer.CreateFromSeconds(Runner, 0.35f); // Sıçrama boyunca hız korunur.
            return true;
        }

        public void ApplyKnockback(Vector3 velocity)
        {
            // Yatay savrulma bizim hızımıza; yukarı savrulma bir sonraki adımda KCC'ye zıplama itkisi olarak verilir
            // (Simple KCC dikey hızı dışarıdan ayarlatmıyor).
            HorizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
            SkipBlockCheck = true;
            PendingLift = Mathf.Max(0f, velocity.y);
            KnockbackLock = TickTimer.CreateFromSeconds(Runner, movement.KnockbackControlLock);
        }

        private static readonly System.Collections.Generic.Dictionary<int, Material> _colorblindMaterials =
            new System.Collections.Generic.Dictionary<int, Material>();

        private bool _lookApplied;

        /// <summary>
        /// Mini oyun ortak bir görünüm istiyorsa (Kalabalık) onu uygular. Mini oyun nesnesi bu karakterden sonra doğabilir
        /// (özellikle istemcide); bu yüzden görünüm ilk uygun karede bir kez daha uygulanır.
        /// </summary>
        /// <summary>Host: insan oyuncunun oyun sırasındaki girdisizliğini izler (bot, kilit, tutulma ve sersemlik sayılmaz).</summary>
        private void TrackIdle(bool humanInput, NetworkInputData input)
        {
            if (!HasStateAuthority)
            {
                return;
            }

            Match.MinigameBase minigame = Match.MatchManager.ActiveMinigame;
            bool playing = minigame != null && minigame.IsPlaying;
            if (!humanInput || !playing)
            {
                IdleSeconds = 0f;
                IsIdle = false;
                return;
            }

            bool active = input.Move.sqrMagnitude > 0.04f || input.Buttons.IsSet(InputButton.Jump) || input.Buttons.IsSet(InputButton.Grab);
            if (_grab != null && _grab.Action != Kaos.Player.Grab.CharacterAction.Normal && _grab.Action != Kaos.Player.Grab.CharacterAction.Holding)
            {
                active = true; // Tutulan, uçan ya da sersemleyen oyuncu hareket edemez; hareketsiz sayılmaz.
            }

            IdleSeconds = IdleWatch.Next(IdleSeconds, active, Runner.DeltaTime);
            IsIdle = IdleWatch.IsIdle(IdleSeconds);
        }

        private bool _idleAlertShown;

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            // Mini oyun sürerken kalkan karakter elenmiştir: kendi karakterinse belirgin sarsıntı (F11.3).
            Match.MatchManager match = Match.MatchManager.Instance;
            bool eliminated = runner != null && runner.IsRunning && match != null && match.State == Kaos.Match.MatchState.Playing;
            if (HasInputAuthority && eliminated)
            {
                ScreenShake.Add(ScreenShake.LocalEliminated);
            }

            if (eliminated)
            {
                Color tint = Settings.PlayerPalette.ColorOf(Slot);
                tint.a = 1f;
                Kaos.Effects.VfxService.Play(Kaos.Effects.VfxId.Poof, transform.position + Vector3.up, tint);
                if (TryGetComponent(out CharacterModelView view))
                {
                    view.DetachForElimination();
                }
            }

            if (eliminated && !HasInputAuthority)
            {
                // Başkası elendi (kendi elenmenin sesi "Elendin" ekranıyla çalar).
                Kaos.Audio.AudioService.PlayAt(Kaos.Audio.SoundId.Eliminated, transform.position);
            }

            if (_idleAlertShown)
            {
                _idleAlertShown = false;
                UI.MinigameHint.ClearAlert(); // Karakter kalkınca (elendi) uyarı da kalkar.
            }
        }

        /// <summary>Emote (selam/sevinç): 0 = yok, 1 = selam, 2 = sevinç. Herkes görür (ağ durumu); hareket edince ya da süre dolunca biter.</summary>
        [Networked] public int Emote { get; private set; }
        [Networked] private TickTimer EmoteTimer { get; set; }

        private const float EmoteSeconds = 2.5f;

        private void UpdateEmote(NetworkInputData input, Vector2 move, bool jumpPressed)
        {
            if (input.Buttons.WasPressed(PreviousButtons, InputButton.EmoteWave))
            {
                Emote = 1;
                EmoteTimer = TickTimer.CreateFromSeconds(Runner, EmoteSeconds);
            }
            else if (input.Buttons.WasPressed(PreviousButtons, InputButton.EmoteCheer))
            {
                Emote = 2;
                EmoteTimer = TickTimer.CreateFromSeconds(Runner, EmoteSeconds);
            }
            else if (Emote != 0 && (move.sqrMagnitude > 0.04f || jumpPressed || EmoteTimer.ExpiredOrNotRunning(Runner)))
            {
                Emote = 0;
            }
        }

        public override void Render()
        {
            // Hareketsizlik uyarısı: yalnızca kendi karakterinin sahibinde, ayardan kapatılabilir.
            bool showIdle = HasInputAuthority && IsIdle && Settings.GameSettings.Current.afkWarning;
            if (showIdle != _idleAlertShown)
            {
                _idleAlertShown = showIdle;
                if (showIdle)
                {
                    UI.MinigameHint.SetAlert(UI.MatchTexts.IdleWarning);
                }
                else
                {
                    UI.MinigameHint.ClearAlert();
                }
            }

            // Gerçek karakter modeli varsa (F11.5) kapsül yerine o gösterilir: kostüm (F12) ya da koltuğa göre model ve ayak altı
            // renk halkası. Lobide de (mini oyun yokken) gösterilir. Kostüm sonradan gelebilir ya da dolapta değişebilir;
            // Show aynı istekte bir şey yapmaz.
            _modelView ??= GetComponent<CharacterModelView>();
            if (_modelView != null && _modelView.HasModels)
            {
                Material uniform = Match.MatchManager.ActiveMinigame != null ? Match.MatchManager.ActiveMinigame.UniformLook : null;
                int packed = Match.MatchManager.Instance != null &&
                             Match.MatchManager.Instance.TryGetLoadout(PlayerId, out Kaos.Cosmetics.CharacterLoadout loadout)
                    ? loadout.Pack()
                    : 0;
                _modelView.Show(Slot, uniform, packed);
                return;
            }

            if (_lookApplied || Match.MatchManager.ActiveMinigame == null)
            {
                return;
            }

            _lookApplied = true;
            ApplyPlayerColor();
        }

        private CharacterModelView _modelView;

        private void ApplyPlayerColor()
        {
            Material uniform = Match.MatchManager.ActiveMinigame != null ? Match.MatchManager.ActiveMinigame.UniformLook : null;

            if (bodyRenderer != null && uniform != null)
            {
                bodyRenderer.sharedMaterial = uniform;
                return;
            }

            if (bodyRenderer == null || playerMaterials == null || playerMaterials.Length == 0)
            {
                return;
            }

            Material baseMaterial = playerMaterials[Mathf.Abs(Slot) % playerMaterials.Length];
            if (Settings.GameSettings.Current.colorblindColors)
            {
                // Renk körü dostu palet: malzemenin renk kopyası (koltuk başına tek kopya, paylaşılır).
                int slot = Mathf.Abs(Slot) % Settings.PlayerPalette.Slots;
                if (!_colorblindMaterials.TryGetValue(slot, out Material safe) || safe == null)
                {
                    safe = new Material(baseMaterial) { color = Settings.PlayerPalette.ColorblindSafe[slot] };
                    _colorblindMaterials[slot] = safe;
                }

                baseMaterial = safe;
            }

            bodyRenderer.sharedMaterial = baseMaterial;
        }
    }
}
