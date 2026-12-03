using System.Collections.Generic;
using Kaos.Settings;
using UnityEngine;

namespace Kaos.Effects
{
    /// <summary>Görsel efekt türleri (F11.4).</summary>
    public enum VfxId
    {
        /// <summary>Küçük toz bulutu (zıplama, yere inme).</summary>
        Dust,

        /// <summary>Çarpma: toz + saçılan yıldızlar (fırlatılan biri yere/duvara çarptı).</summary>
        Impact,

        /// <summary>Elenme: renkli parçacık patlaması (oyuncu rengiyle).</summary>
        Poof,

        /// <summary>Bomba patlaması: turuncu-sarı ateş topu + duman.</summary>
        Explosion,

        /// <summary>Karo çatlaması / düşmesi: küçük taş tozu.</summary>
        Crumble,

        /// <summary>Tutma anı: küçük parıltı.</summary>
        Sparkle,
    }

    /// <summary>
    /// Görsel efekt çalıcı (F11.4): Unity'nin parçacık sistemiyle koddan kurulan küçük efektler. 2026-12-03: her efekt kendi
    /// Kenney Particle Pack (CC0) dokusunu kullanır (Resources/Vfx); doku yoksa eski yumuşak daireye döner. Çarpma, elenme ve
    /// patlamanın ikinci katmanı (yıldız / parıltı / duman) ayrı dokulu ikinci bir parçacık sistemidir.
    /// Her tür için bir parçacık sistemi tutulur; Play çağrısı o noktada bir kerelik patlama yayar (yeni nesne oluşturmaz).
    /// "Hareketi azalt" açıksa parçacık sayısı yarıya iner. Yalnızca görüntüdür, oynanışa etkisi yoktur.
    /// </summary>
    public sealed class VfxService : MonoBehaviour
    {
        private static VfxService _instance;
        private readonly Dictionary<VfxId, ParticleSystem> _systems = new Dictionary<VfxId, ParticleSystem>();
        private readonly Dictionary<VfxId, ParticleSystem> _second = new Dictionary<VfxId, ParticleSystem>();
        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
        private Material _material;

        /// <summary>Efektin ana dokusu (Resources/Vfx/kenney_*.png).</summary>
        public static string TextureOf(VfxId id)
        {
            switch (id)
            {
                case VfxId.Dust: return "smoke_07";
                case VfxId.Impact: return "smoke_04";
                case VfxId.Poof: return "smoke_08";
                case VfxId.Explosion: return "fire_01";
                case VfxId.Crumble: return "dirt_02";
                default: return "star_07";
            }
        }

        /// <summary>İkinci katmanın dokusu ve rengi (yoksa null).</summary>
        public static (string Texture, Color Color)? SecondLayerOf(VfxId id)
        {
            switch (id)
            {
                case VfxId.Impact: return ("star_06", new Color(1f, 0.92f, 0.35f));
                case VfxId.Poof: return ("star_07", Color.white);
                case VfxId.Explosion: return ("smoke_09", new Color(0.35f, 0.33f, 0.38f, 0.85f));
                default: return null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null)
            {
                return;
            }

            var go = new GameObject("VfxService");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<VfxService>();
        }

        /// <summary>Efekti bu noktada bir kez oynatır. <paramref name="tint"/> verilirse parçacıklar o renge boyanır.</summary>
        public static void Play(VfxId id, Vector3 position, Color? tint = null)
        {
            if (_instance != null)
            {
                _instance.Emit(id, position, tint);
            }
        }

        private void Awake()
        {
            _material = Resources.Load<Material>("VfxParticle");
        }

        private void Emit(VfxId id, Vector3 position, Color? tint)
        {
            if (_material == null)
            {
                return;
            }

            if (!_systems.TryGetValue(id, out ParticleSystem system) || system == null)
            {
                system = Build(id, TextureOf(id), false);
                _systems[id] = system;
            }

            (int count, Color baseColor) = Spec(id);
            if (GameSettings.Current.reduceMotion)
            {
                count = Mathf.Max(1, count / 2);
            }

            var emit = new ParticleSystem.EmitParams
            {
                position = position,
                applyShapeToPosition = true,
            };
            if (tint.HasValue)
            {
                emit.startColor = tint.Value;
            }

            system.Emit(emit, count);
            (string Texture, Color Color)? layer = SecondLayerOf(id);
            if (layer.HasValue)
            {
                // İkinci katman: yıldızlar / parıltı / duman, kendi dokusu ve rengiyle.
                if (!_second.TryGetValue(id, out ParticleSystem second) || second == null)
                {
                    second = Build(id, layer.Value.Texture, true);
                    _second[id] = second;
                }

                var secondEmit = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true, startColor = layer.Value.Color };
                second.Emit(secondEmit, Mathf.Max(1, count / 2));
            }
        }

        /// <summary>Dokuya özel malzeme (paylaşılır). Doku bulunamazsa ortak yumuşak daire malzemesi.</summary>
        private Material MaterialFor(string texture)
        {
            if (_materials.TryGetValue(texture, out Material cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = Resources.Load<Texture2D>("Vfx/kenney_" + texture);
            Material material = _material;
            if (tex != null)
            {
                material = new Material(_material) { name = "Vfx_" + texture, mainTexture = tex };
            }

            _materials[texture] = material;
            return material;
        }

        private static (int Count, Color Color) Spec(VfxId id)
        {
            switch (id)
            {
                case VfxId.Impact: return (14, new Color(0.92f, 0.88f, 0.80f, 0.9f));
                case VfxId.Poof: return (26, new Color(1f, 1f, 1f, 1f));
                case VfxId.Explosion: return (34, new Color(1f, 0.62f, 0.18f, 1f));
                case VfxId.Crumble: return (8, new Color(0.75f, 0.68f, 0.55f, 0.9f));
                case VfxId.Sparkle: return (6, new Color(1f, 0.95f, 0.6f, 1f));
                default: return (6, new Color(0.9f, 0.86f, 0.78f, 0.8f));
            }
        }

        private ParticleSystem Build(VfxId id, string texture, bool secondLayer)
        {
            var go = new GameObject("Vfx_" + id + (secondLayer ? "_2" : string.Empty));
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MaterialFor(texture);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            bool cloud = texture.StartsWith("smoke") || texture.StartsWith("dirt") || texture.StartsWith("fire");

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = true; // Hep çalışır durumda; yayma yalnızca Emit ile (yayma modülü kapalı).
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.startColor = Spec(id).Color;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false; // Yalnızca Emit ile.

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;

            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;

            ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            switch (id)
            {
                case VfxId.Dust:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
                    main.gravityModifier = -0.05f;
                    shape.shapeType = ParticleSystemShapeType.Circle;
                    shape.radius = 0.35f;
                    shape.rotation = new Vector3(90f, 0f, 0f);
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.4f));
                    break;
                case VfxId.Impact:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
                    main.gravityModifier = 0.6f;
                    shape.shapeType = ParticleSystemShapeType.Hemisphere;
                    shape.radius = 0.3f;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));
                    break;
                case VfxId.Poof:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
                    main.gravityModifier = 0.8f;
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.5f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f));
                    break;
                case VfxId.Explosion:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
                    main.gravityModifier = -0.15f;
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.6f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.6f));
                    break;
                case VfxId.Crumble:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
                    main.gravityModifier = 1f;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    shape.scale = new Vector3(1.6f, 0.1f, 1.6f);
                    break;
                default: // Sparkle
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.5f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
                    shape.shapeType = ParticleSystemShapeType.Sphere;
                    shape.radius = 0.3f;
                    size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
                    break;
            }

            // Kenney dokularında kenar boşluğu var: bulutlar biraz büyür ve rastgele döner (tekrar eden görünüm olmasın).
            float sizeScale = cloud ? 1.7f : 1.3f;
            ParticleSystem.MinMaxCurve startSize = main.startSize;
            main.startSize = new ParticleSystem.MinMaxCurve(startSize.constantMin * sizeScale, startSize.constantMax * sizeScale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            if (secondLayer)
            {
                // İkinci katman: yıldız/parıltı daha hızlı saçılır ve döner; duman daha yavaş yükselir.
                ParticleSystem.RotationOverLifetimeModule spin = ps.rotationOverLifetime;
                spin.enabled = !cloud;
                spin.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
                if (cloud)
                {
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
                    main.gravityModifier = -0.1f;
                }
            }

            ps.Play();
            return ps;
        }
    }
}
