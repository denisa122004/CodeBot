using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Clipurile de animație ale robotului (salvate ca .anim) și Animator Controller-ul cu stările
    /// Idle, Move, Jump, Interact, Success, Fail. Clipurile animă doar piesele din „Model”
    /// (corp, cap, brațe, picioare) – niciodată rădăcina, deci nu există root motion.
    /// </summary>
    public static class AnimGen
    {
        public const string Folder = "Assets/CodeBot/Generated/Animations";
        public const string ControllerPath = Folder + "/Robot.controller";

        private const string Body = "Body", Head = "Body/Head", Antenna = "Body/Head/Antenna",
            ArmL = "Body/ArmL", ArmR = "Body/ArmR", LegL = "LegL", LegR = "LegR";

        private static readonly Vector3 BodyPos = new Vector3(0, 0.55f, 0);

        public static AnimatorController GenerateAll()
        {
            GenGuard.EnsureFolder(Folder);

            var idle = Clip("Robot_Idle", 2f, true, c =>
            {
                Pos(c, Body, Key(0, 0.55f), Key(1f, 0.575f), Key(2f, 0.55f));
                Rot(c, Head, 'z', Key(0, 0), Key(0.5f, 4), Key(1.5f, -4), Key(2f, 0));
                Rot(c, Antenna, 'z', Key(0, 0), Key(1f, 10), Key(2f, 0));
                Rot(c, ArmL, 'z', Key(0, -6), Key(1f, -10), Key(2f, -6));
                Rot(c, ArmR, 'z', Key(0, 6), Key(1f, 10), Key(2f, 6));
            });

            var move = Clip("Robot_Move", 0.5f, true, c =>
            {
                Pos(c, Body, Key(0, 0.55f), Key(0.125f, 0.585f), Key(0.25f, 0.55f), Key(0.375f, 0.585f), Key(0.5f, 0.55f));
                Rot(c, Body, 'x', Key(0, 6), Key(0.5f, 6));
                Rot(c, LegL, 'x', Key(0, 28), Key(0.25f, -28), Key(0.5f, 28));
                Rot(c, LegR, 'x', Key(0, -28), Key(0.25f, 28), Key(0.5f, -28));
                Rot(c, ArmL, 'x', Key(0, -25), Key(0.25f, 25), Key(0.5f, -25));
                Rot(c, ArmR, 'x', Key(0, 25), Key(0.25f, -25), Key(0.5f, 25));
                Rot(c, Antenna, 'x', Key(0, -10), Key(0.25f, 5), Key(0.5f, -10));
            });

            var jump = Clip("Robot_Jump", 0.6f, false, c =>
            {
                Pos(c, Body, Key(0, 0.55f), Key(0.12f, 0.43f), Key(0.3f, 0.62f), Key(0.5f, 0.52f), Key(0.6f, 0.55f));
                Rot(c, ArmL, 'x', Key(0, 0), Key(0.12f, 30), Key(0.3f, -150), Key(0.5f, -40), Key(0.6f, 0));
                Rot(c, ArmR, 'x', Key(0, 0), Key(0.12f, 30), Key(0.3f, -150), Key(0.5f, -40), Key(0.6f, 0));
                Rot(c, LegL, 'x', Key(0, 0), Key(0.12f, -20), Key(0.3f, 35), Key(0.5f, 0));
                Rot(c, LegR, 'x', Key(0, 0), Key(0.12f, -20), Key(0.3f, 35), Key(0.5f, 0));
                Rot(c, Antenna, 'x', Key(0, 0), Key(0.3f, -30), Key(0.6f, 0));
            });

            var interact = Clip("Robot_Interact", 0.6f, false, c =>
            {
                Rot(c, ArmR, 'x', Key(0, 0), Key(0.2f, -95), Key(0.33f, -80), Key(0.45f, -95), Key(0.6f, 0));
                Rot(c, Head, 'x', Key(0, 0), Key(0.2f, 10), Key(0.6f, 0));
                Pos(c, Body, Key(0, 0.55f), Key(0.6f, 0.55f));
            });

            var success = Clip("Robot_Success", 1.2f, false, c =>
            {
                Pos(c, Body, Key(0, 0.55f), Key(0.2f, 0.72f), Key(0.4f, 0.55f), Key(0.6f, 0.66f), Key(0.8f, 0.55f), Key(1.2f, 0.55f));
                Rot(c, ArmL, 'x', Key(0, 0), Key(0.25f, -165), Key(1.2f, -165));
                Rot(c, ArmR, 'x', Key(0, 0), Key(0.25f, -165), Key(1.2f, -165));
                Rot(c, ArmL, 'z', Key(0, 0), Key(0.25f, -20), Key(0.5f, -40), Key(0.75f, -20), Key(1f, -40), Key(1.2f, -30));
                Rot(c, ArmR, 'z', Key(0, 0), Key(0.25f, 20), Key(0.5f, 40), Key(0.75f, 20), Key(1f, 40), Key(1.2f, 30));
                Rot(c, Head, 'z', Key(0, 0), Key(0.3f, 10), Key(0.6f, -10), Key(0.9f, 10), Key(1.2f, 0));
            });

            var fail = Clip("Robot_Fail", 1f, false, c =>
            {
                Pos(c, Body, Key(0, 0.55f), Key(0.4f, 0.49f), Key(1f, 0.49f));
                Rot(c, Body, 'z', Key(0, 0), Key(0.4f, -12), Key(1f, -10));
                Rot(c, Head, 'x', Key(0, 0), Key(0.4f, 28), Key(1f, 25));
                Rot(c, Head, 'z', Key(0, 0), Key(0.4f, 12), Key(1f, 10));
                Rot(c, ArmL, 'x', Key(0, 0), Key(0.4f, 15), Key(1f, 15));
                Rot(c, ArmR, 'x', Key(0, 0), Key(0.4f, 15), Key(1f, 15));
                Rot(c, Antenna, 'z', Key(0, 0), Key(0.3f, 45), Key(0.6f, 25), Key(1f, 32));
            });

            return Controller(idle, move, jump, interact, success, fail);
        }

        // ------------------------------------------------------------------ clipuri

        private struct K { public float t, v; }
        private static K Key(float t, float v) => new K { t = t, v = v };

        private static AnimationClip Clip(string name, float length, bool loop, System.Action<AnimationClip> build)
        {
            string path = $"{Folder}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool exists = clip != null;
            if (exists && !GenGuard.CanWrite(path)) return clip;
            if (!exists) clip = new AnimationClip { name = name };
            clip.ClearCurves();
            clip.frameRate = 30;
            build(clip);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.stopTime = length;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            if (!exists) AssetDatabase.CreateAsset(clip, path);
            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssetIfDirty(clip);
            GenGuard.Record(path);
            return clip;
        }

        private static AnimationCurve Curve(K[] keys)
        {
            var c = new AnimationCurve(keys.Select(k => new Keyframe(k.t, k.v)).ToArray());
            for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
            return c;
        }

        /// <summary>Animă doar Y-ul poziției locale (X/Z rămân la valoarea de bază, ca să nu apară curbe incomplete).</summary>
        private static void Pos(AnimationClip clip, string path, params K[] yKeys)
        {
            Vector3 basePos = path == Body ? BodyPos : Vector3.zero;
            float endT = yKeys[yKeys.Length - 1].t;
            clip.SetCurve(path, typeof(Transform), "m_LocalPosition.x", AnimationCurve.Constant(0, endT, basePos.x));
            clip.SetCurve(path, typeof(Transform), "m_LocalPosition.y", Curve(yKeys));
            clip.SetCurve(path, typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0, endT, basePos.z));
        }

        /// <summary>Animă o componentă a rotației (grade). Celelalte componente primesc curbe constante 0, dacă lipsesc.</summary>
        private static void Rot(AnimationClip clip, string path, char axis, params K[] keys)
        {
            float endT = keys[keys.Length - 1].t;
            foreach (char a in new[] { 'x', 'y', 'z' })
            {
                var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw." + a);
                if (a == axis) AnimationUtility.SetEditorCurve(clip, binding, Curve(keys));
                else if (AnimationUtility.GetEditorCurve(clip, binding) == null)
                    AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0, endT, 0f));
            }
        }

        // ------------------------------------------------------------------ controller

        private static AnimatorController Controller(AnimationClip idle, AnimationClip move, AnimationClip jump,
                                                     AnimationClip interact, AnimationClip success, AnimationClip fail)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null)
            {
                // Controller-ul există și are deja structura completă: clipurile au fost actualizate pe loc,
                // deci nu îl reconstruim (păstrăm GUID-ul și eventualele ajustări manuale).
                var names = existing.layers[0].stateMachine.states.Select(s => s.state.name).ToArray();
                bool complete = new[] { "Idle", "Move", "Jump", "Interact", "Success", "Fail" }.All(names.Contains);
                if (complete) return existing;
                if (!GenGuard.CanWrite(ControllerPath)) return existing;
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("Moving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Success", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Fail", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Reset", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle", new Vector3(300, 0));
            var sMove = sm.AddState("Move", new Vector3(300, 120));
            var sJump = sm.AddState("Jump", new Vector3(560, -80));
            var sInteract = sm.AddState("Interact", new Vector3(560, 40));
            var sSuccess = sm.AddState("Success", new Vector3(560, 160));
            var sFail = sm.AddState("Fail", new Vector3(560, 280));
            sIdle.motion = idle; sMove.motion = move; sJump.motion = jump;
            sInteract.motion = interact; sSuccess.motion = success; sFail.motion = fail;
            sm.defaultState = sIdle;

            // Idle <-> Move după parametrul „Moving”
            var t1 = sIdle.AddTransition(sMove); t1.hasExitTime = false; t1.duration = 0.08f;
            t1.AddCondition(AnimatorConditionMode.If, 0, "Moving");
            var t2 = sMove.AddTransition(sIdle); t2.hasExitTime = false; t2.duration = 0.12f;
            t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Moving");

            // acțiuni declanșate din orice stare
            AnyTo(sm, sJump, "Jump", 0.05f);
            AnyTo(sm, sInteract, "Interact", 0.05f);
            AnyTo(sm, sSuccess, "Success", 0.1f);
            AnyTo(sm, sFail, "Fail", 0.1f);
            AnyTo(sm, sIdle, "Reset", 0.05f);

            // Jump și Interact revin singure în Idle la finalul clipului
            foreach (var s in new[] { sJump, sInteract })
            {
                var back = s.AddTransition(sIdle);
                back.hasExitTime = true; back.exitTime = 0.95f; back.duration = 0.08f;
            }
            // Success și Fail rămân pe ultimul cadru până la „Reset”

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            GenGuard.Record(ControllerPath);
            return ctrl;
        }

        private static void AnyTo(AnimatorStateMachine sm, AnimatorState target, string trigger, float duration)
        {
            var t = sm.AddAnyStateTransition(target);
            t.hasExitTime = false;
            t.duration = duration;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0, trigger);
        }
    }
}
