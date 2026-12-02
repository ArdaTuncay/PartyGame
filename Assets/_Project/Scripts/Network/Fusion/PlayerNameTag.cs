using Kaos.Network.Spike;
using Kaos.Settings;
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
        private const float FontSize = 4.2f;

        private PlayerCharacterKcc _character;
        private TextMeshPro _label;
        private Camera _camera;
        private int _shownId;
        private bool _shownColorblind;

        private void Awake()
        {
            _character = GetComponent<PlayerCharacterKcc>();
            if (_character == null)
            {
                enabled = false; // Eski CharacterController karakterinde kimlik yok; etiket gösterilmez.
            }
        }

        private string _shownTitle;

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
            bool colorblind = GameSettings.Current.colorblindColors;
            string titleKey = Match.MatchManager.Instance != null ? Match.MatchManager.Instance.ExtrasOf(id).TitleKey : null;
            if (id != _shownId || colorblind != _shownColorblind || titleKey != _shownTitle)
            {
                _shownId = id;
                _shownColorblind = colorblind;
                _shownTitle = titleKey;
                // Renk körü modunda renge ek olarak koltuk numarası yazılır (renk tek ipucu olmasın).
                string name = TrainingSession.Active && id >= 2001 ? UiText.Get(TrainingTexts.Dummy) : UiText.PlayerName(id);
                _label.text = colorblind ? "[" + PlayerPalette.Mark(_character.ColorSlot) + "] " + name : name;
                if (titleKey != null)
                {
                    _label.text += "\n<size=65%><color=#FFD45A>" + UiText.Get(titleKey) + "</color></size>"; // Unvan (rozet).
                }
                _label.color = PlayerPalette.ColorOf(_character.ColorSlot);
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
            text.fontStyle = FontStyles.Bold;
            text.outlineWidth = 0.3f;
            text.outlineColor = new Color32(20, 14, 40, 255);
            text.sortingOrder = 10;
            UI.TextStyle.AddShadow(text.fontMaterial, 0.9f); // Netlik: koyu kontur + alt gölge, her zeminde okunur.
            return text;
        }
    }
}
