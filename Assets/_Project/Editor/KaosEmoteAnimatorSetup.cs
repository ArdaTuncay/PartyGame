using System.Linq;
using Kaos.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Kaos.EditorTools
{
    /// <summary>
    /// Yeni emote'ları (7 alay, 8 fırıldak, 9 tekme, 10 ölü taklidi; 2026-12-04) karakter Animator'ına ekler:
    /// KAOS > Animasyon > Emote Durumlarını Kur. Tekrar çalıştırılabilir: var olan durum ve geçişleri ikinci kez eklemez,
    /// yalnızca klibini günceller. Geçişler "Wave" (selam) durumundan kopyalanır, böylece bütün emote'lar aynı kurallarla
    /// girer/çıkar: Any State'ten "State == N" ile girilir; State 0 (yürüme) ya da 1 (havada) olunca çıkılır.
    /// </summary>
    public static class KaosEmoteAnimatorSetup
    {
        private const string ControllerPath = "Assets/_Project/Art/Animation/KaosCharacter.controller";
        private const string AnimFolder = "Assets/_Project/Art/ThirdParty/KayKit_Animations/";
        private const string TemplateState = "Wave";

        private struct Emote
        {
            public CharacterAnimState State;
            public string Fbx;
            public string Take;
            public bool Loop;

            public Emote(CharacterAnimState state, string fbx, string take, bool loop)
            {
                State = state;
                Fbx = fbx;
                Take = take;
                Loop = loop;
            }
        }

        private static readonly Emote[] Emotes =
        {
            new Emote(CharacterAnimState.Taunt, "Rig_Medium_Special.fbx", "Skeletons_Taunt", true),
            new Emote(CharacterAnimState.Spin, "Rig_Medium_CombatMelee.fbx", "Melee_2H_Attack_Spinning", true),
            new Emote(CharacterAnimState.Kick, "Rig_Medium_CombatMelee.fbx", "Melee_Unarmed_Attack_Kick", true),
            // Ölü taklidi: yere yığılır ve son karede kalır (döngü yok).
            new Emote(CharacterAnimState.PlayDead, "Rig_Medium_General.fbx", "Death_A", false),
        };

        [MenuItem("KAOS/Animasyon/Emote Durumlarını Kur")]
        public static void Setup()
        {
            Debug.Log(Run());
        }

        /// <summary>Kurar ve ne yaptığını anlatan kısa bir rapor döndürür (MCP ile çağırmak için).</summary>
        public static string Run()
        {
            var report = new System.Text.StringBuilder("[Emote] ");
            foreach (Emote e in Emotes)
            {
                ConfigureLoop(AnimFolder + e.Fbx, e.Take, e.Loop, report);
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                return report.Append("Animator bulunamadı: ").Append(ControllerPath).ToString();
            }

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState template = FindState(sm, TemplateState);
            AnimatorStateTransition anyTemplate = template == null
                ? null
                : sm.anyStateTransitions.FirstOrDefault(t => t.destinationState == template);
            if (template == null || anyTemplate == null)
            {
                return report.Append("Şablon durum (Wave) ya da onun Any State geçişi yok.").ToString();
            }

            int row = 0;
            foreach (Emote e in Emotes)
            {
                AnimationClip clip = LoadClip(AnimFolder + e.Fbx, e.Take);
                if (clip == null)
                {
                    report.Append("klip yok: ").Append(e.Take).Append("; ");
                    continue;
                }

                string name = e.State.ToString();
                AnimatorState state = FindState(sm, name);
                if (state == null)
                {
                    state = sm.AddState(name, new Vector3(760f, 300f + row * 60f, 0f));
                    report.Append("+durum ").Append(name).Append("; ");
                }

                row++;
                state.motion = clip;
                state.writeDefaultValues = template.writeDefaultValues;
                state.speed = template.speed;

                if (!sm.anyStateTransitions.Any(t => t.destinationState == state))
                {
                    AnimatorStateTransition t = sm.AddAnyStateTransition(state);
                    CopySettings(anyTemplate, t);
                    t.AddCondition(AnimatorConditionMode.Equals, (int)e.State, "State");
                }

                if (state.transitions.Length == 0)
                {
                    foreach (AnimatorStateTransition src in template.transitions)
                    {
                        AnimatorStateTransition t = state.AddTransition(src.destinationState);
                        CopySettings(src, t);
                        foreach (AnimatorCondition c in src.conditions)
                        {
                            t.AddCondition(c.mode, c.threshold, c.parameter);
                        }
                    }
                }
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return report.Append("tamam (").Append(sm.states.Length).Append(" durum)").ToString();
        }

        private static void ConfigureLoop(string fbxPath, string take, bool loop, System.Text.StringBuilder report)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                report.Append("FBX yok: ").Append(fbxPath).Append("; ");
                return;
            }

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
            }

            bool changed = false;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                if (clip.takeName == take && clip.loopTime != loop)
                {
                    clip.loopTime = loop;
                    clip.loopPose = loop;
                    changed = true;
                }
            }

            if (changed || importer.clipAnimations.Length == 0)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }

        private static AnimationClip LoadClip(string fbxPath, string take)
        {
            return AssetDatabase.LoadAllAssetsAtPath(fbxPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => c.name == take && !c.name.StartsWith("__preview__"));
        }

        private static AnimatorState FindState(AnimatorStateMachine sm, string name)
        {
            return sm.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
        }

        private static void CopySettings(AnimatorStateTransition from, AnimatorStateTransition to)
        {
            to.duration = from.duration;
            to.offset = from.offset;
            to.exitTime = from.exitTime;
            to.hasExitTime = from.hasExitTime;
            to.hasFixedDuration = from.hasFixedDuration;
            to.interruptionSource = from.interruptionSource;
            to.orderedInterruption = from.orderedInterruption;
            to.canTransitionToSelf = from.canTransitionToSelf;
        }
    }
}
