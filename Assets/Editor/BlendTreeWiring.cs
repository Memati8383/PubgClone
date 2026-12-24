using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PubgClone.EditorTools
{
    /// <summary>
    /// Builds the Ch15 humanoid controller around two locomotion blend trees.
    /// Sources are the 52 discrete clips already in CharacterCh15.controller; every clip used by
    /// a blend tree is lifted into a looping .anim asset so the Animator never holds on the last
    /// frame, then a new controller (CharacterCh15Blend.controller) is generated and wired onto
    /// CharacterCh15.prefab. The old controller stays on disk as a reference.
    /// </summary>
    public static class BlendTreeWiring
    {
        private const string OldCtrlPath = "Assets/Prefabs/Art/CharacterCh15.controller";
        private const string NewCtrlPath = "Assets/Prefabs/Art/CharacterCh15Blend.controller";
        private const string PrefabPath = "Assets/Prefabs/Art/CharacterCh15.prefab";
        private const string ClipDir = "Assets/Prefabs/Art/BlendClips";

        private static readonly (string State, float X, float Y)[] ArmedPositions =
        {
            ("idle", 0f, 0f),
            ("walk forward", 0f, 0.5f), ("walk backward", 0f, -0.5f),
            ("walk left", -0.5f, 0f), ("walk right", 0.5f, 0f),
            ("walk forward left", -0.5f, 0.5f), ("walk forward right", 0.5f, 0.5f),
            ("walk backward left", -0.5f, -0.5f), ("walk backward right", 0.5f, -0.5f),
            ("run forward", 0f, 1f), ("run backward", 0f, -1f),
            ("run left", -1f, 0f), ("run right", 1f, 0f),
            ("run forward left", -1f, 1f), ("run forward right", 1f, 1f),
            ("run backward left", -1f, -1f), ("run backward right", 1f, -1f),
            ("sprint forward", 0f, 1.6f), ("sprint backward", 0f, -1.6f),
            ("sprint left", -1.6f, 0f), ("sprint right", 1.6f, 0f),
            ("sprint forward left", -1f, 1.6f), ("sprint forward right", 1f, 1.6f),
            ("sprint backward left", -1f, -1.6f), ("sprint backward right", 1f, -1.6f),
        };

        private static readonly (string State, float X, float Y)[] CrouchPositions =
        {
            ("idle crouching", 0f, 0f),
            ("walk crouching forward", 0f, 0.5f),
            ("walk crouching backward", 0f, -0.5f),
            ("walk crouching left", -0.5f, 0f),
            ("walk crouching right", 0.5f, 0f),
            ("walk crouching forward left", -0.5f, 0.5f),
            ("walk crouching forward right", 0.5f, 0.5f),
            ("walk crouching backward left", -0.5f, -0.5f),
            ("walk crouching backward right", 0.5f, -0.5f),
        };

        private static readonly (string State, float Threshold)[] UnarmedPositions =
        {
            ("unarmed breathing idle", 0f),
            ("unarmed walking", 0.5f),
            ("unarmed running", 1f),
        };

        [MenuItem("PubgClone/Wire Blend Trees")]
        public static void Run()
        {
            AnimatorController oldController = AssetDatabase.LoadAssetAtPath<AnimatorController>(OldCtrlPath);
            if (oldController == null)
            {
                Debug.LogError("[Blend] eski controller yok: " + OldCtrlPath);
                return;
            }

            // 1) Map every discrete state name to its clip from the old controller.
            var source = new Dictionary<string, AnimationClip>();
            foreach (var st in oldController.layers[0].stateMachine.states)
            {
                if (st.state != null && st.state.motion is AnimationClip clip && !source.ContainsKey(st.state.name))
                {
                    source[st.state.name] = clip;
                }
            }
            Debug.Log("[Blend] kaynak klip: " + source.Count);

            // 2) Lift every clip a blend tree needs into a looping .anim asset.
            if (!AssetDatabase.IsValidFolder(ClipDir))
            {
                AssetDatabase.CreateFolder("Assets/Prefabs/Art", "BlendClips");
            }

            var looping = new Dictionary<string, AnimationClip>();
            foreach (string name in ArmedPositions.Select(p => p.State)
                         .Concat(CrouchPositions.Select(p => p.State))
                         .Concat(UnarmedPositions.Select(p => p.State))
                         .Append("jump loop")
                         .Append("death from front")
                         .Distinct())
            {
                if (!source.TryGetValue(name, out AnimationClip original))
                {
                    Debug.LogWarning("[Blend] klip bulunamadi: " + name);
                    continue;
                }
                looping[name] = EnsureLoopingClip(name, original);
            }

            // 3) Build the new controller.
            AssetDatabase.DeleteAsset(NewCtrlPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(NewCtrlPath);
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Armed", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Crouching", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Airborne", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            var sm = controller.layers[0].stateMachine;
            sm.name = "Locomotion";

            BlendTree armedTree = Build2DTree(controller, "Armed Locomotion", "MoveX", "MoveZ", ArmedPositions, looping);
            BlendTree crouchTree = Build2DTree(controller, "Crouch Locomotion", "MoveX", "MoveZ", CrouchPositions, looping);
            BlendTree unarmedTree = BuildUnarmedTree(controller, looping);

            AnimatorState armedState = FindState(sm, armedTree);
            AnimatorState crouchState = FindState(sm, crouchTree);
            AnimatorState unarmedState = FindState(sm, unarmedTree);

            AnimatorState jumpState = sm.AddState("Jump");
            if (looping.TryGetValue("jump loop", out AnimationClip jumpClip)) jumpState.motion = jumpClip;
            AnimatorState deathState = sm.AddState("Death");
            if (looping.TryGetValue("death from front", out AnimationClip deathClip)) deathState.motion = deathClip;

            if (armedState != null) sm.defaultState = armedState;

            // 4) Transitions. Any-state first so Dead/Jump win on priority.
            AddAnyState(sm, deathState, 0.12f, true, ("Dead", true));
            AddAnyState(sm, jumpState, 0.12f, true, ("Airborne", true));

            AddTransition(armedState, unarmedState, 0.18f, ("Armed", false), ("Crouching", false), ("Dead", false), ("Airborne", false));
            AddTransition(armedState, crouchState, 0.18f, ("Crouching", true), ("Airborne", false), ("Dead", false));
            AddTransition(unarmedState, armedState, 0.18f, ("Armed", true), ("Crouching", false), ("Dead", false), ("Airborne", false));
            AddTransition(unarmedState, crouchState, 0.18f, ("Crouching", true), ("Airborne", false), ("Dead", false));
            AddTransition(crouchState, armedState, 0.18f, ("Crouching", false), ("Armed", true), ("Dead", false), ("Airborne", false));
            AddTransition(crouchState, unarmedState, 0.18f, ("Crouching", false), ("Armed", false), ("Dead", false), ("Airborne", false));

            AddTransition(jumpState, armedState, 0.15f, ("Airborne", false), ("Dead", false), ("Crouching", false), ("Armed", true));
            AddTransition(jumpState, unarmedState, 0.15f, ("Airborne", false), ("Dead", false), ("Crouching", false), ("Armed", false));
            AddTransition(jumpState, crouchState, 0.15f, ("Airborne", false), ("Dead", false), ("Crouching", true));
            AddTransition(deathState, armedState, 0.25f, ("Dead", false), ("Crouching", false), ("Armed", true));
            AddTransition(deathState, unarmedState, 0.25f, ("Dead", false), ("Crouching", false), ("Armed", false));
            AddTransition(deathState, crouchState, 0.25f, ("Dead", false), ("Crouching", true));

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            // 5) Point the prefab's Animator at the new controller.
            var prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
            Animator animator = prefabRoot.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                animator.runtimeAnimatorController = controller;
                EditorUtility.SetDirty(animator.gameObject);
            }
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
            PrefabUtility.UnloadPrefabContents(prefabRoot);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Blend] hazir: " + NewCtrlPath + " (klip=" + looping.Count + ")");
        }

        private static AnimationClip EnsureLoopingClip(string name, AnimationClip original)
        {
            // Death must hold its final frame; every locomotion clip has to loop. The Animator
            // reads AnimationClipSettings.loopTime, not wrapMode — without this the blend tree
            // runs one cycle and freezes on the last frame.
            bool loop = name != "death from front";
            string safe = name.Replace(" ", "_");
            string assetPath = ClipDir + "/Anim_" + safe + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
            if (existing != null)
            {
                existing.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
                existing.name = name;
                ApplyLoop(existing, loop);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var copy = Object.Instantiate(original);
            copy.name = name;
            copy.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            ApplyLoop(copy, loop);
            AssetDatabase.CreateAsset(copy, assetPath);
            EditorUtility.SetDirty(copy);
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        }

        private static void ApplyLoop(AnimationClip clip, bool loop)
        {
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
        }

        private static BlendTree Build2DTree(AnimatorController controller, string name, string paramX, string paramY,
            (string State, float X, float Y)[] entries, Dictionary<string, AnimationClip> clips)
        {
            BlendTree tree;
            controller.CreateBlendTreeInController(name, out tree, 0);
            tree.blendType = BlendTreeType.FreeformDirectional2D;
            tree.blendParameter = paramX;
            tree.blendParameterY = paramY;
            tree.useAutomaticThresholds = false;

            var children = new List<ChildMotion>();
            foreach (var e in entries)
            {
                if (!clips.TryGetValue(e.State, out AnimationClip clip)) continue;
                children.Add(new ChildMotion
                {
                    motion = clip,
                    position = new Vector2(e.X, e.Y),
                    threshold = 0f,
                    timeScale = 1f,
                });
            }
            tree.children = children.ToArray();
            return tree;
        }

        private static BlendTree BuildUnarmedTree(AnimatorController controller, Dictionary<string, AnimationClip> clips)
        {
            BlendTree tree;
            controller.CreateBlendTreeInController("Unarmed Locomotion", out tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;

            var children = new List<ChildMotion>();
            foreach (var e in UnarmedPositions)
            {
                if (!clips.TryGetValue(e.State, out AnimationClip clip)) continue;
                children.Add(new ChildMotion
                {
                    motion = clip,
                    threshold = e.Threshold,
                    timeScale = 1f,
                });
            }
            tree.children = children.ToArray();
            return tree;
        }

        private static AnimatorState FindState(AnimatorStateMachine sm, BlendTree tree)
        {
            foreach (var st in sm.states)
            {
                if (st.state != null && st.state.motion == tree) return st.state;
            }
            return null;
        }

        private static void AddTransition(AnimatorState from, AnimatorState to, float duration,
            params (string Param, bool Value)[] conditions)
        {
            if (from == null || to == null) return;
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = false;
            tr.hasFixedDuration = true;
            tr.duration = duration;
            tr.exitTime = 0f;
            foreach (var c in conditions)
            {
                tr.AddCondition(c.Value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, c.Param);
            }
        }

        private static void AddAnyState(AnimatorStateMachine sm, AnimatorState to, float duration,
            bool canSelf, params (string Param, bool Value)[] conditions)
        {
            if (to == null) return;
            AnimatorStateTransition tr = sm.AddAnyStateTransition(to);
            tr.hasExitTime = false;
            tr.hasFixedDuration = true;
            tr.duration = duration;
            tr.exitTime = 0f;
            tr.canTransitionToSelf = canSelf;
            foreach (var c in conditions)
            {
                tr.AddCondition(c.Value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, c.Param);
            }
        }
    }
}
