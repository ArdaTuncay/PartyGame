using Kaos.Network.Spike;
using Kaos.UI;
using TMPro;
using UnityEngine;

namespace Kaos.Network
{
    /// <summary>
    /// Karakterin başında oyuncunun adını, oyuncu renginde gösteren, kameraya dönük etiket (F09 Adım 9).
    /// LocalPlayerCamera her karakter doğunca bunu koddan ekler; prefab'lara dokunmak gerekmez.
    /// Maçtaki oyuncu kimliği doğduktan sonra ağdan gelir, bu yüzden etiket ilk uygun karede kurulur.
    /// </summary>
    public sealed class PlayerNameTag : MonoBehaviour
    {
        private const float Height = 2.4f;
        private const float FontSize = 3.5f;

        private PlayerCharacterKcc _character;
        private TextMeshPro _label;
        private Camera _camera;
        private int _shownId;

        private void Awake()
        {
            _character = GetComponent<PlayerCharacterKcc>();
            if (_character == null)
            {
                enabled = false; // Eski CharacterController karakterinde kimlik yok; etiket gösterilmez.
            }
        }

        private void LateUpdate()
        {
            if (_character.Object == null || !_character.Object.IsValid || _character.PlayerId == 0)
            {
                return;
            }

            // Bazı mini oyunlarda (Kalabalık) kimin kim olduğu gizlidir: etiket kapalı.
            bool hidden = Match.MatchManager.ActiveMinigame != null && Match.MatchManager.ActiveMinigame.HidesNameTags;
            if (hidden)
            {
                if (_label != null)
                {
                    _label.gameObject.SetActive(false);
                }

                return;
            }

            if (_label == null)
            {
                _label = CreateLabel();
            }

            if (!_label.gameObject.activeSelf)
            {
                _label.gameObject.SetActive(true);
            }

            int id = _character.PlayerId;
            if (id != _shownId)
            {
                _shownId = id;
                _label.text = UiText.PlayerName(id);
                _label.color = LobbyScreen.PlayerColors[Mathf.Abs(_character.ColorSlot) % LobbyScreen.PlayerColors.Length];
            }

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera != null)
            {
                _label.transform.rotation = _camera.transform.rotation; // Hep ekrana dönük.
            }

            _label.transform.position = transform.position + Vector3.up * Height;
        }

        private void OnDestroy()
        {
            if (_label != null)
            {
                Destroy(_label.gameObject);
            }
        }

        private TextMeshPro CreateLabel()
        {
            var go = new GameObject("NameTag");
            go.transform.SetParent(transform, false);
            TextMeshPro text = go.AddComponent<TextMeshPro>();
            text.fontSize = FontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color32(0, 0, 0, 255);
            text.sortingOrder = 10;
            return text;
        }
    }
}
