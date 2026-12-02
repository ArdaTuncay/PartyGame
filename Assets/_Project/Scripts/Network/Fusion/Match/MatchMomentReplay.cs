using System.Collections.Generic;
using Kaos.Cosmetics;
using Kaos.Match;
using Kaos.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Kaos.Network.Match
{
    /// <summary>
    /// "Maçın anı" ağır çekim tekrarı (C1). Mini oyun sürerken her bilgisayar karakterlerin son saniyelerini kaydeder
    /// (<see cref="ReplayBuffer"/>). Tur bitince son elenmenin (elenme yoksa turun son anlarının) çevresi, sonuç ekranının köşesindeki
    /// küçük pencerede yarı hızda oynatılır. Ağ zamanına (Time.timeScale) dokunulmaz: tekrarı ayrı bir kamera ve kostümlü kopya karakterler
    /// oynatır; tekrar kamerası çizerken gerçek karakterler gizlenir, kopyalar yalnızca o kamerada görünür.
    /// Ayarlarda kapatılabilir. Sahne değişince (sonraki tur) kendiliğinden biter.
    /// </summary>
    public sealed class MatchMomentReplay : MonoBehaviour
    {
        private const float SampleInterval = 1f / 30f;
        private const float KeepSeconds = 8f;
        private const float BeforeMoment = 2.4f;
        private const float AfterMoment = 0.8f;
        private const float PlaybackSpeed = 0.5f;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int StateId = Animator.StringToHash("State");

        private readonly ReplayBuffer _buffer = new ReplayBuffer(KeepSeconds);
        private readonly HashSet<int> _eliminated = new HashSet<int>();
        private readonly Dictionary<int, Puppet> _puppets = new Dictionary<int, Puppet>();
        private readonly List<Renderer> _hiddenReal = new List<Renderer>();
        private float _nextSample;
        private float? _moment;
        private int _momentPlayer;
        private MatchState _lastState;

        // Oynatma
        private bool _playing;
        private float _playTime;
        private float _playEnd;
        private Camera _camera;
        private RenderTexture _texture;
        private GameObject _ui;
        private CanvasGroup _uiGroup;

        private sealed class Puppet
        {
            public Transform Root;
            public Animator Animator;
            public Renderer[] Renderers;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            // Editörde gizli nesneler oyundan çıkınca yaşamaya devam eder: önceki oturumun kopyası kaldırılır (çift kayıt olmasın).
            foreach (MatchMomentReplay old in Resources.FindObjectsOfTypeAll<MatchMomentReplay>())
            {
                DestroyImmediate(old.gameObject);
            }

            var go = new GameObject("MatchMomentReplay") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<MatchMomentReplay>();
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            StopPlayback();
        }

        private void Update()
        {
            MatchManager match = MatchManager.Instance;
            MatchState state = match != null && match.Object != null && match.Object.IsValid ? match.State : MatchState.Lobby;
            if (state != _lastState)
            {
                OnStateChanged(_lastState, state, match);
                _lastState = state;
            }

            if (state == MatchState.Playing)
            {
                Record(match);
            }

            if (_playing)
            {
                Play();
            }
        }

        private void OnStateChanged(MatchState previous, MatchState next, MatchManager match)
        {
            if (next == MatchState.Playing)
            {
                StopPlayback();
                _buffer.Clear();
                _eliminated.Clear();
                _moment = null;
                _momentPlayer = 0;
            }
            else if (previous == MatchState.Playing && next == MatchState.RoundResult &&
                     Kaos.Settings.GameSettings.Current.momentReplay && _buffer.FrameCount > 10)
            {
                StartPlayback(match);
            }
            else if (next != MatchState.RoundResult && next != MatchState.Scoreboard)
            {
                StopPlayback();
            }
        }

        // ---------------- Kayıt ----------------

        private void Record(MatchManager match)
        {
            float now = Time.unscaledTime;
            if (now < _nextSample)
            {
                return;
            }

            _nextSample = now + SampleInterval;
            var poses = new List<ReplayPose>(4);
            MinigameBase minigame = MatchManager.ActiveMinigame;
            foreach (Spike.PlayerCharacterKcc character in FindObjectsByType<Spike.PlayerCharacterKcc>(FindObjectsSortMode.None))
            {
                if (character.Object == null || !character.Object.IsValid || character.PlayerId == 0)
                {
                    continue;
                }

                Animator animator = character.GetComponentInChildren<Animator>();
                poses.Add(new ReplayPose
                {
                    PlayerId = character.PlayerId,
                    Position = animator != null ? animator.transform.position : character.transform.position,
                    Rotation = animator != null ? animator.transform.rotation : character.transform.rotation,
                    Speed = animator != null ? animator.GetFloat(SpeedId) : 0f,
                    AnimState = animator != null ? animator.GetInteger(StateId) : 0,
                });

                // An: son elenme (en dramatik yer genelde budur).
                if (minigame != null && !_eliminated.Contains(character.PlayerId) && minigame.EliminationPlaceOf(character.PlayerId) > 0)
                {
                    _eliminated.Add(character.PlayerId);
                    _moment = now;
                    _momentPlayer = character.PlayerId;
                }
            }

            _buffer.Add(now, poses.ToArray());
        }

        // ---------------- Oynatma ----------------

        private void StartPlayback(MatchManager match)
        {
            StopPlayback();
            (float start, float end) = _buffer.Window(_moment, BeforeMoment, AfterMoment);
            if (end - start < 0.5f)
            {
                return;
            }

            _playTime = start;
            _playEnd = end;
            CosmeticCatalog catalog = CosmeticService.Catalog;
            foreach (int id in _buffer.PlayerIds())
            {
                Puppet puppet = CreatePuppet(match, catalog, id);
                if (puppet != null)
                {
                    _puppets[id] = puppet;
                }
            }

            CreateCameraAndUi();
            _playing = true;
            Kaos.Audio.AudioService.Play(Kaos.Audio.SoundId.Impact, 0.6f);
        }

        private void Play()
        {
            if (_camera == null)
            {
                StopPlayback(); // Sahne değişti.
                return;
            }

            _playTime += Time.unscaledDeltaTime * PlaybackSpeed;
            if (_playTime > _playEnd)
            {
                _playTime = _playEnd;
            }

            Vector3 focus = Vector3.zero;
            int count = 0;
            foreach (KeyValuePair<int, Puppet> pair in _puppets)
            {
                Puppet puppet = pair.Value;
                if (puppet.Root == null)
                {
                    continue;
                }

                bool visible = _buffer.TrySample(_playTime, pair.Key, out ReplayPose pose);
                puppet.Root.gameObject.SetActive(visible);
                if (!visible)
                {
                    continue;
                }

                puppet.Root.SetPositionAndRotation(pose.Position, pose.Rotation);
                if (puppet.Animator != null)
                {
                    puppet.Animator.SetFloat(SpeedId, pose.Speed);
                    puppet.Animator.SetInteger(StateId, pose.AnimState);
                    puppet.Animator.speed = PlaybackSpeed;
                }

                if (_momentPlayer == 0 || pair.Key == _momentPlayer)
                {
                    focus += pose.Position;
                    count++;
                }
            }

            if (count > 0)
            {
                focus /= count;
                Vector3 desired = focus + new Vector3(0f, 5.5f, -6.5f);
                Transform t = _camera.transform;
                t.position = Vector3.Lerp(t.position, desired, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
                t.rotation = Quaternion.LookRotation(focus + Vector3.up - t.position);
            }

            if (_uiGroup != null)
            {
                _uiGroup.alpha = Mathf.MoveTowards(_uiGroup.alpha, 1f, Time.unscaledDeltaTime * 4f);
            }
        }

        private Puppet CreatePuppet(MatchManager match, CosmeticCatalog catalog, int playerId)
        {
            if (catalog == null)
            {
                return null;
            }

            int slot = Mathf.Max(0, match.SlotOf(playerId));
            CharacterLoadout loadout = match.TryGetLoadout(playerId, out CharacterLoadout l)
                ? l
                : CharacterLoadout.DefaultForSeat(slot, catalog.ItemsOf(CosmeticSlot.Body).Count);
            var holder = new GameObject($"ReplayPuppet_{playerId}").transform;
            GameObject model = CharacterAppearance.Build(catalog, loadout, holder);
            if (model == null)
            {
                Destroy(holder.gameObject);
                return null;
            }

            foreach (Collider c in holder.GetComponentsInChildren<Collider>(true))
            {
                Destroy(c);
            }

            Animator animator = model.GetComponent<Animator>();
            Spike.PlayerCharacterKcc real = FindCharacter(playerId);
            Animator realAnimator = real != null ? real.GetComponentInChildren<Animator>() : null;
            if (animator == null)
            {
                animator = model.AddComponent<Animator>();
            }

            if (realAnimator != null)
            {
                animator.runtimeAnimatorController = realAnimator.runtimeAnimatorController;
                model.transform.localScale = realAnimator.transform.lossyScale;
            }

            animator.applyRootMotion = false;
            var puppet = new Puppet { Root = holder, Animator = animator, Renderers = holder.GetComponentsInChildren<Renderer>(true) };
            foreach (Renderer r in puppet.Renderers)
            {
                r.forceRenderingOff = true; // Yalnızca tekrar kamerasında görünür.
            }

            return puppet;
        }

        private static Spike.PlayerCharacterKcc FindCharacter(int playerId)
        {
            foreach (Spike.PlayerCharacterKcc c in FindObjectsByType<Spike.PlayerCharacterKcc>(FindObjectsSortMode.None))
            {
                if (c.PlayerId == playerId)
                {
                    return c;
                }
            }

            return null;
        }

        private void CreateCameraAndUi()
        {
            _texture = new RenderTexture(768, 432, 16) { name = "MatchMomentReplay" };
            var camGo = new GameObject("MatchMomentCamera");
            _camera = camGo.AddComponent<Camera>();
            _camera.targetTexture = _texture;
            _camera.fieldOfView = 45f;
            _camera.depth = -10f;
            Camera main = Camera.main;
            if (main != null)
            {
                _camera.clearFlags = main.clearFlags;
                _camera.backgroundColor = main.backgroundColor;
                _camera.transform.SetPositionAndRotation(main.transform.position, main.transform.rotation);
            }

            _ui = new GameObject("MatchMomentUi", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = _ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = _ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _uiGroup = _ui.GetComponent<CanvasGroup>();
            _uiGroup.alpha = 0f;
            _uiGroup.blocksRaycasts = false;

            RectTransform frame = Rect("Frame", (RectTransform)_ui.transform, new Vector2(1f, 0f), new Vector2(-300f, 230f), new Vector2(540f, 340f));
            frame.gameObject.AddComponent<Image>().color = new Color(1f, 0.83f, 0.35f, 1f);
            RectTransform view = Rect("View", frame, new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(524f, 296f));
            view.gameObject.AddComponent<RawImage>().texture = _texture;
            RectTransform title = Rect("Title", frame, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(520f, 28f));
            var label = title.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = UiText.Get(MatchTexts.MomentTitle);
            label.fontSize = 24f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.12f, 0.12f, 0.16f);
        }

        private static RectTransform Rect(string name, RectTransform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private void StopPlayback()
        {
            _playing = false;
            foreach (Puppet puppet in _puppets.Values)
            {
                if (puppet.Root != null)
                {
                    Destroy(puppet.Root.gameObject);
                }
            }

            _puppets.Clear();
            if (_camera != null)
            {
                Destroy(_camera.gameObject);
            }

            _camera = null;
            if (_ui != null)
            {
                Destroy(_ui);
            }

            _ui = null;
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
            }

            _texture = null;
        }

        // ---------------- Kamera başına görünürlük ----------------

        private void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (!_playing || camera != _camera)
            {
                return;
            }

            _hiddenReal.Clear();
            foreach (Spike.PlayerCharacterKcc c in FindObjectsByType<Spike.PlayerCharacterKcc>(FindObjectsSortMode.None))
            {
                foreach (Renderer r in c.GetComponentsInChildren<Renderer>())
                {
                    if (!r.forceRenderingOff)
                    {
                        r.forceRenderingOff = true;
                        _hiddenReal.Add(r);
                    }
                }
            }

            SetPuppetsVisible(true);
        }

        private void OnEndCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _camera)
            {
                return;
            }

            foreach (Renderer r in _hiddenReal)
            {
                if (r != null)
                {
                    r.forceRenderingOff = false;
                }
            }

            _hiddenReal.Clear();
            SetPuppetsVisible(false);
        }

        private void SetPuppetsVisible(bool visible)
        {
            foreach (Puppet puppet in _puppets.Values)
            {
                if (puppet.Renderers == null)
                {
                    continue;
                }

                foreach (Renderer r in puppet.Renderers)
                {
                    if (r != null)
                    {
                        r.forceRenderingOff = !visible;
                    }
                }
            }
        }
    }
}
