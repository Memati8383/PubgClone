using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Walks the local character through every locomotion state and records what the Animator
    /// actually plays: clip name, normalized time advance, a bone moving, and a screenshot.
    /// </summary>
    public class AnimTestDriver : MonoBehaviour
    {
        public const string FlagKey = "PubgClone.AnimTest";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (PlayerPrefs.GetInt(FlagKey, 0) != 1) return;
            PlayerPrefs.SetInt(FlagKey, 0);
            PlayerPrefs.Save();
            var go = new GameObject("AnimTestDriver");
            DontDestroyOnLoad(go);
            go.AddComponent<AnimTestDriver>();
        }

        private readonly StringBuilder _log = new StringBuilder();
        private Animator _anim;
        private PlayerMotor _motor;
        private PlayerNet _net;
        private Transform _bone;

        private IEnumerator Start()
        {
            Directory.CreateDirectory("Logs/anim");
            yield return new WaitForSeconds(1.2f);

            var boot = NetBootstrap.Instance;
            if (boot != null) boot.HostOffline(TeamMode.Solo);

            float t = 0f;
            while (t < 12f && (MatchDirector.Instance == null || !MatchDirector.Instance.MatchLive.Value)) { t += Time.deltaTime; yield return null; }

            var d = MatchDirector.Instance;
            if (d == null || d.LocalPlayer == null) { _log.AppendLine("FAIL no local player"); Finish(); yield break; }
            _net = d.LocalPlayer;
            _motor = _net.Motor;

            // Land: auto-drop already happens, wait until ground
            t = 0f;
            while (t < 150f && _net.Deploy.Value != PlayerFlight.ModeGround) { t += Time.deltaTime; yield return null; }

            _anim = _net.GetComponentInChildren<Animator>();
            if (_anim == null) { _log.AppendLine("FAIL animator missing"); Finish(); yield break; }
            foreach (var tr in _anim.GetComponentsInChildren<Transform>())
            {
                var n = tr.name.ToLowerInvariant();
                if (n.Contains("foot") || n.Contains("hand")) { _bone = tr; break; }
            }
            _log.AppendLine("ANIM avatar=" + (_anim.avatar != null ? _anim.avatar.name + " human=" + _anim.avatar.isHuman + " valid=" + _anim.avatar.isValid : "NULL")
                + " controller=" + (_anim.runtimeAnimatorController != null ? _anim.runtimeAnimatorController.name : "NULL")
                + " bone=" + (_bone != null ? _bone.name : "none"));

            // World loot pickup through the real interact path
            var loots = FindObjectsByType<LootPickup>(FindObjectsSortMode.None);
            _log.AppendLine("LOOT count=" + loots.Length);
            if (loots.Length > 0)
            {
                var target = loots[0];
                Vector3 p = target.transform.position;
                p.y = IslandGenerator.Instance != null ? IslandGenerator.Instance.SampleHeight(p.x, p.z) + 0.2f : p.y + 0.2f;
                _motor.Teleport(p, 0f);
                yield return new WaitForSeconds(0.4f);
                var pi = _net.GetComponent<PlayerInteractor>();
                var hits = Physics.OverlapSphere(_net.transform.position + Vector3.up * 0.6f, 2.4f, GameInfo.MaskLoot, QueryTriggerInteraction.Collide);
                _log.AppendLine("LOOT interactor=" + (pi != null) + " hits=" + hits.Length + " ydist=" + (p.y - target.transform.position.y).ToString("0.00"));
                int beforeW0 = _net.Inventory.Weapon0.Value;
                int beforeAmmo = _net.Inventory.Ammo762.Value + _net.Inventory.Ammo9.Value;
                int beforeBand = _net.Inventory.Bandages.Value;
                var tapCam = Camera.main;
                Vector2 tapPos = tapCam != null ? (Vector2)tapCam.WorldToScreenPoint(target.transform.position + Vector3.up * 0.3f) : Vector2.zero;
                WorldTap.Handle(tapPos, tapCam);
                _log.AppendLine("LOOT tapScreen=" + tapPos.ToString("0"));
                yield return new WaitForSeconds(0.5f);
                _log.AppendLine("LOOT after press: w0 " + beforeW0 + "->" + _net.Inventory.Weapon0.Value
                    + " ammo " + beforeAmmo + "->" + (_net.Inventory.Ammo762.Value + _net.Inventory.Ammo9.Value)
                    + " bandaid " + beforeBand + "->" + _net.Inventory.Bandages.Value
                    + " item=" + target.ItemId + " label=" + target.Label + " destroyed=" + (target == null));
            }

            // Move to the flat staging island so movement states cannot be blocked by buildings.
            if (IslandGenerator.Instance != null && IslandGenerator.Instance.StagingPoints.Count > 0)
            {
                _motor.Teleport(new Vector3(0f, 4.35f, -430f), 0f);
                yield return new WaitForSeconds(0.3f);
            }

            if (_net.Inventory != null && _net.Inventory.ActiveWeaponId == ItemIds.None)
            {
                _net.Inventory.ApplyItemServer(ItemIds.Ar47, 1);
                _net.Inventory.ApplyItemServer(ItemIds.Ammo762, 60);
                yield return new WaitForSeconds(0.2f);
            }

            yield return State("idle", "Armed Locomotion", 0f, false, false, false);
            yield return State("run", "Armed Locomotion", 1f, false, false, false);
            yield return State("sprint", "Armed Locomotion", 1f, false, true, false);
            yield return State("ads_idle", "Armed Locomotion", 0f, true, false, false);
            yield return State("crouch_idle", "Crouch Locomotion", 0f, false, false, true);
            yield return State("crouch_walk", "Crouch Locomotion", 1f, false, false, true);

            InputHub.SetStick(Vector2.zero); InputHub.SetHeld(1, false); InputHub.SetHeld(2, false); InputHub.SetHeld(3, false);
            yield return new WaitForSeconds(0.25f);
            InputHub.Press(8);                     // prone on
            yield return new WaitForSeconds(0.25f);
            yield return State("prone_idle", "Crouch Locomotion", 0f, false, false, false);
            yield return State("prone_walk", "Crouch Locomotion", 1f, false, false, false);
            InputHub.SetStick(Vector2.zero);
            yield return new WaitForSeconds(0.2f);
            InputHub.Press(8);                     // prone off
            yield return new WaitForSeconds(0.4f);
            yield return State("idle_again", "Armed Locomotion", 0f, false, false, false);

            // Facing check: strafe/backward should rotate the body toward travel.
            InputHub.SetStick(new Vector2(0f, -1f));
            yield return new WaitForSeconds(0.3f);
            _log.AppendLine("FACE mid: move=" + InputHub.Move.ToString() + " bodyYaw=" + _net.transform.eulerAngles.y.ToString("0") + " motorYaw=" + _motor.Yaw.ToString("0"));
            yield return new WaitForSeconds(0.5f);
            _log.AppendLine("FACE back: move=" + InputHub.Move.ToString() + " bodyYaw=" + _net.transform.eulerAngles.y.ToString("0") + " motorYaw=" + _motor.Yaw.ToString("0"));
            InputHub.SetStick(new Vector2(1f, 0f));
            yield return new WaitForSeconds(0.8f);
            _log.AppendLine("FACE strafe: bodyYaw=" + _net.transform.eulerAngles.y.ToString("0") + " motorYaw=" + _motor.Yaw.ToString("0"));
            InputHub.SetStick(Vector2.zero);

            // Death: authoritative damage on the host path
            yield return new WaitForSeconds(0.2f);
            _net.ApplyDamageServer(new DamageInfo(9999f, 999999, HitZone.Torso, _net.transform.position, Vector3.forward, ItemIds.Bolt98));
            yield return new WaitForSeconds(1.5f);
            Record("death", "Death");
            yield return new WaitForSeconds(0.5f);

            Finish();
        }

        private IEnumerator State(string label, string expectedState, float move, bool adsHeld, bool sprint, bool crouch)
        {
            InputHub.SetStick(new Vector2(0f, move));
            InputHub.SetHeld(1, adsHeld);
            InputHub.SetHeld(2, sprint);
            InputHub.SetHeld(3, crouch);
            _motor.IsAds = adsHeld;
            yield return new WaitForSeconds(0.7f);
            _motor.IsAds = adsHeld;   // Poll() may reset it through the camera
            Record(label, expectedState);
        }

        private void Record(string label, string expectedState)
        {
            var si = _anim.GetCurrentAnimatorStateInfo(0);
            bool match = si.IsName(expectedState);
            float t0 = si.normalizedTime;
            Vector3 b0 = _bone != null ? _bone.position : Vector3.zero;
            var clipInfo = _anim.GetCurrentAnimatorClipInfo(0);
            string clip = clipInfo.Length > 0 && clipInfo[0].clip != null ? clipInfo[0].clip.name : "none";
            float len = clipInfo.Length > 0 && clipInfo[0].clip != null ? clipInfo[0].clip.length : 0f;
            bool human = clipInfo.Length > 0 && clipInfo[0].clip != null && clipInfo[0].clip.isHumanMotion;
            _log.AppendLine(label + " | expect=" + expectedState + " match=" + match
                + " prone=" + _motor.IsProne + " crouch=" + _motor.IsCrouching + " moving=" + _motor.IsMoving
                + " | clip=" + clip + " len=" + len.ToString("0.00") + "s human=" + human
                + " t=" + t0.ToString("0.00") + " speed=" + _anim.speed.ToString("0.0")
                + " pos=" + _net.transform.position.ToString("0.0"));
            StartCoroutine(ShotAndSample(label, b0));
        }

        private IEnumerator ShotAndSample(string label, Vector3 b0)
        {
            string path = Path.Combine(Application.dataPath, "..", "Logs", "anim", "anim_" + label + ".png");
            var cam = Camera.main;
            if (cam != null)
            {
                var rt = new RenderTexture(640, 360, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Destroy(tex);
                Destroy(rt);
            }
            yield return new WaitForEndOfFrame();
            yield return new WaitForSeconds(0.25f);
            float t1 = _anim.GetCurrentAnimatorStateInfo(0).normalizedTime;
            float delta = _bone != null ? Vector3.Distance(b0, _bone.position) : 0f;
            _log.AppendLine(label + " | t+0.25=" + t1.ToString("0.00") + " boneDelta=" + delta.ToString("0.000"));
        }

        private void Finish()
        {
            File.WriteAllText("Logs/animtest.txt", _log.ToString());
            Debug.Log("[AnimTest]\n" + _log);
        }
    }
}
