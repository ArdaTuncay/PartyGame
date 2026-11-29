using Fusion;
using Kaos.Minigames.Yanki;
using Kaos.UI;
using UnityEngine;

namespace Kaos.Network.Match
{
    /// <summary>
    /// Yankı'nın hayaleti (F15): bir oyuncunun geçmişteki yürüyüşünü oynayan şeffaf kopya. Yolu host'ta oynar ve konumu
    /// NetworkTransform ile herkese gider; savurma kararı host'taki YankiMinigame'dedir. Rengi sahibinin renginin şeffafıdır.
    /// </summary>
    public sealed class YankiGhost : NetworkBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColor = Shader.PropertyToID("_Color");

        [SerializeField] private Renderer body;
        [Range(0.1f, 1f)] [SerializeField] private float alpha = 0.5f;

        [Networked] private int OwnerSlot { get; set; }

        // Yalnızca host'ta.
        private GhostPath _path;
        private float _age;
        private MaterialPropertyBlock _block;

        /// <summary>Doğmadan hemen önce host çağırır.</summary>
        public void InitHost(GhostPath path, int ownerSlot)
        {
            _path = path;
            OwnerSlot = ownerSlot;
            transform.position = path.Points[0];
        }

        /// <summary>Hayaletin şu anki konumu ve hızı (host).</summary>
        public Vector3 Position => transform.position;

        public Vector3 Velocity => _path != null ? _path.VelocityAt(_age) : Vector3.zero;

        public int OwnerId => _path != null ? _path.OwnerId : 0;

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _path == null)
            {
                return;
            }

            _age += Runner.DeltaTime;
            if (_path.IsFinished(_age))
            {
                Runner.Despawn(Object);
                return;
            }

            transform.position = _path.PositionAt(_age);
        }

        public override void Render()
        {
            if (body == null)
            {
                return;
            }

            _block ??= new MaterialPropertyBlock();
            Color color = LobbyScreen.PlayerColors[Mathf.Abs(OwnerSlot) % LobbyScreen.PlayerColors.Length];
            color.a = alpha;
            body.GetPropertyBlock(_block);
            _block.SetColor(BaseColor, color);
            _block.SetColor(LegacyColor, color);
            body.SetPropertyBlock(_block);
        }
    }
}
