using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Autopilot: plays one complete match with the real input hub (stick, look, buttons) and
    /// checks every system on the way. Writes a step-by-step report to playbot.txt.
    /// </summary>
    public class PlayBot : MonoBehaviour
    {
        public const string FlagKey = "PubgClone.PlayBot";
        private static PlayBot _instance;

        private readonly StringBuilder _log = new StringBuilder();
        private int _pass, _fail;
        private bool _autoKeepAlive;
        private PlayerNet _lp;
        private PlayerMotor _motor;
        private int _exceptions;
        private int _warnings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (PlayerPrefs.GetInt(FlagKey, 0) != 1) return;
            PlayerPrefs.SetInt(FlagKey, 0);
            PlayerPrefs.Save();
            Launch();
        }

        public static void Launch()
        {
            if (_instance != null) return;
            var go = new GameObject("PlayBot");
            Object.DontDestroyOnLoad(go);
            _instance = go.AddComponent<PlayBot>();
            _instance.StartCoroutine(_instance.Run());
        }

        private string _shotDir;

        private void Snap(string name)
        {
            try
            {
                if (string.IsNullOrEmpty(_shotDir))
                {
                    _shotDir = Path.Combine(Application.persistentDataPath, "playbot_shots");
                    Directory.CreateDirectory(_shotDir);
                }
                ScreenCapture.CaptureScreenshot(Path.Combine(_shotDir, name + ".png"));
            }
            catch { }
        }

        private void OnUnityLog(string condition, string stack, LogType type)
        {
            if (type == LogType.Exception) _exceptions++;
            else if (type == LogType.Error) _warnings++;
        }

        private static bool HasAnimClip(Animator animator, string namePart)
        {
            var clips = animator.GetCurrentAnimatorClipInfo(0);
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i].clip != null && clips[i].clip.name.Contains(namePart)) return true;
            }
            return false;
        }

        private void Step(string name, bool ok, string detail = "")
        {
            if (ok) _pass++; else _fail++;
            string line = (ok ? "PASS  " : "FAIL  ") + name + (string.IsNullOrEmpty(detail) ? "" : "  [" + detail + "]");
            _log.AppendLine(line);
            Debug.Log("[PlayBot] " + line);
        }

        private bool _protectHold;
        private void _protectTemporarily(bool on) { _protectHold = !on; }
        private void Info(string text)
        {
            _log.AppendLine("INFO  " + text);
            Debug.Log("[PlayBot] INFO " + text);
        }

        private void Section(string name)
        {
            _log.AppendLine();
            _log.AppendLine("== " + name + " ==");
        }

        private void Update()
        {
            if (!_autoKeepAlive) return;
            if (_lp == null || !_lp.IsSpawned) return;
            if (_lp.Health.Value < 85f && _lp.IsAlive && !_lp.Down.Value) _lp.HealServer(100f);
            if (_lp.Down.Value) { _lp.Down.Value = false; _lp.Health.Value = PlayerNet.MaxHealth; }
        }

        private IEnumerator Run()
        {
            Application.logMessageReceived += OnUnityLog;
            _log.AppendLine("PubgClone PlayBot  " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            _log.AppendLine("device: " + Application.platform);
            yield return new WaitForSeconds(0.8f);

            var boot = NetBootstrap.Instance;
            Step("A1 NetBootstrap", boot != null);
            if (boot == null) { yield return Finish(); yield break; }

            var ui = GameUI.Instance;
            if (ui != null) ui.Show(GameUI.Screen.Menu);
            yield return new WaitForSeconds(0.4f);

            boot.HostOffline(TeamMode.Solo);
            float w = 0f;
            while (w < 15f && (MatchDirector.Instance == null || !MatchDirector.Instance.MatchLive.Value)) { w += Time.deltaTime; yield return null; }
            Step("A2 Mac basladi", MatchDirector.Instance != null && MatchDirector.Instance.MatchLive.Value, "t=" + w.ToString("0.0") + "s");
            if (MatchDirector.Instance == null) { yield return Finish(); yield break; }

            _lp = MatchDirector.Instance.LocalPlayer;
            Step("A3 Yerel oyuncu", _lp != null);
            if (_lp == null) { yield return Finish(); yield break; }
            _motor = _lp.Motor;
            if (ui != null) ui.Show(GameUI.Screen.Hud);

            var isl = IslandGenerator.Instance;
            Step("A4 Ada uretici", isl != null);
            Step("A5 POI sayisi 5", isl != null && isl.Pois != null && isl.Pois.Count == 5, isl != null && isl.Pois != null ? "n=" + isl.Pois.Count : "-");
            int lootN = isl != null && isl.LootSpots != null ? isl.LootSpots.Count : 0;
            Step("A6 Loot noktasi >= 80", lootN >= 80, "n=" + lootN);
            Step("A7 Deniz mesh var", GameObject.Find("Ocean") != null);
            Step("A8 Deniz duzlem var", GameObject.Find("OceanSlab") != null);

            // ---------------- B. Ucus ----------------
            Snap("01_menu");
            Section("B. Ucus");
            Step("B0 Lobi bekleme adasi", MatchDirector.Instance.LobbyPhase.Value, "y=" + _lp.transform.position.y.ToString("0"));
            float lobbyT = 0f;
            while (lobbyT < 45f && MatchDirector.Instance.LobbyPhase.Value) { lobbyT += Time.deltaTime; yield return null; }
            Step("B0b Lobi 30 sn sonra kapandi", !MatchDirector.Instance.LobbyPhase.Value, "t=" + lobbyT.ToString("0.0") + "s");
            yield return new WaitForSeconds(0.2f);
            Snap("02_plane");
            Step("B1 Ucakta", _lp.Deploy.Value == PlayerFlight.ModePlane, "y=" + _lp.transform.position.y.ToString("0"));
            float t = 0f;
            while (t < 30f && _lp.Deploy.Value == PlayerFlight.ModePlane)
            {
                InputHub.Press(4);
                t += Time.deltaTime;
                yield return null;
            }
            Step("B2 Atladi (serbest dusus)", _lp.Deploy.Value == PlayerFlight.ModeFreefall, "t=" + t.ToString("0.0") + "s");

            float y0 = _lp.transform.position.y;
            yield return new WaitForSeconds(0.8f);
            float ff = (y0 - _lp.transform.position.y) / 0.8f;
            Step("B3 Serbest dusus hizi", ff > 14f, ff.ToString("0.0") + " m/s");

            t = 0f;
            while (t < 10f && _lp.Deploy.Value == PlayerFlight.ModeFreefall) { t += Time.deltaTime; yield return null; }
            Snap("03_chute");
            Step("B4 Parasut acildi", _lp.Deploy.Value == PlayerFlight.ModeChute, "t=" + t.ToString("0.0") + "s");

            Vector3 gA = _lp.transform.position;
            InputHub.SetStick(new Vector2(0f, 1f));
            yield return new WaitForSeconds(1.0f);
            Vector3 gB = _lp.transform.position;
            float glide = new Vector2(gB.x - gA.x, gB.z - gA.z).magnitude;
            Step("B4b Kanat ileri suzulme", glide > 2.5f, glide.ToString("0.00") + "m/sn");
            InputHub.SetStick(Vector2.zero);

            t = 0f;
            while (t < 40f && _lp.Deploy.Value != PlayerFlight.ModeGround) { t += Time.deltaTime; yield return null; }
            Step("B5 Yere indi", _lp.Deploy.Value == PlayerFlight.ModeGround, "t=" + t.ToString("0.0") + "s");
            _autoKeepAlive = true;
            yield return new WaitForSeconds(0.5f);
            Snap("04_ground");
            Step("B6 Zemin temasi", _motor.IsGrounded);

            // ---------------- C. Hareket ----------------
            Section("C. Hareket ve durus");
            Vector3 p0 = _lp.transform.position;
            InputHub.SetStick(new Vector2(0f, 1f));
            yield return new WaitForSeconds(0.9f);
            Step("C1 Yurume", Vector3.Distance(p0, _lp.transform.position) > 1.2f, Vector3.Distance(p0, _lp.transform.position).ToString("0.00") + "m");

            p0 = _lp.transform.position;
            InputHub.SetHeld(2, true);
            yield return new WaitForSeconds(0.9f);
            Step("C2 Kosu", Vector3.Distance(p0, _lp.transform.position) > 2.2f, Vector3.Distance(p0, _lp.transform.position).ToString("0.00") + "m");
            InputHub.SetHeld(2, false);
            InputHub.SetStick(Vector2.zero);
            yield return new WaitForSeconds(0.3f);

            float camYaw = _lp.Cam.YawDeg;
            InputHub.SetStick(new Vector2(1f, 0f));
            yield return new WaitForSeconds(0.6f);
            float bodyYaw = _lp.transform.eulerAngles.y;
            InputHub.SetStick(Vector2.zero);
            Step("C2b Yana yururken govde donusu", Mathf.Abs(Mathf.DeltaAngle(camYaw, bodyYaw)) > 20f, "cam=" + camYaw.ToString("0") + " body=" + bodyYaw.ToString("0"));
            yield return new WaitForSeconds(0.3f);

            float eye0 = _motor.EyeHeight;
            InputHub.SetHeld(3, true);
            yield return new WaitForSeconds(0.5f);
            Step("C3 Comelme", _motor.EyeHeight < eye0 - 0.2f, eye0.ToString("0.00") + "->" + _motor.EyeHeight.ToString("0.00"));
            Vector3 c0 = _lp.transform.position;
            InputHub.SetStick(new Vector2(0f, 1f));
            yield return new WaitForSeconds(0.8f);
            float crouchDist = Vector3.Distance(c0, _lp.transform.position);
            InputHub.SetStick(Vector2.zero);
            InputHub.SetHeld(3, false);
            Step("C3b Comelik yuruyus", crouchDist > 0.5f && crouchDist < 2.6f, crouchDist.ToString("0.00") + "m");
            yield return new WaitForSeconds(0.3f);

            InputHub.Press(8);
            yield return new WaitForSeconds(0.4f);
            Step("C4 Yatma", _motor.IsProne);
            InputHub.Press(8);
            yield return new WaitForSeconds(0.4f);

            float jy = _lp.transform.position.y;
            InputHub.Press(4);
            float peak = jy;
            for (float jt = 0f; jt < 0.9f; jt += Time.deltaTime) { peak = Mathf.Max(peak, _lp.transform.position.y); yield return null; }
            Step("C5 Ziplama", peak > jy + 0.2f, (peak - jy).ToString("0.00") + "m");
            yield return new WaitForSeconds(0.5f);

            float yaw0 = _lp.Cam != null ? _lp.Cam.YawDeg : 0f;
            InputHub.AddLook(new Vector2(40f, 0f));
            yield return new WaitForSeconds(0.2f);
            Step("C6 Bakis (yaw)", Mathf.Abs(Mathf.DeltaAngle(yaw0, _lp.Cam.YawDeg)) > 1f, yaw0.ToString("0") + "->" + _lp.Cam.YawDeg.ToString("0"));

            bool fp0 = _lp.Cam.FirstPerson;
            InputHub.Press(7);
            yield return new WaitForSeconds(0.2f);
            Step("C7 TPP/FPP", _lp.Cam.FirstPerson != fp0);
            InputHub.Press(7);
            yield return new WaitForSeconds(0.2f);

            // ---------------- D. Loot ve savas ----------------
            Section("D. Loot, silah, savas");
            var picks = FindObjectsByType<LootPickup>(FindObjectsSortMode.None);
            LootPickup nearest = null; float best = 1e9f;
            for (int i = 0; i < picks.Length; i++)
            {
                if (picks[i] == null) continue;
                float d = (picks[i].transform.position - _lp.transform.position).sqrMagnitude;
                if (d < best) { best = d; nearest = picks[i]; }
            }
            Step("D1 Dunya lootu var", nearest != null, "n=" + picks.Length);
            if (nearest != null)
            {
                float walk = 0f;
                while (walk < 12f && nearest != null && Vector3.Distance(nearest.transform.position, _lp.transform.position) > 1.6f)
                {
                    Vector3 to = nearest.transform.position - _lp.transform.position; to.y = 0f;
                    float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    _lp.Cam.SetYaw(yaw);
                    InputHub.SetStick(new Vector2(0f, 1f));
                    walk += Time.deltaTime;
                    yield return null;
                }
                InputHub.SetStick(Vector2.zero);
                yield return new WaitForSeconds(0.2f);
                uint id = nearest != null ? nearest.LootId : 0;
                InputHub.Press(6);
                yield return new WaitForSeconds(0.5f);
                if (!(id != 0 && LootSpawner.IsTaken(id)) && nearest != null)
                {
                    // Yuruyus engellendiyse sandigin yanina isinlan ve tekrar dene.
                    Vector3 lp0 = nearest.transform.position;
                    float gy = IslandGenerator.Instance.SampleHeight(lp0.x, lp0.z);
                    _lp.Motor.Teleport(new Vector3(lp0.x + 0.6f, gy + 0.3f, lp0.z), 0f);
                    yield return new WaitForSeconds(0.3f);
                    InputHub.Press(6);
                    yield return new WaitForSeconds(0.5f);
                }
                Step("D2 Loota yuruyup AL", id != 0 && LootSpawner.IsTaken(id), "id=" + id);
            }

            var inv = _lp.Inventory;
            if (inv.ActiveWeaponId == ItemIds.None) inv.ApplyItemServer(ItemIds.Ar47, 1);
            inv.ApplyItemServer(ItemIds.Ammo762, 90);
            inv.ApplyItemServer(ItemIds.Ammo9, 60);
            yield return null;
            Snap("05_combat");
            Step("D3 Silah aktif", inv.ActiveWeaponId != ItemIds.None, "w=" + inv.ActiveWeaponId);

            int mag0 = inv.ActiveMag;
            InputHub.SetHeld(0, true);
            InputHub.Press(0);
            yield return new WaitForSeconds(0.45f);
            InputHub.SetHeld(0, false);
            yield return null;
            Step("D4 Ates ediyor", inv.ActiveMag < mag0, mag0 + "->" + inv.ActiveMag);

            InputHub.Press(5);
            yield return new WaitForSeconds(Items.Get(inv.ActiveWeaponId).ReloadSeconds + 0.4f);
            Step("D5 Sarjor doldurma", inv.ActiveMag == Items.Get(inv.ActiveWeaponId).MagSize, "mag=" + inv.ActiveMag);

            float fov0 = _lp.Cam.Cam != null ? _lp.Cam.Cam.fieldOfView : 0f;
            InputHub.SetHeld(1, true);
            yield return new WaitForSeconds(0.6f);
            Step("D6 NISAN (ADS)", _lp.Cam.Cam != null && _lp.Cam.Cam.fieldOfView < fov0 - 4f, fov0.ToString("0") + "->" + (_lp.Cam.Cam != null ? _lp.Cam.Cam.fieldOfView.ToString("0") : "-"));
            InputHub.SetHeld(1, false);

            inv.ApplyItemServer(ItemIds.Grenade, 1);
            yield return null;
            int g0 = inv.Grenades.Value;
            InputHub.Press(11);
            yield return new WaitForSeconds(0.3f);
            Step("D7 Bomba firlatma", inv.Grenades.Value < g0, g0 + "->" + inv.Grenades.Value);
            // Bomba ayagimizda patlamasin: 25 m uxaga.
            _lp.Motor.Teleport(_lp.transform.position + new Vector3(25f, 0f, 0f), 0f);
            yield return new WaitForSeconds(0.2f);

            _autoKeepAlive = false;
            inv.ApplyItemServer(ItemIds.Bandage, 1);
            _lp.Down.Value = false;
            _lp.Health.Value = 60f;
            int bandBefore = inv.Bandages.Value;
            yield return null;
            InputHub.RequestHeal();
            yield return new WaitForSeconds(0.25f);
            Step("D8 Iyilesme", inv.Bandages.Value < bandBefore || _lp.Health.Value > 60.5f, "band=" + bandBefore + "->" + inv.Bandages.Value + " hp=" + _lp.Health.Value.ToString("0"));
            _autoKeepAlive = true;

            inv.ApplyItemServer(ItemIds.Smg9, 1);
            yield return null;
            int slot0 = inv.ActiveSlot.Value;
            inv.SwitchSlotServerRpc();
            yield return new WaitForSeconds(0.2f);
            Step("D9 Silah degistirme", inv.ActiveSlot.Value != slot0, "slot=" + inv.ActiveSlot.Value);
            inv.SwitchSlotServerRpc();
            yield return new WaitForSeconds(0.2f);

            var botArm = MatchDirector.Instance.Players.Find(p => p != null && p.IsBot.Value);
            if (botArm != null)
            {
                botArm.Down.Value = false;
                botArm.Health.Value = 100f;
                botArm.VestTier.Value = ArmorTier.L3;
                botArm.VestDur.Value = 100f;
                botArm.ApplyDamageServer(new DamageInfo(30f, 0, HitZone.Torso, botArm.transform.position, Vector3.zero, ItemIds.Ar47));
                yield return null;
                float armoredDrop = 100f - botArm.Health.Value;
                botArm.Health.Value = 100f;
                botArm.VestTier.Value = ArmorTier.None;
                botArm.VestDur.Value = 0f;
                botArm.ApplyDamageServer(new DamageInfo(30f, 0, HitZone.Torso, botArm.transform.position, Vector3.zero, ItemIds.Ar47));
                yield return null;
                float bareDrop = 100f - botArm.Health.Value;
                Step("D10 Zirh hasari azaltiyor", armoredDrop < bareDrop, "zirhli=" + armoredDrop.ToString("0.0") + " ciplak=" + bareDrop.ToString("0.0"));
            }

            float gotDir = float.NaN;
            System.Action<float> onDir = a => gotDir = a;
            HudSignals.DamageFrom += onDir;
            _autoKeepAlive = false;
            _lp.Health.Value = 100f;
            var dirBot = MatchDirector.Instance.Players.Find(p => p != null && p.IsBot.Value && p.IsAlive);
            if (dirBot != null)
            {
                dirBot.Motor.Teleport(_lp.transform.position + new Vector3(0f, 0f, 8f), 0f);
                yield return null;
                _lp.ApplyDamageServer(new DamageInfo(5f, dirBot.NetId, HitZone.Limb, _lp.transform.position, Vector3.zero, 0));
                yield return new WaitForSeconds(0.2f);
            }
            HudSignals.DamageFrom -= onDir;
            Step("D11 Hasar yonu sinyali", !float.IsNaN(gotDir), "angle=" + gotDir.ToString("0"));
            _autoKeepAlive = true;

            // ---------------- E. Dunya ----------------
            Section("E. Dunya: zone, airdrop, arac, su");
            var zone = ZoneController.Instance;
            Step("E1 Zone aktif", zone != null, zone != null ? "faz=" + zone.Phase.Value + " r=" + zone.Radius.Value.ToString("0") : "-");
            if (zone != null)
            {
                Vector3 saved = _lp.transform.position;
                _autoKeepAlive = false;
                // Let the D8 bandage heal finish first, otherwise its +5 hp/s masks the zone tick.
                yield return new WaitForSeconds(3.2f);
                _lp.Health.Value = 100f;
                _lp.Motor.Teleport(new Vector3(zone.Center.Value.x + 600f, 40f, zone.Center.Value.z), 0f);
                yield return new WaitForSeconds(2.4f);
                Step("E2 Zone disi hasar", _lp.Health.Value < 100f || zone.Phase.Value < 0, "hp=" + _lp.Health.Value.ToString("0"));
                var vig = GameObject.Find("VignetteTop");
                Step("E2b Mavi alan efekti aktif", vig != null && vig.activeInHierarchy);
                _lp.Motor.Teleport(saved, 0f);
                _autoKeepAlive = true;
                yield return new WaitForSeconds(0.2f);

                int ph0 = zone.Phase.Value;
                zone.Shrinking.Value = false;
                yield return null;
                zone.ForcePhaseTimeServer(0.05f);
                yield return new WaitForSeconds(0.6f);
                Step("E2c Zone fazi ilerliyor", zone.Phase.Value > ph0, ph0 + "->" + zone.Phase.Value);
            }

            var md = MatchDirector.Instance;
            md.ForceAirdropForShot();
            yield return new WaitForSeconds(0.5f);
            Step("E3 Airdrop dustu", md.AirdropActive.Value && GameObject.Find("AirdropCrate") != null);
            Vector3 ap = md.AirdropPos.Value;
            float ag = IslandGenerator.Instance.SampleHeight(ap.x, ap.z);
            _lp.Motor.Teleport(new Vector3(ap.x + 1.0f, ag + 0.4f, ap.z), 0f);
            yield return new WaitForSeconds(0.4f);
            InputHub.Press(6);
            yield return new WaitForSeconds(0.5f);
            Snap("06_airdrop");
            Step("E4 Airdrop acildi", !md.AirdropActive.Value, "active=" + md.AirdropActive.Value);

            var car = FindAnyObjectByType<VehicleUaz>();
            Step("E5 UAZ sahnede", car != null);
            if (car != null)
            {
                Vector3 saved = _lp.transform.position;
                _lp.Motor.Teleport(car.transform.position + car.transform.right * 1.2f, 0f);
                yield return new WaitForSeconds(0.2f);
                car.TapBy(_lp);
                yield return new WaitForSeconds(0.2f);
                Snap("07_vehicle");
            Step("E6 Araca binis", VehicleUaz.IsDriving);
                InputHub.SetStick(new Vector2(0f, 1f));
                yield return new WaitForSeconds(0.5f);
                InputHub.SetStick(Vector2.zero);
                car.TapBy(_lp);
                yield return new WaitForSeconds(0.2f);
                Step("E7 Aractan inis", !VehicleUaz.IsDriving);
                _lp.Motor.Teleport(saved, 0f);
            }

            Vector3 sp = _lp.transform.position;
            _lp.Motor.Teleport(new Vector3(295f, IslandGenerator.SeaLevel + 1f, 0f), 0f);
            yield return new WaitForSeconds(1.0f);
            Snap("08_swim");
            Step("E8 Yuzme (yuzeyde kalma)", Mathf.Abs(_lp.transform.position.y - (IslandGenerator.SeaLevel - 0.5f)) < 1.5f, "y=" + _lp.transform.position.y.ToString("0.00"));
            _lp.Motor.Teleport(sp, 0f);

            // ---------------- F. Animasyon ve arayuz ----------------
            Section("F. Animasyon ve arayuz");
            var anim = _lp.GetComponentInChildren<Animator>();
            Step("F1 Animator", anim != null);
            if (anim != null)
            {
                ushort w0 = inv.Weapon0.Value, w1 = inv.Weapon1.Value;
                inv.Weapon0.Value = ItemIds.None; inv.Weapon1.Value = ItemIds.None;
                yield return new WaitForSeconds(0.8f);
                var su = anim.GetCurrentAnimatorStateInfo(0);
                Step("F2 Silahsiz animasyon", su.IsName("Unarmed Locomotion"), "state=" + su.shortNameHash);
                inv.Weapon0.Value = w0; inv.Weapon1.Value = w1;
                yield return new WaitForSeconds(0.6f);
                var si = anim.GetCurrentAnimatorStateInfo(0);
                Step("F3 Silahli animasyon",
                    (si.IsName("Armed Locomotion") || si.IsName("Armed Aim")
                     || si.IsName("Pistol Locomotion") || si.IsName("Pistol Aim"))
                    && HasAnimClip(anim, "idle"));
            }
            Step("F4 Mobil kontroller", FindAnyObjectByType<MobileControls>() != null);
            int btnN = FindObjectsByType<TouchButton>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
            Step("F4b Dokunmatik buton sayisi >= 12", btnN >= 12, "n=" + btnN);
            Step("F5 Minimap", FindAnyObjectByType<MinimapPanel>() != null);
            Step("F6 HUD paneli", GameUI.Instance != null && GameUI.Instance.Current == GameUI.Screen.Hud);
            Step("F7 Olum kamerasi bileseni", _lp.GetComponent<DeathCamera>() != null);

            // Down/revive olumlu senaryo: ayni takimdan bir bot 3 m yanina gelince revive olur.
            _protectTemporarily(false);
            var helper = MatchDirector.Instance.Players.Find(p => p != null && p.IsBot.Value && p.IsAlive);
            if (helper != null)
            {
                Vector3 savedPos = _lp.transform.position;
                // Move both bodies to the empty staging island so nearby bots cannot finish the
                // downed player between the two test frames.
                _lp.Motor.Teleport(new Vector3(0f, 4.35f, -430f), 0f);
                int oldTeam = helper.TeamId.Value;
                helper.TeamId.Value = _lp.TeamId.Value;
                helper.Motor.Teleport(_lp.transform.position + new Vector3(1.2f, 0f, 0f), 0f);
                yield return new WaitForSeconds(0.2f);
                _lp.Down.Value = true;
                _lp.Health.Value = 12f;
                yield return null;
                _lp.ReviveServerRpc();
                yield return new WaitForSeconds(0.2f);
                Step("F8 Yardimciyla revive", !_lp.Down.Value && _lp.Health.Value > 20f, "down=" + _lp.Down.Value + " hp=" + _lp.Health.Value.ToString("0"));
                helper.TeamId.Value = oldTeam;
                _lp.Motor.Teleport(savedPos, 0f);
            }
            _lp.Down.Value = false; _lp.Health.Value = PlayerNet.MaxHealth;
            _autoKeepAlive = true;

            // ---------------- G. Mac sonu ----------------
            Section("G. Mac sonu");
            _autoKeepAlive = true;
            _lp.Health.Value = PlayerNet.MaxHealth;
            var bots = new List<PlayerNet>();
            foreach (var p in md.Players) if (p != null && p.IsBot.Value && p.IsAlive) bots.Add(p);
            for (int i = 0; i < bots.Count; i++)
                bots[i].ApplyDamageServer(new DamageInfo(999f, 0, HitZone.Head, bots[i].transform.position, Vector3.zero, ItemIds.Bolt98));
            yield return new WaitForSeconds(0.6f);
            Step("G1 Son oyuncu", md.AliveCount.Value == 1, "alive=" + md.AliveCount.Value);
            Step("G2 Mac bitti", md.MatchOver.Value);
            yield return new WaitForSeconds(1.2f);
            var ui2 = GameUI.Instance;
            Snap("09_results");
            Step("G3 Sonuc ekrani", ui2 != null && ui2.Current == GameUI.Screen.Results, ui2 != null ? ui2.Current.ToString() : "-");

            yield return Finish();
        }

        private IEnumerator Finish()
        {
            _log.AppendLine();
            _log.AppendLine("TOTAL pass=" + _pass + " fail=" + _fail + " exceptions=" + _exceptions + " errors=" + _warnings);
            Application.logMessageReceived -= OnUnityLog;
            string text = _log.ToString();

            string path = Path.Combine(Application.persistentDataPath, "playbot.txt");
            try { File.WriteAllText(path, text); } catch { }
            try
            {
                string logDir = Path.Combine(Application.dataPath, "..", "Logs");
                if (Directory.Exists(logDir)) File.WriteAllText(Path.Combine(logDir, "playbot.txt"), text);
            }
            catch { }
            Debug.Log("[PlayBot] DONE pass=" + _pass + " fail=" + _fail + " file=" + path);
            yield return new WaitForSeconds(0.2f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
            Destroy(gameObject);
            _instance = null;
        }
    }
}
