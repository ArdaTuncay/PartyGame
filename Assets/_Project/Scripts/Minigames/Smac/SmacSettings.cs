using UnityEngine;

namespace Kaos.Minigames.Smac
{
    /// <summary>Smaç! ayarları (F15, docs/plan/F15_YENI_MINI_OYUNLAR.md). Süre sınırı mini oyun tanımında (Smac.asset) durur.</summary>
    [CreateAssetMenu(fileName = "SmacSettings", menuName = "KAOS/Minigames/Smac Settings")]
    public sealed class SmacSettings : ScriptableObject
    {
        [Header("Arena")]
        [Tooltip("Kare arenanın yarı genişliği (m).")]
        [Min(3f)] [SerializeField] private float arenaHalfSize = 7f;

        [Header("Pota")]
        [Tooltip("Pota bölgesinin yarıçapı (m): fırlatılan oyuncu bunun içine girerse smaç sayılır.")]
        [Min(0.5f)] [SerializeField] private float hoopRadius = 1.8f;

        [Tooltip("Pota bölgesi için en az ayak yüksekliği (m): yerde yürüyen değil, havada olan sayılır.")]
        [Min(0f)] [SerializeField] private float hoopMinHeight = 0.35f;

        [Tooltip("Potanın durabileceği noktalar (x, z). Her smaçtan sonra bir sonrakine geçer.")]
        [SerializeField] private Vector2[] hoopSpots =
        {
            new Vector2(0f, 0f), new Vector2(-4.5f, 4.5f), new Vector2(4.5f, 4.5f), new Vector2(4.5f, -4.5f), new Vector2(-4.5f, -4.5f),
        };

        [Header("Puan")]
        [Tooltip("Smaç atan (oyuncuyu fırlatan) oyuncunun kazandığı puan.")]
        [Min(1)] [SerializeField] private int smashPoints = 3;

        [Tooltip("Fırlatılan oyuncunun tutulduğundan beri bu süre (sn) içinde pota girerse atan puan alır.")]
        [Min(1f)] [SerializeField] private float creditSeconds = 5f;

        [Tooltip("Aynı oyuncudan tekrar smaç puanı için en az bekleme (sn): bir uçuş iki kez sayılmasın.")]
        [Min(0.5f)] [SerializeField] private float victimCooldownSeconds = 2f;

        [Header("Bot")]
        [Tooltip("Botun menzil hesabında kullandığı yerçekimi büyüklüğü (m/sn²); DefaultMovement'taki değerle aynı olmalı.")]
        [Min(1f)] [SerializeField] private float botGravity = 30f;

        public float BotGravity => botGravity;
        public float ArenaHalfSize => arenaHalfSize;
        public float HoopRadius => hoopRadius;
        public float HoopMinHeight => hoopMinHeight;
        public Vector2[] HoopSpots => hoopSpots;
        public int SmashPoints => smashPoints;
        public float CreditSeconds => creditSeconds;
        public float VictimCooldownSeconds => victimCooldownSeconds;
    }
}
