using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PubgClone.EditorTools
{
    /// <summary>
    /// Builds the Ch15 humanoid controller around locomotion blend trees.
    /// Locomotion: Armed / Armed Aim / Crouch / Crouch Aim / Pistol / Pistol Aim / Unarmed.
    /// Overrides: Jump up/loop/down, turn-left/right, crouch turns, four death variants.
    /// All clips used by the graph are lifted into looping .anim assets so nothing holds
    /// on the last frame. Pistol clips come from anim_pistol_pack, the rest from the old
    /// discrete CharacterCh15.controller. Old controller stays on disk as reference.
    /// </summary>
    public static class BlendTreeWiring
    {
        private const string OldCtrlPath = "Assets/Prefabs/Art/CharacterCh15.controller";
        private const string NewCtrlPath = "Assets/Prefabs/Art/CharacterCh15Blend.controller";
        private const string PrefabPath = "Assets/Prefabs/Art/CharacterCh15.prefab";
        private const string ClipDir = "Assets/Prefabs/Art/BlendClips";
        private const string PistolDir = "Assets/Art/Characters/anim_pistol_pack";
        private const string ActionClipDir = "Assets/Prefabs/Art/ActionClips";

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

        private static readonly (string State, float X, float Y)[] ArmedAimPositions =
        {
            ("idle aiming", 0f, 0f),
            ("walk forward", 0f, 0.5f), ("walk backward", 0f, -0.5f),
            ("walk left", -0.5f, 0f), ("walk right", 0.5f, 0f),
            ("run forward", 0f, 1f), ("run backward", 0f, -1f),
            ("run left", -1f, 0f), ("run right", 1f, 0f),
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

        private static readonly (string State, float X, float Y)[] CrouchAimPositions =
        {
            ("idle crouching aiming", 0f, 0f),
            ("walk crouching forward", 0f, 0.5f),
            ("walk crouching backward", 0f, -0.5f),
            ("walk crouching left", -0.5f, 0f),
            ("walk crouching right", 0.5f, 0f),
        };

        private static readonly (string State, float X, float Y)[] PistolPositions =
        {
            ("pistol idle", 0f, 0f),
            ("pistol walk", 0f, 0.5f), ("pistol walk backward", 0f, -0.5f),
            ("pistol walk arc", 0.5f, 0.5f), ("pistol walk backward arc", 0.5f, -0.5f),
            ("pistol run", 0f, 1f), ("pistol run backward", 0f, -1f),
            ("pistol run arc", 1f, 0.5f), ("pistol run backward arc", 1f, -0.5f),
            ("pistol strafe", 1f, 0f), ("pistol strafe (2)", -1f, 0f),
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

            var source = new Dictionary<string, AnimationClip>();
            foreach (var st in oldController.layers[0].stateMachine.states)
            {
                if (st.state != null && st.state.motion is AnimationClip clip && !source.ContainsKey(st.state.name))
                {
                    source[st.state.name] = clip;
                }
            }
            Debug.Log("[Blend] kaynak klip: " + source.Count);

            if (!AssetDatabase.IsValidFolder(ClipDir))
            {
                AssetDatabase.CreateFolder("Assets/Prefabs/Art", "BlendClips");
            }

            // Every clip the graph needs, armed/unarmed from the old controller, pistol from its pack.
            var names = ArmedPositions.Select(p => p.State)
                .Concat(ArmedAimPositions.Select(p => p.State))
                .Concat(CrouchPositions.Select(p => p.State))
                .Concat(CrouchAimPositions.Select(p => p.State))
                .Concat(UnarmedPositions.Select(p => p.State))
                .Concat(PistolPositions.Select(p => p.State))
                .Concat(new[]
                {
                    "jump up", "jump loop", "jump down",
                    "turn 90 left", "turn 90 right",
                    "crouching turn 90 left", "crouching turn 90 right",
                    "death from front", "death from right", "death from the back",
                    "death crouching headshot front", "death from front headshot", "death from back headshot",
                })
                .Distinct();

            var looping = new Dictionary<string, AnimationClip>();
            foreach (string name in names)
            {
                AnimationClip original = null;
                if (!source.TryGetValue(name, out original)) original = LoadPistolClip(name);
                if (original == null)
                {
                    Debug.LogWarning("[Blend] klip bulunamadi: " + name);
                    continue;
                }
                looping[name] = EnsureLoopingClip(name, original);
            }

            AssetDatabase.DeleteAsset(NewCtrlPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(NewCtrlPath);
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("WeaponType", AnimatorControllerParameterType.Int);
            controller.AddParameter("Crouching", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Aiming", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("DeathType", AnimatorControllerParameterType.Int);
            controller.AddParameter("JumpStart", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Land", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("TurnLeft", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("TurnRight", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Prone", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Reloading", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Firing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("GoProne", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("LeaveProne", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("ThrowGrenade", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("HitShort", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("HitMedium", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("HitHeavy", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("HitWalking", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("HitProne", AnimatorControllerParameterType.Trigger);

            var layer0 = controller.layers[0];
            layer0.name = "Locomotion";
            layer0.iKPass = true;   // left-hand weapon IK
            controller.layers = new[] { layer0 };

            var sm = controller.layers[0].stateMachine;
            sm.name = "Locomotion";

            AnimatorState armed = StateOf(sm, Blend2D(controller, "Armed Locomotion", ArmedPositions, looping));
            AnimatorState armedAim = StateOf(sm, Blend2D(controller, "Armed Aim", ArmedAimPositions, looping));
            AnimatorState crouch = StateOf(sm, Blend2D(controller, "Crouch Locomotion", CrouchPositions, looping));
            AnimatorState crouchAim = StateOf(sm, Blend2D(controller, "Crouch Aim", CrouchAimPositions, looping));
            AnimatorState unarmed = StateOf(sm, Blend1D(controller, "Unarmed Locomotion", "Speed", UnarmedPositions, looping));
            AnimatorState pistol = StateOf(sm, Blend2D(controller, "Pistol Locomotion", PistolPositions, looping));
            AnimatorState pistolAim = sm.AddState("Pistol Aim");
            if (looping.TryGetValue("pistol idle", out AnimationClip pistolIdle)) pistolAim.motion = pistolIdle;

            AnimatorState jumpUp = Static(sm, "Jump Up", looping, "jump up");
            AnimatorState jumpLoop = Static(sm, "Jump Loop", looping, "jump loop");
            AnimatorState jumpDown = Static(sm, "Jump Down", looping, "jump down");

            AnimatorState turnLeft = Static(sm, "Turn Left", looping, "turn 90 left");
            AnimatorState turnRight = Static(sm, "Turn Right", looping, "turn 90 right");
            AnimatorState crouchTurnLeft = Static(sm, "Crouch Turn Left", looping, "crouching turn 90 left");
            AnimatorState crouchTurnRight = Static(sm, "Crouch Turn Right", looping, "crouching turn 90 right");

            AnimatorState deathFront = Static(sm, "Death Front", looping, "death from front");
            AnimatorState deathRight = Static(sm, "Death Right", looping, "death from right");
            AnimatorState deathBack = Static(sm, "Death Back", looping, "death from the back");
            AnimatorState deathCrouch = Static(sm, "Death Crouching", looping, "death crouching headshot front");
            AnimatorState deathFrontHead = Static(sm, "Death Front Headshot", looping, "death from front headshot");
            AnimatorState deathBackHead = Static(sm, "Death Back Headshot", looping, "death from back headshot");

            // Downloaded Mixamo action set, already lifted to humanoid .anim clips.
            var actions = LoadActionClips();
            AnimatorState crouchToProne = StaticClip(sm, "Crouch To Prone", actions, "crouch to prone");
            AnimatorState proneIdle = StaticClip(sm, "Prone Idle", actions, "prone idle");
            AnimatorState proneToCrouch = StaticClip(sm, "Prone To Crouch", actions, "prone to crouch");
            AnimatorState proneReload = StaticClip(sm, "Prone Reload", actions, "prone reloading");
            AnimatorState proneFire = StaticClip(sm, "Prone Fire", actions, "prone firing");
            AnimatorState proneDeath = StaticClip(sm, "Death Prone", actions, "prone death");
            AnimatorState proneTurnLeft = StaticClip(sm, "Prone Turn Left", actions, "prone left turn");
            AnimatorState proneTurnRight = StaticClip(sm, "Prone Turn Right", actions, "prone right turn");
            AnimatorState throwState = StaticClip(sm, "Throw Grenade", actions, "throw grenade");
            AnimatorState hitShort = StaticClip(sm, "Hit Short", actions, "hit short");
            AnimatorState hitMedium = StaticClip(sm, "Hit Medium", actions, "hit medium");
            AnimatorState hitHeavy = StaticClip(sm, "Hit Heavy", actions, "hit heavy");
            AnimatorState hitWalking = StaticClip(sm, "Hit Walking", actions, "hit walking");
            AnimatorState hitProne = StaticClip(sm, "Hit Prone", actions, "hit prone");

            if (armed != null) sm.defaultState = armed;

            AnimatorState[] ground = { armed, armedAim, crouch, crouchAim, unarmed, pistol, pistolAim };
            AnimatorState[] deathStates = { deathFront, deathRight, deathBack, deathCrouch, deathFrontHead, deathBackHead, proneDeath };

            // ---- Locomotion graph ------------------------------------------------------
            AddTransition(armed, unarmed, 0.18f, Eq("WeaponType", 0), False("Crouching"), False("Dead"), False("Aiming"));
            AddTransition(armed, pistol, 0.18f, Eq("WeaponType", 2), False("Crouching"), False("Dead"), False("Aiming"));
            AddTransition(armed, crouch, 0.18f, True("Crouching"), False("Dead"));
            AddTransition(armed, armedAim, 0.15f, True("Aiming"), False("Crouching"), False("Dead"));

            AddTransition(armedAim, armed, 0.15f, False("Aiming"), False("Dead"));
            AddTransition(armedAim, unarmed, 0.18f, Eq("WeaponType", 0), False("Crouching"), False("Dead"), False("Aiming"));
            AddTransition(armedAim, pistol, 0.18f, Eq("WeaponType", 2), False("Crouching"), False("Dead"), False("Aiming"));
            AddTransition(armedAim, crouch, 0.18f, True("Crouching"), False("Dead"));

            AddTransition(crouch, crouchAim, 0.15f, True("Aiming"), False("Dead"));
            AddTransition(crouch, unarmed, 0.18f, False("Crouching"), Eq("WeaponType", 0), False("Dead"));
            AddTransition(crouch, armed, 0.18f, False("Crouching"), Eq("WeaponType", 1), False("Dead"));
            AddTransition(crouch, pistol, 0.18f, False("Crouching"), Eq("WeaponType", 2), False("Dead"));

            AddTransition(crouchAim, crouch, 0.15f, False("Aiming"), False("Dead"));
            AddTransition(crouchAim, unarmed, 0.18f, False("Crouching"), Eq("WeaponType", 0), False("Dead"));
            AddTransition(crouchAim, armed, 0.18f, False("Crouching"), Eq("WeaponType", 1), False("Dead"));
            AddTransition(crouchAim, pistol, 0.18f, False("Crouching"), Eq("WeaponType", 2), False("Dead"));

            AddTransition(unarmed, armed, 0.18f, Eq("WeaponType", 1), False("Crouching"), False("Dead"));
            AddTransition(unarmed, pistol, 0.18f, Eq("WeaponType", 2), False("Crouching"), False("Dead"));
            AddTransition(unarmed, crouch, 0.18f, True("Crouching"), False("Dead"));

            AddTransition(pistol, pistolAim, 0.15f, True("Aiming"), False("Crouching"), False("Dead"));
            AddTransition(pistol, armed, 0.18f, Eq("WeaponType", 1), False("Crouching"), False("Dead"), False("Aiming"));
            AddTransition(pistol, unarmed, 0.18f, Eq("WeaponType", 0), False("Crouching"), False("Dead"), False("Aiming"));
            AddTransition(pistol, crouch, 0.18f, True("Crouching"), False("Dead"));

            AddTransition(pistolAim, pistol, 0.15f, False("Aiming"), False("Dead"));
            AddTransition(pistolAim, armed, 0.18f, Eq("WeaponType", 1), False("Crouching"), False("Dead"), False("Aiming"));
            AddTransition(pistolAim, unarmed, 0.18f, Eq("WeaponType", 0), False("Crouching"), False("Dead"), False("Aiming"));
            AddTransition(pistolAim, crouch, 0.18f, True("Crouching"), False("Dead"));

            // ---- Triggers: jump / turn / death -----------------------------------------
            AddAnyTrigger(sm, jumpUp, "JumpStart", 0.08f, False("Dead"));
            AddAnyTrigger(sm, jumpDown, "Land", 0.06f, False("Dead"));

            AddAnyTrigger(sm, turnLeft, "TurnLeft", 0.08f, False("Crouching"), False("Prone"), False("Dead"));
            AddAnyTrigger(sm, turnRight, "TurnRight", 0.08f, False("Crouching"), False("Prone"), False("Dead"));
            AddAnyTrigger(sm, crouchTurnLeft, "TurnLeft", 0.08f, True("Crouching"), False("Prone"), False("Dead"));
            AddAnyTrigger(sm, crouchTurnRight, "TurnRight", 0.08f, True("Crouching"), False("Prone"), False("Dead"));
            AddAnyTrigger(sm, proneTurnLeft, "TurnLeft", 0.08f, True("Prone"), False("Dead"));
            AddAnyTrigger(sm, proneTurnRight, "TurnRight", 0.08f, True("Prone"), False("Dead"));

            // ---- Downloaded actions: prone chain, throw, hit reactions --------------------
            AddAnyTrigger(sm, crouchToProne, "GoProne", 0.08f, False("Dead"));
            AddAnyTrigger(sm, proneToCrouch, "LeaveProne", 0.08f, False("Dead"));
            AddAnyTrigger(sm, throwState, "ThrowGrenade", 0.08f, False("Dead"));
            AddAnyTrigger(sm, hitShort, "HitShort", 0.05f, False("Dead"));
            AddAnyTrigger(sm, hitMedium, "HitMedium", 0.05f, False("Dead"));
            AddAnyTrigger(sm, hitHeavy, "HitHeavy", 0.05f, False("Dead"));
            AddAnyTrigger(sm, hitWalking, "HitWalking", 0.05f, False("Dead"));
            AddAnyTrigger(sm, hitProne, "HitProne", 0.05f, True("Prone"), False("Dead"));

            AddExit(crouchToProne, proneIdle, 0.80f, 0.12f);
            AddExitToGround(proneToCrouch, sm, 0.80f);
            AddTransition(proneIdle, proneReload, 0.15f, True("Reloading"));
            AddTransition(proneReload, proneIdle, 0.15f, False("Reloading"));
            AddTransition(proneIdle, proneFire, 0.12f, True("Firing"));
            AddTransition(proneFire, proneIdle, 0.12f, False("Firing"));
            AddExit(proneTurnLeft, proneIdle, 0.85f, 0.12f);
            AddExit(proneTurnRight, proneIdle, 0.85f, 0.12f);
            AddExitToGroundOrProne(throwState, sm, proneIdle, 0.85f);
            AddExitToGroundOrProne(hitShort, sm, proneIdle, 0.75f);
            AddExitToGroundOrProne(hitMedium, sm, proneIdle, 0.80f);
            AddExitToGroundOrProne(hitHeavy, sm, proneIdle, 0.80f);
            AddExitToGroundOrProne(hitWalking, sm, proneIdle, 0.80f);
            AddExit(hitProne, proneIdle, 0.80f, 0.12f);

            // Prone idle falls back to the ground set if the prone flag drops without a trigger.
            AddTransition(proneIdle, armed, 0.15f, False("Prone"), Eq("WeaponType", 1), False("Crouching"));
            AddTransition(proneIdle, pistol, 0.15f, False("Prone"), Eq("WeaponType", 2), False("Crouching"));
            AddTransition(proneIdle, unarmed, 0.15f, False("Prone"), Eq("WeaponType", 0), False("Crouching"));
            AddTransition(proneIdle, crouch, 0.15f, False("Prone"), True("Crouching"));

            // Death variants: AnyState with Dead + DeathType.
            for (int i = 0; i < deathStates.Length; i++)
            {
                AddAny(sm, deathStates[i], 0.1f, True("Dead"), Eq("DeathType", i));
            }

            // ---- Jump chain ------------------------------------------------------------
            AddExit(jumpUp, jumpLoop, 0.7f, 0.06f);
            AddExitToGround(jumpDown, sm, 0.75f);
            AddExitToGround(turnLeft, sm, 0.85f);
            AddExitToGround(turnRight, sm, 0.85f);
            AddTransition(crouchTurnLeft, crouch, 0.85f, hasExitTime: true, True("Crouching"));
            AddTransition(crouchTurnRight, crouch, 0.85f, hasExitTime: true, True("Crouching"));

            // ---- Death exits (revive) --------------------------------------------------
            for (int i = 0; i < deathStates.Length; i++)
            {
                AnimatorState d = deathStates[i];
                AddTransition(d, armed, 0.25f, False("Dead"), Eq("WeaponType", 1), False("Crouching"));
                AddTransition(d, pistol, 0.25f, False("Dead"), Eq("WeaponType", 2), False("Crouching"));
                AddTransition(d, unarmed, 0.25f, False("Dead"), Eq("WeaponType", 0), False("Crouching"));
                AddTransition(d, crouch, 0.25f, False("Dead"), True("Crouching"));
                AddTransition(d, proneIdle, 0.25f, False("Dead"), True("Prone"));
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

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

        private static Dictionary<string, AnimationClip> LoadActionClips()
        {
            var map = new Dictionary<string, AnimationClip>();
            string[] slugs =
            {
                "throw grenade", "hit short", "hit medium", "hit heavy", "hit walking", "hit prone",
                "prone idle", "crouch to prone", "prone to crouch", "prone reloading", "prone firing",
                "prone death", "prone left turn", "prone right turn",
            };
            foreach (string slug in slugs)
            {
                string path = ActionClipDir + "/Anim_" + slug.Replace(" ", "_") + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip != null) map[slug] = clip;
                else Debug.LogWarning("[Blend] aksiyon klip yok: " + path);
            }
            return map;
        }

        private static AnimatorState StaticClip(AnimatorStateMachine sm, string stateName,
            Dictionary<string, AnimationClip> clips, string slug)
        {
            AnimatorState st = sm.AddState(stateName);
            if (clips.TryGetValue(slug, out AnimationClip c)) st.motion = c;
            return st;
        }

        private static void AddExitToGroundOrProne(AnimatorState from, AnimatorStateMachine sm, AnimatorState proneIdle, float exitTime)
        {
            AddExitToGround(from, sm, exitTime);
            if (proneIdle != null)
                AddTransition(from, proneIdle, exitTime, true, True("Prone"));
        }

        private static bool IsLoop(string name)
        {
            return !(name.StartsWith("death") || name.StartsWith("jump up") || name.StartsWith("jump down")
                     || name.StartsWith("turn ") || name.StartsWith("crouching turn"));
        }

        private static AnimationClip LoadPistolClip(string name)
        {
            string path = PistolDir + "/" + name + ".fbx";
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (o is AnimationClip c && !c.name.StartsWith("__")) return c;
            }
            return null;
        }

        private static AnimationClip EnsureLoopingClip(string name, AnimationClip original)
        {
            bool loop = IsLoop(name);
            string safe = name.Replace(" ", "_").Replace("(", "").Replace(")", "");
            string assetPath = ClipDir + "/Anim_" + safe + ".anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
            if (existing != null)
            {
                existing.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
                existing.name = name;
                ApplyLoop(existing, loop);
                ApplyFootstepEvents(existing, name);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var copy = Object.Instantiate(original);
            copy.name = name;
            copy.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            ApplyLoop(copy, loop);
            ApplyFootstepEvents(copy, name);
            AssetDatabase.CreateAsset(copy, assetPath);
            EditorUtility.SetDirty(copy);
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        }

        /// <summary>Walk/run/sprint/strafe clips carry two footstep events at 22% and 72%.</summary>
        private static void ApplyFootstepEvents(AnimationClip clip, string name)
        {
            if (clip == null || clip.length < 0.15f) return;
            bool moving = name.Contains("walk") || name.Contains("run")
                || name.Contains("sprint") || name.Contains("strafe");
            if (!moving)
            {
                if (clip.events != null && clip.events.Length > 0) AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);
                return;
            }
            var events = new[]
            {
                new AnimationEvent { time = clip.length * 0.22f, functionName = "OnFootstepEvent" },
                new AnimationEvent { time = clip.length * 0.72f, functionName = "OnFootstepEvent" },
            };
            AnimationUtility.SetAnimationEvents(clip, events);
        }

        private static void ApplyLoop(AnimationClip clip, bool loop)
        {
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
        }

        private static BlendTree Blend2D(AnimatorController controller, string name,
            (string State, float X, float Y)[] entries, Dictionary<string, AnimationClip> clips)
        {
            BlendTree tree;
            controller.CreateBlendTreeInController(name, out tree, 0);
            tree.blendType = BlendTreeType.FreeformDirectional2D;
            tree.blendParameter = "MoveX";
            tree.blendParameterY = "MoveZ";
            tree.useAutomaticThresholds = false;

            var children = new List<ChildMotion>();
            foreach (var e in entries)
            {
                if (!clips.TryGetValue(e.State, out AnimationClip clip)) continue;
                children.Add(new ChildMotion { motion = clip, position = new Vector2(e.X, e.Y), threshold = 0f, timeScale = 1f });
            }
            tree.children = children.ToArray();
            return tree;
        }

        private static BlendTree Blend1D(AnimatorController controller, string name, string param,
            (string State, float Threshold)[] entries, Dictionary<string, AnimationClip> clips)
        {
            BlendTree tree;
            controller.CreateBlendTreeInController(name, out tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = param;
            tree.useAutomaticThresholds = false;
            var children = new List<ChildMotion>();
            foreach (var e in entries)
            {
                if (!clips.TryGetValue(e.State, out AnimationClip clip)) continue;
                children.Add(new ChildMotion { motion = clip, threshold = e.Threshold, timeScale = 1f });
            }
            tree.children = children.ToArray();
            return tree;
        }

        private static AnimatorState StateOf(AnimatorStateMachine sm, BlendTree tree)
        {
            foreach (var st in sm.states)
                if (st.state != null && st.state.motion == tree) return st.state;
            return null;
        }

        private static AnimatorState Static(AnimatorStateMachine sm, string stateName, Dictionary<string, AnimationClip> clips, string clipName)
        {
            AnimatorState st = sm.AddState(stateName);
            if (clips.TryGetValue(clipName, out AnimationClip c)) st.motion = c;
            return st;
        }

        private static void AddTransition(AnimatorState from, AnimatorState to, float duration,
            params (string Param, int Mode, int Value)[] conditions)
        {
            if (from == null || to == null) return;
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = false;
            tr.hasFixedDuration = true;
            tr.duration = duration;
            foreach (var c in conditions)
            {
                tr.AddCondition((AnimatorConditionMode)c.Mode, c.Value, c.Param);
            }
        }

        private static void AddTransition(AnimatorState from, AnimatorState to, float exitTime,
            bool hasExitTime, params (string Param, int Mode, int Value)[] conditions)
        {
            if (from == null || to == null) return;
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = hasExitTime;
            tr.hasFixedDuration = true;
            tr.exitTime = exitTime;
            tr.duration = 0.12f;
            foreach (var c in conditions)
            {
                tr.AddCondition((AnimatorConditionMode)c.Mode, c.Value, c.Param);
            }
        }

        private static void AddExit(AnimatorState from, AnimatorState to, float exitTime, float duration)
        {
            if (from == null || to == null) return;
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = true;
            tr.hasFixedDuration = true;
            tr.exitTime = exitTime;
            tr.duration = duration;
        }

        private static void AddAnyTransition(AnimatorStateMachine sm, AnimatorState to, float duration,
            params (string Param, int Mode, int Value)[] conditions)
        {
            if (to == null) return;
            AnimatorStateTransition tr = sm.AddAnyStateTransition(to);
            tr.hasExitTime = false;
            tr.hasFixedDuration = true;
            tr.duration = duration;
            tr.exitTime = 0f;
            tr.canTransitionToSelf = false;
            foreach (var c in conditions)
            {
                tr.AddCondition((AnimatorConditionMode)c.Mode, c.Value, c.Param);
            }
        }

        private static void AddAny(AnimatorStateMachine sm, AnimatorState to, float duration,
            params (string Param, int Mode, int Value)[] conditions)
        {
            AddAnyTransition(sm, to, duration, conditions);
        }

        private static void AddAnyTrigger(AnimatorStateMachine sm, AnimatorState to, string trigger, float duration,
            params (string Param, int Mode, int Value)[] conditions)
        {
            if (to == null) return;
            var all = new (string Param, int Mode, int Value)[conditions.Length + 1];
            all[0] = (trigger, (int)AnimatorConditionMode.If, 0);
            for (int i = 0; i < conditions.Length; i++) all[i + 1] = conditions[i];
            AddAnyTransition(sm, to, duration, all);
        }

        private static void AddExitToGround(AnimatorState from, AnimatorStateMachine sm, float exitTime)
        {
            if (from == null) return;
            AddTransition(from, ByName(sm, "Armed Locomotion"), exitTime, true, Eq("WeaponType", 1), False("Crouching"));
            AddTransition(from, ByName(sm, "Pistol Locomotion"), exitTime, true, Eq("WeaponType", 2), False("Crouching"));
            AddTransition(from, ByName(sm, "Unarmed Locomotion"), exitTime, true, Eq("WeaponType", 0), False("Crouching"));
            AddTransition(from, ByName(sm, "Crouch Locomotion"), exitTime, true, True("Crouching"));
        }

        private static AnimatorState ByName(AnimatorStateMachine sm, string name)
        {
            foreach (var st in sm.states)
                if (st.state != null && st.state.name == name) return st.state;
            return null;
        }

        private static (string Param, int Mode, int Value) True(string p) => (p, (int)AnimatorConditionMode.If, 0);
        private static (string Param, int Mode, int Value) False(string p) => (p, (int)AnimatorConditionMode.IfNot, 0);
        private static (string Param, int Mode, int Value) Eq(string p, int v) => (p, (int)AnimatorConditionMode.Equals, v);
    }
}
