using UnityEngine;
using UnityEngine.UI;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Geçici "Maçı Başlat" düğmesi (F04): yalnızca oda sahibinde ve lobideyken görünür.
    /// Faz 9'da (ya da F04 Adım 7'de) ağ lobisi ekranındaki "herkes hazır → başla" akışıyla değişecek.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class StartMatchButton : MonoBehaviour
    {
        [Tooltip("Gösterilip gizlenecek nesne (boşsa düğmenin kendisi).")]
        [SerializeField] private GameObject visual;

        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
            if (visual == null)
            {
                visual = gameObject;
            }
        }

        private void OnEnable() => _button.onClick.AddListener(OnClicked);

        private void OnDisable() => _button.onClick.RemoveListener(OnClicked);

        private void Update()
        {
            MatchManager match = MatchManager.Instance;
            bool show = match != null && match.Object != null && match.Object.IsValid && match.Object.HasStateAuthority &&
                        match.State == Kaos.Match.MatchState.Lobby;
            if (_button.interactable != show)
            {
                _button.interactable = show;
            }

            // Görseli kapatırsak Update de durur; bu yüzden yalnızca alt nesneleri gizleriz.
            foreach (Transform child in visual.transform)
            {
                if (child.gameObject.activeSelf != show)
                {
                    child.gameObject.SetActive(show);
                }
            }

            Graphic graphic = visual.GetComponent<Graphic>();
            if (graphic != null && graphic.enabled != show)
            {
                graphic.enabled = show;
            }
        }

        private void OnClicked()
        {
            MatchManager match = MatchManager.Instance;
            if (match != null)
            {
                match.TryStartMatch();
            }
        }
    }
}
