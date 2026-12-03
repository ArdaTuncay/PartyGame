using Kaos.Cosmetics;
using Kaos.Network.Grab;
using Kaos.Player;
using Kaos.Player.Grab;
using Kaos.Settings;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Karakterin görünen modeli ve animasyonu (F11.5). Oynanış kapsülü (KCC) aynen kalır; bu bileşen yalnızca görüntüyü değiştirir:
    /// koltuğa göre bir model seçer (oyuncu 1 şövalye, 2 büyücü...), ayak altına oyuncu renginde bir halka koyar ve Animator'ı
    /// hareket ve tut-fırlat durumuna göre sürer (koşma, zıplama, tutulma, fırlatılma, sersemleme, fırlatma).
    /// Mini oyun ortak bir görünüm isterse (Kalabalık) herkes aynı model ve malzemeyle görünür, halka gizlenir.
    /// Model yoksa (alan bağlanmamışsa) eski kapsül görünür; böylece görsel eksikliği oyunu bozmaz.
    /// </summary>
    public sealed class CharacterModelView : MonoBehaviour
    {
        [Tooltip("Modelin konacağı nesne (CharacterVisual'ın olduğu 'Visual'): esneme ve eğilme modele de uygulanır.")]
        [SerializeField] private Transform modelParent;

        [Tooltip("Model gelince gizlenecek eski kapsül gövde (ve yön işareti).")]
        [SerializeField] private Renderer[] placeholderRenderers;

        [Tooltip("Koltuk sırasıyla modeller (0 = oyuncu 1). Koltuk sayısından azsa başa sarar.")]
        [SerializeField] private GameObject[] slotModels;

        [Tooltip("Ortak görünüm isteyen mini oyunlarda (Kalabalık) herkesin modeli.")]
        [SerializeField] private GameObject uniformModel;

        [SerializeField] private RuntimeAnimatorController animatorController;

        [Tooltip("Modelin ölçeği: kapsül boyuna (yaklaşık 2 m) uysun.")]
        [Min(0.1f)] [SerializeField] private float modelScale = 0.8f;

        [Tooltip("Ayak altındaki oyuncu rengi halkasının malzemesi (ışıksız); her karakter kendi renginde kopyasını kullanır.")]
        [SerializeField] private Material slotRingMaterial;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int StateId = Animator.StringToHash("State");
        private static readonly int ThrowId = Animator.StringToHash("Throw");

        private GameObject _model;
        private Animator _animator;
        private Transform _ring;
        private Material _ringMaterial;
        private int _shownSlot = int.MinValue;
        private int _shownColorSlot = int.MinValue;
        private Material _shownUniform;
        private bool _shownColorblind;
        private int _shownLoadout;
        private bool _wasGrounded = true;
        private float _armsWeight;
        private Kaos.Effects.FlailRig _flail;
        private Kaos.Effects.GooglyEyes _eyes;
        private float _voiceReadyAt;

        /// <summary>Karakter sesi (Aşama A3): yalnızca elenince "ağğğh" (proje sahibi kararı: başka anlarda bağırma kalabalık yapıyordu).</summary>
        private void Say(Kaos.Audio.VoiceLine line, bool force = false)
        {
            if (_model == null || (!force && Time.unscaledTime < _voiceReadyAt))
            {
                return;
            }

            _voiceReadyAt = Time.unscaledTime + 0.45f;
            int body = CharacterLoadout.TryUnpack(_shownLoadout, out CharacterLoadout loadout) ? loadout.Body : Mathf.Max(0, _shownSlot);
            float volume = IsLocal ? 0.55f : 0.4f;
            Kaos.Audio.VoiceBank bank = Kaos.Audio.VoiceBank.Load();
            if (bank == null)
            {
                return;
            }

            (AudioClip clip, float pitch) = bank.Pick(body, line);
            Kaos.Audio.AudioService.PlayClipAt(clip, transform.position + Vector3.up, volume, pitch * Random.Range(0.97f, 1.04f));
        }

        /// <summary>Göz ifadesi: uçarken/tutulurken fal taşı, sersemken fırıl fırıl, sevinirken "^^".</summary>
        private static Kaos.Effects.EyeMood MoodFor(CharacterAction action, CharacterAnimState state)
        {
            if (action == CharacterAction.Thrown || action == CharacterAction.Held)
            {
                return Kaos.Effects.EyeMood.Wide;
            }

            if (action == CharacterAction.Stunned)
            {
                return Kaos.Effects.EyeMood.Dizzy;
            }

            switch (state)
            {
                case CharacterAnimState.Celebrate:
                case CharacterAnimState.Wave:
                case CharacterAnimState.Taunt:
                case CharacterAnimState.Spin:
                    return Kaos.Effects.EyeMood.Happy;
                case CharacterAnimState.PlayDead:
                    return Kaos.Effects.EyeMood.Dizzy; // Ölü taklidi: gözler fırıl fırıl döner (komik "bayılma").
                default:
                    return Kaos.Effects.EyeMood.Normal;
            }
        }

        /// <summary>Tur sonucu ekranındayız ve bu karakter turu birinci bitirdi mi? (sevinç dansı)</summary>
        private bool IsCelebrating()
        {
            Match.MatchManager match = Match.MatchManager.Instance;
            if (_body == null || match == null || match.State != Kaos.Match.MatchState.RoundResult)
            {
                return false;
            }

            foreach (Kaos.Match.PlayerPlacement p in match.LastRoundResult())
            {
                if (p.PlayerId == _body.PlayerId)
                {
                    return p.Place == 1;
                }
            }

            return false;
        }
        private ICharacterMotionSource _motion;
        private PlayerGrab _grab;
        private CharacterAction _lastAction;
        private float _speed;
        private float _freezeUntil;
        private Spike.PlayerCharacterKcc _body;
        private Fusion.NetworkObject _netObject;

        /// <summary>Vuruşta kısa donma (yalnızca görüntü): bu karakterin animasyonu bu kadar saniye durur.</summary>
        public const float HitFreezeSeconds = 0.08f;

        /// <summary>Bu karakter bu bilgisayarın oyuncusu mu (kendi karakteri ya da yerel ek oyuncu)?</summary>
        private bool IsLocal =>
            (_netObject != null && _netObject.IsValid && _netObject.HasInputAuthority) ||
            (_body != null && LocalPlayers.IsExtra(_body.PlayerId));

        public bool HasModels => modelParent != null && slotModels != null && slotModels.Length > 0;

        private void Awake()
        {
            _motion = GetComponent<ICharacterMotionSource>();
            _grab = GetComponent<PlayerGrab>();
            _body = GetComponent<Spike.PlayerCharacterKcc>();
            _netObject = GetComponent<Fusion.NetworkObject>();
        }

        /// <summary>
        /// Koltuğa, kostüme (F12) ya da ortak görünüme göre modeli gösterir. Aynı istek tekrar gelirse bir şey yapmaz.
        /// <paramref name="loadoutPacked"/> 0 ise (kostüm henüz gelmedi) koltuğa göre varsayılan kostüm giyilir.
        /// </summary>
        /// <param name="colorSlot">Ayak halkasının renk koltuğu (takım modunda takım rengi); verilmezse <paramref name="slot"/>.</param>
        public void Show(int slot, Material uniformLook, int loadoutPacked = 0, int colorSlot = -1)
        {
            bool colorblind = GameSettings.Current.colorblindColors;
            if (colorSlot < 0)
            {
                colorSlot = slot;
            }

            if (!HasModels || (slot == _shownSlot && colorSlot == _shownColorSlot && uniformLook == _shownUniform && colorblind == _shownColorblind &&
                               loadoutPacked == _shownLoadout && _model != null))
            {
                return;
            }

            _shownSlot = slot;
            _shownColorSlot = colorSlot;
            _shownUniform = uniformLook;
            _shownColorblind = colorblind;
            _shownLoadout = loadoutPacked;

            if (_model != null)
            {
                Destroy(_model);
                _model = null;
            }

            CosmeticCatalog catalog = CosmeticService.Catalog;
            if (uniformLook == null && catalog != null)
            {
                if (!CharacterLoadout.TryUnpack(loadoutPacked, out CharacterLoadout loadout))
                {
                    loadout = CharacterLoadout.DefaultForSeat(slot, catalog.ItemsOf(CosmeticSlot.Body).Count);
                }

                _model = CharacterAppearance.Build(catalog, loadout, modelParent);
            }

            if (_model == null)
            {
                GameObject source = uniformLook != null && uniformModel != null
                    ? uniformModel
                    : slotModels[((slot % slotModels.Length) + slotModels.Length) % slotModels.Length];
                _model = Instantiate(source, modelParent, false);
            }

            _model.name = "Model";
            _model.transform.localPosition = Vector3.zero;
            _model.transform.localRotation = Quaternion.identity;
            _model.transform.localScale = Vector3.one * modelScale;
            foreach (Collider c in _model.GetComponentsInChildren<Collider>(true))
            {
                Destroy(c); // Görüntüdür; çarpışma kapsüldedir.
            }

            if (uniformLook != null)
            {
                foreach (Renderer r in _model.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i] = uniformLook;
                    }

                    r.sharedMaterials = materials;
                }
            }

            _animator = _model.GetComponent<Animator>();
            if (_animator == null)
            {
                _animator = _model.AddComponent<Animator>();
            }

            _animator.runtimeAnimatorController = animatorController;
            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // Yaylı iskelet her karede animasyon pozu ister.
            _flail = _model.GetComponent<Kaos.Effects.FlailRig>();
            if (_flail == null && uniformLook == null)
            {
                _flail = _model.AddComponent<Kaos.Effects.FlailRig>(); // Aşama A1: savrulan uzuvlar.
            }

            _eyes = _model.GetComponentInChildren<Kaos.Effects.GooglyEyes>();

            if (placeholderRenderers != null)
            {
                foreach (Renderer r in placeholderRenderers)
                {
                    if (r != null)
                    {
                        r.enabled = false;
                    }
                }
            }

            UpdateRing(_shownColorSlot, uniformLook == null);
        }

        /// <summary>Ayak altında oyuncu renginde düz halka: kim kim, renkten de anlaşılsın (Kalabalık'ta gizli).</summary>
        private void UpdateRing(int slot, bool visible)
        {
            if (slotRingMaterial == null)
            {
                return;
            }

            if (_ring == null)
            {
                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "SlotRing";
                Destroy(ring.GetComponent<Collider>());
                ring.transform.SetParent(transform, false);
                ring.transform.localPosition = new Vector3(0f, 0.015f, 0f);
                ring.transform.localScale = new Vector3(1.15f, 0.004f, 1.15f);
                _ringMaterial = new Material(slotRingMaterial);
                ring.GetComponent<Renderer>().sharedMaterial = _ringMaterial;
                _ring = ring.transform;
            }

            Color color = PlayerPalette.ColorOf(slot);
            color.a = 1f;
            _ringMaterial.color = color;
            _ring.gameObject.SetActive(visible);
        }

        private void LateUpdate()
        {
            if (_animator == null || _motion == null)
            {
                return;
            }

            CharacterAction action = _grab != null ? _grab.Action : CharacterAction.Normal;
            bool celebrating = IsCelebrating();
            int emote = _body != null && _body.Object != null && _body.Object.IsValid ? _body.Emote : 0;
            if (celebrating && emote == 0 && Match.MatchManager.Instance != null && _body != null)
            {
                // Tur birincisi kendi seçtiği zafer pozunu yapar (Badges.VictoryPoseEmotes).
                emote = Match.MatchManager.Instance.ExtrasOf(_body.PlayerId).PoseEmote;
                celebrating = emote == 2;
            }

            CharacterAnimState state = CharacterAnimationRules.StateFor(action, _motion.IsGrounded, celebrating, emote);
            if (_animator.layerCount > 1)
            {
                _armsWeight = Mathf.MoveTowards(_armsWeight, CharacterAnimationRules.ArmsWeight(action), Time.deltaTime * 8f);
                _animator.SetLayerWeight(1, _armsWeight);
            }
            float target = CharacterAnimationRules.SpeedParam(_motion.Velocity, _motion.MaxSpeed);
            _speed = Mathf.MoveTowards(_speed, target, Time.deltaTime * 6f); // Ani hız değişimi titremesin.

            _animator.SetInteger(StateId, (int)state);
            if (_flail != null)
            {
                (float weight, float flail) = Kaos.Effects.FlailRig.For(action == CharacterAction.Thrown, action == CharacterAction.Held,
                    action == CharacterAction.Stunned, !_motion.IsGrounded);
                _flail.SetTarget(weight, flail);
            }

            if (_eyes != null)
            {
                _eyes.SetMood(MoodFor(action, state));
            }
            _animator.SetFloat(SpeedId, _speed);
            if (CharacterAnimationRules.IsThrowRelease(_lastAction, action))
            {
                _animator.SetTrigger(ThrowId);
            }

            PlayFeel(_lastAction, action);
            PlayStepSounds(_motion.IsGrounded);
            PlayFootsteps();
            _lastAction = action;

            // Vuruşta kısa donma: animasyon bir an durur, sonra devam eder (Time.timeScale kullanılmaz; ağ bozulmaz).
            _animator.speed = Time.unscaledTime < _freezeUntil ? 0f : 1f;
        }

        /// <summary>
        /// Oyun hissi (F11.3): fırlatılma, yere çarpma, tutulma ve fırlatma anlarında ekran sarsıntısı; çarpmada kısa donma.
        /// Kendi karakterinin başına gelenler belirgin, yakındaki başkalarınınki hafif sarsar.
        /// </summary>
        private void PlayFeel(CharacterAction previous, CharacterAction current)
        {

            if (previous == current)
            {
                return;
            }

            bool local = IsLocal;
            Vector3 at = transform.position;
            if (current == CharacterAction.Thrown)
            {
                ScreenShake.Add(local ? ScreenShake.LocalThrown : NearbyShake());
                Kaos.Audio.AudioService.PlayAt(Kaos.Audio.SoundId.Thrown, at);
            }
            else if (previous == CharacterAction.Thrown)
            {
                _freezeUntil = Time.unscaledTime + HitFreezeSeconds; // Yere/duvara çarptı.
                ScreenShake.Add(local ? ScreenShake.LocalLanded : NearbyShake());
                Kaos.Audio.AudioService.PlayAt(Kaos.Audio.SoundId.Impact, at);
                Kaos.Effects.VfxService.Play(Kaos.Effects.VfxId.Impact, at + Vector3.up * 0.2f);
            }
            else if (current == CharacterAction.Held)
            {
                if (local)
                {
                    ScreenShake.Add(ScreenShake.LocalGrabbed);
                }

                Kaos.Audio.AudioService.PlayAt(Kaos.Audio.SoundId.Grab, at);
                Kaos.Effects.VfxService.Play(Kaos.Effects.VfxId.Sparkle, at + Vector3.up * 1.6f);
            }
            else if (CharacterAnimationRules.IsThrowRelease(previous, current))
            {
                if (local)
                {
                    ScreenShake.Add(ScreenShake.LocalThrow);
                }

                Kaos.Audio.AudioService.PlayAt(Kaos.Audio.SoundId.Throw, at);
            }

            if (current == CharacterAction.Stunned)
            {
                Kaos.Audio.AudioService.PlayAt(Kaos.Audio.SoundId.Stunned, at, 0.7f);
            }
        }

        private float _stepDistance;

        /// <summary>Elenince modeli karakterden ayırıp elenme animasyonuyla uçurur (karakter nesnesi birazdan silinir).</summary>
        public void DetachForElimination()
        {
            if (_model == null)
            {
                return;
            }

            Say(Kaos.Audio.VoiceLine.Eliminated, force: true);
            GameObject model = _model;
            _model = null;
            _animator = null;
            // Aşama A1: gerçek fizikli ragdoll; karakterin hızıyla ve biraz yukarı savrulur.
            Vector3 velocity = _motion != null ? _motion.Velocity : Vector3.zero;
            velocity.y = Mathf.Max(velocity.y, 0f) + 5f;
            _flail = null;
            Kaos.Effects.DeathRagdoll.Launch(model, velocity);
        }

        /// <summary>Ayak sesi (F11.6): yalnızca bu bilgisayarın karakteri, yerde koşarken her ~1,6 m'de bir.</summary>
        private void PlayFootsteps()
        {
            if (!IsLocal || !_motion.IsGrounded || _lastAction != CharacterAction.Normal && _lastAction != CharacterAction.Holding)
            {
                return;
            }

            _stepDistance += new Vector2(_motion.Velocity.x, _motion.Velocity.z).magnitude * Time.deltaTime;
            if (_stepDistance >= 1.6f)
            {
                _stepDistance = 0f;
                Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.Footstep, 0.35f);
            }
        }

        /// <summary>Zıplama ve yere inme sesleri (yalnızca görüntü/ses; her bilgisayar kendi karesinde).</summary>
        private void PlayStepSounds(bool grounded)
        {
            if (grounded == _wasGrounded)
            {
                return;
            }

            _wasGrounded = grounded;
            if (_lastAction != CharacterAction.Normal && _lastAction != CharacterAction.Holding)
            {
                return; // Fırlatılma/tutulma kendi sesini çalıyor.
            }

            float scale = IsLocal ? 1f : 0.6f;
            if (!grounded && _motion.Velocity.y > 1f)
            {
                Kaos.Audio.AudioService.PlayAt(Kaos.Audio.SoundId.Jump, transform.position, scale);
                Kaos.Effects.VfxService.Play(Kaos.Effects.VfxId.Dust, transform.position + Vector3.up * 0.05f);
            }
            else if (grounded)
            {
                Kaos.Audio.AudioService.PlayAt(Kaos.Audio.SoundId.Land, transform.position, scale * 0.7f);
                Kaos.Effects.VfxService.Play(Kaos.Effects.VfxId.Dust, transform.position + Vector3.up * 0.05f);
            }
        }

        /// <summary>Başkasının olayı: kameraya yakınsa hafif sarsıntı, uzaktaysa hiç.</summary>
        private float NearbyShake()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                return 0f;
            }

            float distance = Vector3.Distance(camera.transform.position, transform.position);
            return distance < 22f ? ScreenShake.Nearby : 0f;
        }

        private void OnDestroy()
        {
            if (_ringMaterial != null)
            {
                Destroy(_ringMaterial);
            }
        }
    }
}
