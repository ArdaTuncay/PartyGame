using System.Text;
using Fusion;
using Kaos.Network.Grab;
using Kaos.Network.Spike;
using Kaos.Player;
using Kaos.Player.Grab;
using Kaos.Progress;
using Kaos.Training;
using Kaos.UI;
using TMPro;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Antrenman sahnesinin yöneticisi (F17.1): kukla ve kutuları doğurur, oyuncunun yaptıklarını izleyip görev listesini günceller
    /// (hareket et, zıpla, tut, fırlat, kuklayı hedef halkaya fırlat). Maç yoktur; oyuncu istediği kadar deneyip "Ayrıl" ile çıkar.
    /// Tüm görevler bitince profile "antrenman tamamlandı" yazılır. Görev mantığı TrainingProgress'tedir (testli).
    /// </summary>
    public sealed class TrainingCourse : NetworkBehaviour
    {
        private const int DummyId = 2001;

        [Tooltip("Kukla: oyuncu karakteriyle aynı prefab; girdisi olmadığı için durur, tutulup fırlatılabilir.")]
        [SerializeField] private NetworkObject dummyPrefab;

        [Tooltip("Tutulup fırlatılabilen kutular (deneme kutusu prefab'ı).")]
        [SerializeField] private NetworkObject cratePrefab;

        [SerializeField] private Vector3 dummyPosition = new Vector3(-3f, 0.1f, 2f);
        [SerializeField] private Vector3[] cratePositions = { new Vector3(-4f, 1f, -1f), new Vector3(3f, 1f, 3f) };

        [Header("Hedef halka")]
        [Tooltip("Kuklayı fırlatınca girmesi gereken bölgenin merkezi (x, z).")]
        [SerializeField] private Vector2 targetPosition = new Vector2(5f, 3.5f);
        [Min(0.5f)] [SerializeField] private float targetRadius = 1.8f;
        [Tooltip("Hedef halkanın malzemesi (ışıksız; parlak renk).")]
        [SerializeField] private Material targetMaterial;

        private readonly TrainingProgress _progress = new TrainingProgress();
        private PlayerGrab _dummyGrab;
        private PlayerCharacterKcc _localBody;
        private PlayerGrab _localGrab;
        private Vector3 _lastPosition;
        private bool _hasLast;
        private bool _wasHolding;
        private float _lastCharge;
        private TMP_Text _hud;
        private GameObject _hudRoot;
        private Transform _target;
        private bool _completeSaved;

        public override void Spawned()
        {
            BuildHud();
            BuildTarget();
            if (HasStateAuthority)
            {
                SpawnProps();
            }

            _progress.TaskCompleted += _ => RefreshHud();
            RefreshHud();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (_hudRoot != null)
            {
                Destroy(_hudRoot);
            }

            if (_target != null)
            {
                Destroy(_target.gameObject);
            }
        }

        private void SpawnProps()
        {
            if (dummyPrefab != null)
            {
                Runner.Spawn(dummyPrefab, dummyPosition, Quaternion.Euler(0f, 90f, 0f), PlayerRef.None,
                    (r, spawned) => spawned.GetComponent<PlayerCharacterKcc>().InitIdentity(DummyId, 1));
            }

            if (cratePrefab != null)
            {
                foreach (Vector3 point in cratePositions)
                {
                    Runner.Spawn(cratePrefab, point, Quaternion.identity);
                }
            }
        }

        public override void Render()
        {
            if (Runner == null)
            {
                return;
            }

            FindLocalBody();
            if (_localBody != null)
            {
                ObserveLocal();
            }

            ObserveDummy();
            if (_progress.IsComplete && !_completeSaved)
            {
                _completeSaved = true;
                ProfileService.Current.tutorialDone = true;
                ProfileService.Save();
            }

            if (_target != null)
            {
                _target.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
            }
        }

        private void FindLocalBody()
        {
            if (_localBody != null && _localBody.Object != null && _localBody.Object.IsValid)
            {
                return;
            }

            _localBody = null;
            _localGrab = null;
            _hasLast = false;
            NetworkObject mine = Runner.GetPlayerObject(Runner.LocalPlayer);
            if (mine != null && mine.TryGetComponent(out PlayerCharacterKcc body))
            {
                _localBody = body;
                _localGrab = body.GetComponent<PlayerGrab>();
            }
        }

        private void ObserveLocal()
        {
            Vector3 position = _localBody.transform.position;
            if (_hasLast)
            {
                var flat = new Vector3(position.x - _lastPosition.x, 0f, position.z - _lastPosition.z);
                _progress.ObserveMove(flat.magnitude);
            }

            _lastPosition = position;
            _hasLast = true;

            // Yerden belirgin biçimde kesildi (zıpladı). Hız koşulu yok: düşük kare hızında yükselme anı kaçmasın.
            if (!_localBody.IsGrounded && position.y > 0.5f)
            {
                _progress.ObserveJump();
            }

            if (_localGrab == null)
            {
                return;
            }

            bool holding = _localGrab.Action == CharacterAction.Holding;
            if (holding)
            {
                _progress.ObserveHolding();
                _lastCharge = _localGrab.Charge01;
            }
            else if (_wasHolding && _lastCharge > 0.01f)
            {
                _progress.ObserveThrow(); // Güç doldurup bıraktı: fırlatma (otomatik bırakmada güç dolmaz).
            }

            _wasHolding = holding;
        }

        private void ObserveDummy()
        {
            if (_dummyGrab == null)
            {
                foreach (PlayerCharacterKcc body in FindObjectsByType<PlayerCharacterKcc>(FindObjectsSortMode.None))
                {
                    if (body.Object != null && body.Object.IsValid && body.PlayerId == DummyId)
                    {
                        _dummyGrab = body.GetComponent<PlayerGrab>();
                    }
                }

                return;
            }

            if (_dummyGrab.Object == null || !_dummyGrab.Object.IsValid)
            {
                _dummyGrab = null;
                return;
            }

            Vector3 p = _dummyGrab.transform.position;
            bool inTarget = Vector2.Distance(new Vector2(p.x, p.z), targetPosition) <= targetRadius;
            if (_dummyGrab.Action == CharacterAction.Thrown && inTarget && p.y > 0.3f)
            {
                _progress.ObserveTargetHit();
            }
        }

        // ---------------- Arayüz ----------------

        private void BuildHud()
        {
            _hudRoot = new GameObject("TrainingHud");
            var canvas = _hudRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = _hudRoot.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var textObject = new GameObject("Tasks", typeof(RectTransform));
            textObject.transform.SetParent(_hudRoot.transform, false);
            _hud = textObject.AddComponent<TextMeshProUGUI>();
            _hud.fontSize = 34f;
            _hud.alignment = TextAlignmentOptions.TopLeft;
            _hud.textWrappingMode = TextWrappingModes.NoWrap;
            _hud.outlineWidth = 0.2f;
            _hud.outlineColor = new Color32(0, 0, 0, 255);
            var rect = _hud.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(40f, -40f);
            rect.sizeDelta = new Vector2(1100f, 520f);
        }

        private void RefreshHud()
        {
            if (_hud == null)
            {
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("<b>" + UiText.Get(TrainingTexts.Title, _progress.DoneCount, TrainingProgress.TaskCount) + "</b>");
            AppendTask(sb, TrainingTask.Move, UiText.Get(TrainingTexts.Move, ControlGlyphs.Move));
            AppendTask(sb, TrainingTask.Jump, UiText.Get(TrainingTexts.Jump, ControlGlyphs.Jump));
            AppendTask(sb, TrainingTask.Grab, UiText.Get(TrainingTexts.Grab, ControlGlyphs.Grab));
            AppendTask(sb, TrainingTask.Throw, UiText.Get(TrainingTexts.Throw));
            AppendTask(sb, TrainingTask.Target, UiText.Get(TrainingTexts.Target));
            sb.AppendLine();
            sb.Append("<size=75%>").Append(UiText.Get(_progress.IsComplete ? TrainingTexts.Done : TrainingTexts.Tip)).Append("</size>");
            _hud.text = sb.ToString();
        }

        private void LateUpdate()
        {
            // Cihaz ya da dil değişince tuş adları ve metinler yenilenir; ucuz: yarım saniyede bir.
            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 0.5f;
                RefreshHud();
            }
        }

        private float _nextRefresh;

        private void AppendTask(StringBuilder sb, TrainingTask task, string text)
        {
            bool done = _progress.IsDone(task);
            sb.Append(done ? "<color=#7CE08A>[x] " : "<color=#FFFFFF>[ ] ").Append(text).AppendLine("</color>");
        }

        private void BuildTarget()
        {
            if (targetMaterial == null)
            {
                return;
            }

            _target = new GameObject("TrainingTarget").transform;
            _target.position = new Vector3(targetPosition.x, 0f, targetPosition.y);

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(_target, false);
            disc.transform.localScale = new Vector3(targetRadius * 2f, 0.01f, targetRadius * 2f);
            disc.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            disc.GetComponent<Renderer>().sharedMaterial = targetMaterial;

            const int pieces = 20;
            for (int i = 0; i < pieces; i++)
            {
                float angle = i * Mathf.PI * 2f / pieces;
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(piece.GetComponent<Collider>());
                piece.transform.SetParent(_target, false);
                piece.transform.localPosition = new Vector3(Mathf.Cos(angle) * targetRadius, 1.2f, Mathf.Sin(angle) * targetRadius);
                piece.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
                piece.transform.localScale = new Vector3(0.2f, 0.2f, 2f * Mathf.PI * targetRadius / pieces * 1.1f);
                piece.GetComponent<Renderer>().sharedMaterial = targetMaterial;
            }
        }
    }
}
