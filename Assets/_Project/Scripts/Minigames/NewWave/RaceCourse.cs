using System.Collections.Generic;
using UnityEngine;

namespace Kaos.Minigames.NewWave
{
    /// <summary>Pistteki sabit kutu (blok, kapı); merkez ve boyut dünya biriminde.</summary>
    public readonly struct RaceBox
    {
        public RaceBox(Vector3 center, Vector3 size)
        {
            Center = center;
            Size = size;
        }

        public Vector3 Center { get; }
        public Vector3 Size { get; }
    }

    /// <summary>Uçurum: pistin tamamını keser; üstünden atlanır ya da dar köprüden geçilir.</summary>
    public readonly struct RaceGap
    {
        public RaceGap(float fromZ, float toZ, float bridgeX, float bridgeHalfWidth)
        {
            FromZ = fromZ;
            ToZ = toZ;
            BridgeX = bridgeX;
            BridgeHalfWidth = bridgeHalfWidth;
        }

        public float FromZ { get; }
        public float ToZ { get; }
        public float BridgeX { get; }
        public float BridgeHalfWidth { get; }
    }

    /// <summary>Bot ara noktası (x, z). Hassas nokta (köprü ağzı) tam varılmadan geçilmez.</summary>
    public readonly struct RaceWaypoint
    {
        public RaceWaypoint(float x, float z, bool precise = false)
        {
            Point = new Vector2(x, z);
            Precise = precise;
        }

        public Vector2 Point { get; }
        public bool Precise { get; }
    }

    /// <summary>
    /// Dönen süpürge: pivottan geçen uzun çubuk (iki kol), yere yakın döner. Üstünden zıplamayanı dönüş yönünde savurur.
    /// Ortadaki direk sabittir (sahnede çarpıştırıcılı).
    /// </summary>
    public readonly struct RaceSweeper
    {
        public const float BarTop = 0.75f;      // Ayaklar bundan alçaktaysa çubuk çarpar.
        public const float HitHalfWidth = 0.6f; // Çubuğun yarı kalınlığı + karakter yarıçapı.
        public const float PostRadius = 0.7f;

        public RaceSweeper(Vector2 pivot, float radius, float degreesPerSecond, float phaseDegrees)
        {
            Pivot = pivot;
            Radius = radius;
            DegreesPerSecond = degreesPerSecond;
            PhaseDegrees = phaseDegrees;
        }

        public Vector2 Pivot { get; }
        public float Radius { get; }
        public float DegreesPerSecond { get; }
        public float PhaseDegrees { get; }

        /// <summary>Çubuğun açısı (derece; 0 = +x, artış +z'ye doğru).</summary>
        public float AngleDegrees(float time) => PhaseDegrees + DegreesPerSecond * time;

        /// <summary>Çubuğun yatay yönü (x, z).</summary>
        public Vector2 Direction(float time)
        {
            float a = AngleDegrees(time) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        public bool Hits(Vector2 position, float feetHeight, float time, out Vector2 pushDirection)
        {
            pushDirection = Vector2.zero;
            if (feetHeight > BarTop)
            {
                return false;
            }

            Vector2 relative = position - Pivot;
            Vector2 d = Direction(time);
            float along = Vector2.Dot(relative, d);
            if (Mathf.Abs(along) > Radius + 0.3f || Mathf.Abs(along) < PostRadius)
            {
                return false;
            }

            float across = d.x * relative.y - d.y * relative.x;
            if (Mathf.Abs(across) > HitHalfWidth)
            {
                return false;
            }

            // Çubuğun o noktadaki hareket yönü (dönüşe teğet).
            pushDirection = new Vector2(-d.y, d.x) * Mathf.Sign(along * DegreesPerSecond);
            return true;
        }

        /// <summary>
        /// Bu hızla giden karaktere çubuk kaç saniye sonra çarpar (<paramref name="horizon"/> içinde çarpmazsa sonsuz; şu an çarpıyorsa 0).
        /// Karakterin kendi hareketi de hesaba katılır: çubuğa doğru koşan için çubuk durana göre çok daha erken gelir.
        /// </summary>
        public float SecondsUntilHit(Vector2 position, Vector2 velocity, float time, float horizon = 0.8f)
        {
            const float Resolution = 0.01f;
            if ((position - Pivot).magnitude > Radius + 0.3f + velocity.magnitude * horizon)
            {
                return float.PositiveInfinity;
            }

            for (float t = 0f; t <= horizon; t += Resolution)
            {
                if (Hits(position + velocity * t, 0f, time + t, out _))
                {
                    return t;
                }
            }

            return float.PositiveInfinity;
        }
    }

    /// <summary>İtici: pistin enine gidip gelen büyük blok; yolundakini yana ve biraz geriye iter.</summary>
    public readonly struct RacePusher
    {
        public const float CharacterRadius = 0.35f;

        public RacePusher(float z, float halfWidth, float halfDepth, float height, float amplitude, float periodSeconds, float phase)
        {
            Z = z;
            HalfWidth = halfWidth;
            HalfDepth = halfDepth;
            Height = height;
            Amplitude = amplitude;
            PeriodSeconds = periodSeconds;
            Phase = phase;
        }

        public float Z { get; }
        public float HalfWidth { get; }
        public float HalfDepth { get; }
        public float Height { get; }
        public float Amplitude { get; }
        public float PeriodSeconds { get; }
        public float Phase { get; }

        public float CenterX(float time) => Amplitude * Mathf.Sin(time * 2f * Mathf.PI / PeriodSeconds + Phase);

        public float VelocityX(float time) =>
            Amplitude * 2f * Mathf.PI / PeriodSeconds * Mathf.Cos(time * 2f * Mathf.PI / PeriodSeconds + Phase);

        /// <summary>Blok bu x'i (pay ile) kaplıyor mu?</summary>
        public bool Covers(float x, float time, float margin) => Mathf.Abs(x - CenterX(time)) < HalfWidth + CharacterRadius + margin;

        /// <summary>Önümüzdeki süre içinde blok bu x'e gelecek mi (bot geçiş zamanlaması)?</summary>
        public bool CoversWithin(float x, float time, float seconds, float margin)
        {
            for (float t = 0f; t <= seconds; t += 0.05f)
            {
                if (Covers(x, time + t, margin))
                {
                    return true;
                }
            }

            return false;
        }

        public bool Hits(Vector2 position, float feetHeight, float time, out Vector2 pushDirection)
        {
            pushDirection = Vector2.zero;
            if (feetHeight > Height || Mathf.Abs(position.y - Z) > HalfDepth + CharacterRadius || !Covers(position.x, time, 0f))
            {
                return false;
            }

            float vx = VelocityX(time);
            float side = Mathf.Abs(vx) > 1f ? Mathf.Sign(vx) : Mathf.Sign(position.x - CenterX(time));
            pushDirection = new Vector2(side, -0.45f).normalized;
            return true;
        }
    }

    /// <summary>
    /// Kaos Koşusu pisti (2026-12-04, proje sahibi: "uzat ve piste zorluklar ekle"). Koridor +z yönünde, 13 m geniş, ~140 m uzun:
    /// zikzak bloklar → dönen süpürgeler (zıpla) → köprülü uçurumlar (atla ya da köprüden geç) → enine iticiler (zamanla)
    /// → dar kapı ve hızlı son süpürge → bitiş. Düşen son kontrol noktasından devam eder.
    /// Hareketli engeller ağda ortak oyun süresinden hesaplanır (ağ nesnesi gerekmez); çarpmayı host uygular.
    /// Sahnedeki sabit parçaları <c>KAOS &gt; Sahne &gt; Kaos Koşusu Pistini Kur</c> bu veriden kurar. Unity sahnesine bağlı değildir (testli).
    /// </summary>
    public static class RaceCourse
    {
        public const float HalfWidth = 6.5f;
        public const float StartZ = -6f;
        public const float FinishZ = 133f;
        public const float BackWallZ = -15f;
        public const float FrontWallZ = 141f;
        public const float HazardCooldownSeconds = 0.8f;

        private const float SweeperPushSpeed = 9f;
        private const float SweeperLift = 5f;
        private const float PusherPushSpeed = 10f;
        private const float PusherLift = 3f;

        public static readonly RaceBox[] Blocks =
        {
            // 1. bölüm: zikzak bloklar.
            new RaceBox(new Vector3(3.2f, 0.75f, 8f), new Vector3(5f, 1.5f, 1.2f)),
            new RaceBox(new Vector3(-3.2f, 0.75f, 16f), new Vector3(5f, 1.5f, 1.2f)),
            new RaceBox(new Vector3(3.2f, 0.75f, 24f), new Vector3(5f, 1.5f, 1.2f)),
            // Final kapısı: ortada 3,5 m açıklık.
            new RaceBox(new Vector3(-4f, 1.25f, 115.5f), new Vector3(4.5f, 2.5f, 1.2f)),
            new RaceBox(new Vector3(4f, 1.25f, 115.5f), new Vector3(4.5f, 2.5f, 1.2f)),
        };

        // Dönüş yönü: botların geçtiği yarıda çubuk karşıdan gelir (diğer yarıda koşucuyla aynı yöne gider: fark eden insan oyuncuya avantaj).
        public static readonly RaceSweeper[] Sweepers =
        {
            new RaceSweeper(new Vector2(0f, 36f), 6.2f, -100f, 0f),
            new RaceSweeper(new Vector2(0f, 50f), 6.2f, 125f, 90f),
            new RaceSweeper(new Vector2(0f, 124f), 6.2f, -150f, 45f), // Bitişten önce hızlı son süpürge.
        };

        public static readonly RaceGap[] Gaps =
        {
            new RaceGap(63f, 66f, -4f, 0.7f),
            new RaceGap(71f, 74f, 4f, 0.7f),
            new RaceGap(79f, 82f, 0f, 0.7f),
        };

        public static readonly RacePusher[] Pushers =
        {
            new RacePusher(92f, 2.5f, 0.75f, 1.6f, 3.75f, 2.6f, 0f),
            new RacePusher(99f, 2.5f, 0.75f, 1.6f, 3.75f, 2.6f, 2.1f),
            new RacePusher(106f, 2.5f, 0.75f, 1.6f, 3.75f, 2.6f, 4.2f),
        };

        /// <summary>Düşen oyuncu, ulaştığı en ileri kontrol noktasından devam eder (z).</summary>
        public static readonly float[] Checkpoints = { -8f, 28f, 59f, 86f, 111f };

        public static readonly RaceWaypoint[] Waypoints =
        {
            new RaceWaypoint(-3f, 8f), new RaceWaypoint(3f, 16f), new RaceWaypoint(-3f, 24f),
            new RaceWaypoint(2.8f, 36f), new RaceWaypoint(-2.8f, 50f),
            new RaceWaypoint(-4f, 61.5f, true), new RaceWaypoint(-4f, 67.5f),
            new RaceWaypoint(4f, 69.5f, true), new RaceWaypoint(4f, 75.5f),
            new RaceWaypoint(0f, 77.5f, true), new RaceWaypoint(0f, 84f),
            new RaceWaypoint(4.5f, 89f), new RaceWaypoint(4.5f, 109f),
            new RaceWaypoint(0f, 113f, true), new RaceWaypoint(0f, 118f),
            new RaceWaypoint(2.8f, 124f), new RaceWaypoint(0f, FinishZ + 4f),
        };

        /// <summary>Zeminin parçaları (z aralıkları); aralarda uçurum vardır.</summary>
        public static IEnumerable<Vector2> FloorSegments()
        {
            float from = BackWallZ;
            foreach (RaceGap gap in Gaps)
            {
                yield return new Vector2(from, gap.FromZ);
                from = gap.ToZ;
            }

            yield return new Vector2(from, FrontWallZ);
        }

        /// <summary>En ileri gidilen z'ye göre devam noktasının z'si.</summary>
        public static float CheckpointFor(float bestZ)
        {
            float result = Checkpoints[0];
            foreach (float z in Checkpoints)
            {
                if (z <= bestZ)
                {
                    result = z;
                }
            }

            return result;
        }

        /// <summary>Bu konumdaki karakter hareketli bir engele çarpıyor mu? Çarpıyorsa savrulma hızı (x, yukarı, z).</summary>
        public static bool HazardHit(Vector2 position, float feetHeight, float time, out Vector3 knockback)
        {
            foreach (RaceSweeper sweeper in Sweepers)
            {
                if (sweeper.Hits(position, feetHeight, time, out Vector2 push))
                {
                    knockback = new Vector3(push.x * SweeperPushSpeed, SweeperLift, push.y * SweeperPushSpeed);
                    return true;
                }
            }

            foreach (RacePusher pusher in Pushers)
            {
                if (pusher.Hits(position, feetHeight, time, out Vector2 push))
                {
                    knockback = new Vector3(push.x * PusherPushSpeed, PusherLift, push.y * PusherPushSpeed);
                    return true;
                }
            }

            knockback = Vector3.zero;
            return false;
        }

        /// <summary>
        /// Botun sıradaki ara noktası. Geçilen noktalar atlanır; hassas nokta (köprü ağzı) ancak yanına varınca ya da
        /// sonraki noktanın hizası geçilince bırakılır (çapraz gidip uçuruma yürümesin).
        /// </summary>
        public static Vector2 NextWaypoint(ref int index, Vector2 position)
        {
            index = Mathf.Max(0, index);
            while (index < Waypoints.Length - 1)
            {
                RaceWaypoint w = Waypoints[index];
                bool arrived = (w.Point - position).magnitude < (w.Precise ? 0.5f : 0.9f); // Köprü 1,4 m geniş.
                bool passed = w.Precise ? position.y > Waypoints[index + 1].Point.y - 1f : position.y > w.Point.y - 1f;
                if (!arrived && !passed)
                {
                    break;
                }

                index++;
            }

            return Waypoints[index].Point;
        }
    }
}
