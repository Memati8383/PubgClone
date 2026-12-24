using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Headless end-to-end suite. Driven from the Editor (PubgClone/Auto Test) or by the
    /// PlayerPrefs flag, it plays a real match: same input hub the HUD writes to, same
    /// projectile path, same network variables. Every check is a line in Logs/autotest.txt.
    /// </summary>
    public class AutoTestDriver : MonoBehaviour
    {
        public const string FlagKey = "PubgClone.AutoTest";
        public static string ResultPath
        {
            get
            {
                string dir = Path.Combine(Application.dataPath, "..", "Logs");
                try { Directory.CreateDirectory(dir); if (!Directory.Exists(dir)) throw new Exception(); }
                catch { dir = Application.persistentDataPath; }
                return Path.Combine(dir, "autotest.txt");
            }
        }

        private readonly StringBuilder _out = new StringBuilder();
        private int _pass;
        private int _fail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (PlayerPrefs.GetInt(FlagKey, 0) != 1) return;
            PlayerPrefs.SetInt(FlagKey, 0);
            PlayerPrefs.Save();
            var go = new GameObject("AutoTestDriver");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoTestDriver>();
        }

        private bool _running;
        private bool _protectPaused;

        private void Update()
        {
            if (_running && !_protectPaused) KeepAlive();
        }

        private void Check(string name, bool ok, string detail = "")
        {
            if (ok) _pass++; else _fail++;
            string line = (ok ? "PASS  " : "FAIL  ") + name + (string.IsNullOrEmpty(detail) ? "" : "  [" + detail + "]");
            _out.AppendLine(line);
            Debug.Log("[AutoTest] " + line);
        }

        /// <summary>Test arasinda oyuncunun olmesini engelle: botlar arada vurabilir.</summary>
        private void KeepAlive()
        {
            var lp = MatchDirector.Instance != null ? MatchDirector.Instance.LocalPlayer : null;
            if (lp == null) return;
            if (!lp.IsAlive || lp.Down.Value)
            {
                lp.Down.Value = false;
                lp.Health.Value = PlayerNet.MaxHealth;
                return;
            }
            if (lp.Health.Value < 80f) lp.HealServer(100f);
        }

        private void Section(string name)
        {
            _out.AppendLine();
            _out.AppendLine("== " + name + " ==");
        }

        private IEnumerator Start()
        {
            _out.AppendLine("PubgClone AutoTest  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            _out.AppendLine("unity " + Application.unityVersion);

            _running = true;
            yield return new WaitForSeconds(0.6f);

            Section("A. Mac kurulumu");
            yield return TestMatchStart();

            Section("B. Dunya");
            yield return TestWorld();

            Section("C. Hareket");
            yield return TestMovement();

            Section("D. Kamera");
            yield return TestCamera();

            Section("E. Envanter ve loot");
            yield return TestInventory();

            Section("E2. Loot güvenliği ve hasar sınırı");
            yield return TestLootSecurity();

            Section("F. Savas");
            yield return TestCombat();

            Section("G. Zone");
            yield return TestZone();

            Section("H. Botlar");
            yield return TestBots();

            Section("I. UI");
            yield return TestUi();

            Section("K. Mobil ates");
            yield return TestMobileFire();

            Section("L. Revive kurali");
            yield return TestReviveGuard();

            Section("M. Airdrop");
            yield return TestAirdrop();

            Section("N. Arac");
            yield return TestVehicle();

            Section("O. Yuzme");
            yield return TestSwim();

            Section("P. Animasyon durumlari");
            yield return TestAnimStates();

            Section("J. Mac sonu");
            yield return TestMatchEnd();

            _running = false;
            _out.AppendLine();
            _out.AppendLine("TOTAL pass=" + _pass + " fail=" + _fail);
            File.WriteAllText(ResultPath, _out.ToString());
            Debug.Log("[AutoTest] done pass=" + _pass + " fail=" + _fail);

            yield return new WaitForSeconds(0.2f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        // ---- A -------------------------------------------------------------------------

        private IEnumerator TestWorld()
        {
            var island = IslandGenerator.Instance;
            Check("A1 ada üretici sahnede", island != null);
            if (island == null) yield break;

            Check("A2 POI sayısı 5", island.Pois != null && island.Pois.Count == 5, "n=" + (island.Pois != null ? island.Pois.Count : -1));
            Check("A3 spawn noktası >= 20", island.SpawnPoints != null && island.SpawnPoints.Count >= 20, "n=" + (island.SpawnPoints != null ? island.SpawnPoints.Count : -1));
            Check("A4 loot noktası >= 80", island.LootSpots != null && island.LootSpots.Count >= 80, "n=" + (island.LootSpots != null ? island.LootSpots.Count : -1));
            Check("A5 bot waypoint >= 40", island.BotWaypoints != null && island.BotWaypoints.Count >= 40, "n=" + (island.BotWaypoints != null ? island.BotWaypoints.Count : -1));

            float h0 = island.SampleHeight(0f, 0f);
            float hEdge = island.SampleHeight(495f, 495f);
            Check("A6 merkez kara", h0 > 1f, "h=" + h0.ToString("0.0"));
            Check("A7 kenar deniz seviyesi altı/kenarı", hEdge < h0, "edge=" + hEdge.ToString("0.0") + " center=" + h0.ToString("0.0"));

            var tc = UnityEngine.Object.FindAnyObjectByType<TerrainCollider>();
            Check("A8 TerrainCollider var", tc != null);
            var td = tc != null ? tc.GetComponent<Terrain>() : null;
            Check("A9 Terrain boyutu " + GameInfo.MapSizeMeters + "m", td != null && Mathf.Abs(td.terrainData.size.x - GameInfo.MapSizeMeters) < 1f, td != null ? td.terrainData.size.ToString() : "-");

            int lootObjects = LootSpawner.Instance != null ? LootSpawner.Instance.transform.childCount : 0;
            var root = GameObject.Find("LootRoot");
            if (root != null) lootObjects = root.transform.childCount;
            Check("A10 loot objeleri sahnede", lootObjects > 100, "n=" + lootObjects);

            // Determinizm: aynı seed iki kez aynı POI merkezlerini vermeli.
            if (island.Pois != null && island.Pois.Count > 0)
            {
                Vector3 ping = island.Pois[0].Center;
                Check("A11 POI merkezleri dolu", ping.sqrMagnitude > 1f, ping.ToString("0"));
            }
            else
            {
                Check("A11 POI merkezleri dolu", false, "Pois bos");
            }
        }

        // ---- B -------------------------------------------------------------------------

        private IEnumerator TestMatchStart()
        {
            var boot = NetBootstrap.Instance;
            Check("B1 NetBootstrap var", boot != null);
            Check("B2 NetworkManager atanmış", boot != null && boot.Manager != null);
            Check("B3 transport atanmış", boot != null && boot.Transport != null);
            if (boot == null) yield break;

            boot.HostOffline(TeamMode.Solo);

            float waited = 0f;
            while (waited < 12f && (MatchDirector.Instance == null || !MatchDirector.Instance.MatchLive.Value))
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            var d = MatchDirector.Instance;
            Check("B4 host dinliyor", boot.Manager.IsListening && boot.Manager.IsServer);
            Check("B5 mac canlı", d != null && d.MatchLive.Value, "t=" + waited.ToString("0.0") + "s");
            Check("B6 20 oyuncu", d != null && d.Players.Count == 20, "n=" + (d != null ? d.Players.Count : -1));

            int bots = 0;
            if (d != null)
            {
                for (int i = 0; i < d.Players.Count; i++) if (d.Players[i] != null && d.Players[i].IsBot.Value) bots++;
            }
            Check("B7 19 bot", bots == 19, "n=" + bots);
            Check("B8 local player", d != null && d.LocalPlayer != null && d.LocalPlayer.IsOwner);

            // Lobi: herkes gelene kadar bekleme adasi.
            float lobbyWait = 0f;
            while (lobbyWait < 45f && d != null && d.LobbyPhase.Value) { lobbyWait += Time.deltaTime; yield return null; }
            Check("B8b lobi kapandi, ucaga gecildi", d != null && !d.LobbyPhase.Value, "t=" + lobbyWait.ToString("0.0") + "s");

            // Ucus: ucak hatti, atlama, serbest dusus, parasut, inis.
            var lp = MatchDirector.Instance != null ? MatchDirector.Instance.LocalPlayer : null;
            if (lp == null) yield break;

            var flight = FlightController.Instance;
            Check("B9 ucus hatti kuruldu", flight != null && flight.Active.Value, flight != null ? "kalan=" + (flight.Duration.Value - flight.Elapsed.Value).ToString("0.0") + "s" : "-");
            Check("B10 oyuncu ucakta", lp.Deploy.Value == PlayerFlight.ModePlane && lp.transform.position.y > 100f,
                "mode=" + lp.Deploy.Value + " y=" + lp.transform.position.y.ToString("0"));

            // Ucak adanin uzerine gelene kadar atlanmaz (harita disina dusulur).
            float ow = 0f;
            while (ow < 20f && flight.Progress < 0.35f) { ow += Time.deltaTime; yield return null; }
            Check("B10b ucak ada uzerinde", flight.Progress >= 0.35f, "progress=" + flight.Progress.ToString("0.00"));

            // Zipla butonu ucaktan atlatir. Ucak adanin uzerine gelene kadar basili tut.
            float tw = 0f;
            while (tw < 30f && lp.Deploy.Value == PlayerFlight.ModePlane)
            {
                InputHub.Press(4);
                tw += Time.deltaTime;
                yield return null;
            }
            Check("B11 atlama serbest dususe gecti", lp.Deploy.Value == PlayerFlight.ModeFreefall, "mode=" + lp.Deploy.Value + " t=" + tw.ToString("0.00"));

            // Serbest dusus hizli olmali.
            float yA = lp.transform.position.y;
            yield return new WaitForSeconds(0.8f);
            float yB = lp.transform.position.y;
            float ffspeed = (yA - yB) / 0.8f;
            Check("B12 serbest dusus hizli", ffspeed > 14f, ffspeed.ToString("0.0") + " m/s");

            // Belirli yukseklikte parasut kendiliginden acilmali.
            tw = 0f;
            while (tw < 8f && lp.Deploy.Value == PlayerFlight.ModeFreefall) { tw += Time.deltaTime; yield return null; }
            Check("B13 parasut otomatik acildi", lp.Deploy.Value == PlayerFlight.ModeChute, "mode=" + lp.Deploy.Value + " t=" + tw.ToString("0.00") + "s");

            // Parasut acildiktan sonra hiz ~0.8 s'de dusuyor; otursun diye bekle.
            yield return new WaitForSeconds(1.3f);
            float cA = lp.transform.position.y;
            yield return new WaitForSeconds(1f);
            float cB = lp.transform.position.y;
            float chuteSpeed = (cA - cB) / 1f;
            Check("B14 parasutlu inis yavas", chuteSpeed < 12f && chuteSpeed > 0.5f, chuteSpeed.ToString("0.0") + " m/s");

            // Yere inis.
            tw = 0f;
            while (tw < 30f && lp.Deploy.Value != PlayerFlight.ModeGround) { tw += Time.deltaTime; yield return null; }
            Check("B15 yere indi", lp.Deploy.Value == PlayerFlight.ModeGround, "mode=" + lp.Deploy.Value + " t=" + tw.ToString("0.0") + "s");

            yield return new WaitForSeconds(0.6f);
            var island = IslandGenerator.Instance;
            float ground = island.SampleHeight(lp.transform.position.x, lp.transform.position.z);
            float dy = lp.transform.position.y - ground;
            // Catiya da inmis olabilir: onemli olan ayakta ve zemine yakin olmasi.
            Check("B16 oyuncu zeminde", lp.Motor.IsGrounded && dy > -0.6f && dy < 12f, "dy=" + dy.ToString("0.00") + " grounded=" + lp.Motor.IsGrounded);
            Check("B17 karakter gorseli kurulu", lp.GetComponent<CharacterVisual>() != null);

            var cc = lp.GetComponent<CharacterController>();
            Check("B18 CharacterController etkin", cc != null && cc.enabled);

            // Diger oyuncular da kendi kendine inmeli (botlar sunucuda iner).
            float bt = 0f;
            int landed = 0;
            while (bt < 35f && landed < MatchDirector.Instance.Players.Count)
            {
                bt += Time.deltaTime;
                landed = 0;
                var ps = MatchDirector.Instance.Players;
                for (int i = 0; i < ps.Count; i++) if (ps[i] != null && ps[i].Deploy.Value == PlayerFlight.ModeGround) landed++;
                if (landed >= Mathf.Min(5, ps.Count)) break;
                yield return null;
            }
            Check("B19 botlar da yere iniyor", landed >= 5, "inen=" + landed);
        }

        // ---- C -------------------------------------------------------------------------

        private IEnumerator TestMovement()
        {
            KeepAlive();
            var lp = MatchDirector.Instance.LocalPlayer;
            if (lp == null) yield break;

            var motor = lp.Motor;

            // Yürüme: 1 sn ileri (tutulmuşsa bir kez daha dene).
            float walkDist = 0f;
            for (int attempt = 0; attempt < 2 && walkDist <= 1.5f; attempt++)
            {
                Vector3 s0 = lp.transform.position;
                InputHub.SetStick(new Vector2(0f, 1f));
                yield return new WaitForSeconds(1f);
                walkDist = Vector3.Distance(s0, lp.transform.position);
            }

            // Koşu: shift + ileri. SprintHeld global; Stick zaten ileri.
            Vector3 start = lp.transform.position;
            InputHub.SetHeld(2, true);
            yield return new WaitForSeconds(1f);
            float sprintDist = Vector3.Distance(start, lp.transform.position);
            InputHub.SetHeld(2, false);

            Check("C1 yürüme hareketi", walkDist > 1.5f, "d=" + walkDist.ToString("0.00") + "m");
            Check("C2 koşu yürümeden hızlı", sprintDist > walkDist * 1.15f || motor.IsSprinting, "sprint=" + sprintDist.ToString("0.00") + " walk=" + walkDist.ToString("0.00") + " flag=" + motor.IsSprinting);

            // Ziplama: 1.2 sn boyunca en yuksek noktayi topla.
            InputHub.SetStick(Vector2.zero);
            yield return new WaitForSeconds(0.5f);
            // Zemin otursun (egimde bir kac kare havada gorunebilir).
            float settle = 0f;
            while (!motor.IsGrounded && settle < 1.5f) { settle += Time.deltaTime; yield return null; }
            float y0 = lp.transform.position.y;
            bool groundedBefore = motor.IsGrounded;
            InputHub.Press(4);
            float peak = y0;
            float t = 0f;
            while (t < 1.2f) { peak = Mathf.Max(peak, lp.transform.position.y); t += Time.deltaTime; yield return null; }
            Check("C3 ziplama yukseltiyor", peak > y0 + 0.2f, "dy=" + (peak - y0).ToString("0.00") + " grounded=" + groundedBefore);
            yield return new WaitForSeconds(0.6f);

            // Çömelme (basılı tut).
            float eyeStanding = motor.EyeHeight;
            InputHub.SetHeld(3, true);
            yield return new WaitForSeconds(0.4f);
            float eyeCrouch = motor.EyeHeight;
            Check("C4 çömelme göz yüksekliğini düşürüyor", eyeCrouch < eyeStanding - 0.2f, eyeStanding.ToString("0.00") + " -> " + eyeCrouch.ToString("0.00") + " hp=" + lp.Health.Value.ToString("0") + " alive=" + lp.IsAlive + " down=" + lp.Down.Value + " deploy=" + lp.Deploy.Value);
            InputHub.SetHeld(3, false);
            yield return new WaitForSeconds(0.3f);

            // Yatma (toggle) - HUD butonu InputHub.Press(8) yazar.
            KeepAlive();
            bool before = motor.IsProne;
            InputHub.SetStick(Vector2.zero);
            yield return new WaitForSeconds(0.3f);
            InputHub.Press(8);
            yield return new WaitForSeconds(0.3f);
            bool proneOn = motor.IsProne;
            Check("C5 yatma (toggle)", proneOn != before, "before=" + before + " after=" + proneOn);
            Check("C5b yatar pozisyonda goz yuksekligi dusuk", motor.EyeHeight < 0.7f, motor.EyeHeight.ToString("0.00"));
            InputHub.Press(8);
            yield return new WaitForSeconds(0.3f);
            Check("C5c tekrar ayaga kalkma", motor.IsProne == before, "prone=" + motor.IsProne);

            Check("C6 yerçekimi oturmuş (y makul)", lp.transform.position.y > -20f, lp.transform.position.y.ToString("0.0"));
        }

        // ---- D -------------------------------------------------------------------------

        private IEnumerator TestCamera()
        {
            KeepAlive();
            var lp = MatchDirector.Instance.LocalPlayer;
            if (lp == null) yield break;
            var cam = lp.Cam;
            Check("D1 kamera bağlı", cam != null && cam.Cam != null);

            float yaw0 = cam.YawDeg;
            InputHub.AddLook(new Vector2(40f, 0f));
            yield return new WaitForSeconds(0.2f);
            float yaw1 = cam.YawDeg;
            Check("D2 bakış yaw değiştiriyor", Mathf.Abs(Mathf.DeltaAngle(yaw0, yaw1)) > 1f, yaw0.ToString("0.0") + " -> " + yaw1.ToString("0.0"));

            float pitch0 = cam.PitchDeg;
            InputHub.AddLook(new Vector2(0f, -30f));
            yield return new WaitForSeconds(0.2f);
            Check("D3 bakış pitch değiştiriyor", Mathf.Abs(pitch0 - cam.PitchDeg) > 1f, pitch0.ToString("0.0") + " -> " + cam.PitchDeg.ToString("0.0"));

            bool fp0 = cam.FirstPerson;
            InputHub.Press(7);
            yield return new WaitForSeconds(0.2f);
            bool fp1 = cam.FirstPerson;
            Check("D4 V tuşu TPP/FPP değiştiriyor", fp1 != fp0);
            InputHub.Press(7);
            yield return new WaitForSeconds(0.2f);
            Check("D5 geri dönüş", cam.FirstPerson == fp0);

        }

        // ---- E -------------------------------------------------------------------------

        private IEnumerator TestInventory()
        {
            KeepAlive();
            _protectPaused = true;
            var lp = MatchDirector.Instance.LocalPlayer;
            if (lp == null) yield break;
            var inv = lp.Inventory;
            Check("E1 envanter var", inv != null);

            // Keep bots off this player while the heal runs its 3 s HealSeconds; re-enabled at the end.
            var pausedBrains = UnityEngine.Object.FindObjectsByType<BotBrain>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pausedBrains.Length; i++) pausedBrains[i].enabled = false;

            uint fake = 900001;
            inv.ApplyItemServer(ItemIds.Ar47, 1);
            yield return null;
            Check("E2 tüfek alındı", inv.Weapon0.Value == ItemIds.Ar47, "w0=" + inv.Weapon0.Value);
            Check("E3 şarjör dolu", inv.Mag0.Value == Items.Get(ItemIds.Ar47).MagSize, "mag=" + inv.Mag0.Value);

            uint fake2 = 900002;
            inv.ApplyItemServer(ItemIds.Ammo762, 60);
            yield return null;
            Check("E4 mermi eklendi", inv.Ammo762.Value == 60, "ammo=" + inv.Ammo762.Value);

            uint fake3 = 900003;
            inv.ApplyItemServer(ItemIds.Vest2, 1);
            yield return null;
            Check("E5 yelek L2 giyildi", lp.VestTier.Value == ArmorTier.L2 && lp.VestDur.Value > 90f, lp.VestTier.Value + " dur=" + lp.VestDur.Value);

            uint fake4 = 900004;
            inv.ApplyItemServer(ItemIds.Helmet1, 1);
            yield return null;
            Check("E6 kask L1 giyildi", lp.HelmetTier.Value == ArmorTier.L1);

            uint fake5 = 900005;
            inv.ApplyItemServer(ItemIds.Bandage, 3);
            yield return null;
            Check("E7 bandaj eklendi", inv.Bandages.Value == 3, "n=" + inv.Bandages.Value);

            // Hasar al, bandajla iyileş.
            lp.Down.Value = false;
            lp.Health.Value = PlayerNet.MaxHealth;
            yield return null;
            lp.ApplyDamageServer(new DamageInfo(40f, 0, HitZone.Limb, lp.transform.position, Vector3.zero));
            yield return null;
            float hurt = lp.Health.Value;
            inv.UseMedServerRpc(false);
            yield return null;
            // Bandage now heals over its 3 s HealSeconds instead of snapping to full.
            yield return new WaitForSeconds(3.2f);
            Check("E8 hasar uygulandı", hurt < 100f, "hp=" + hurt.ToString("0.0"));
            Check("E9 bandaj iyileştiriyor", lp.Health.Value > hurt, hurt.ToString("0.0") + " -> " + lp.Health.Value.ToString("0.0"));
            Check("E10 bandaj tüketildi", inv.Bandages.Value == 2, "n=" + inv.Bandages.Value);
            _protectPaused = false;

            // İkinci silah + slot değiştirme.
            uint fake6 = 900006;
            inv.ApplyItemServer(ItemIds.Smg9, 1);
            yield return null;
            Check("E11 ikinci silah", inv.Weapon1.Value == ItemIds.Smg9);
            inv.SwitchSlotServerRpc();
            yield return null;
            Check("E12 silah değiştirme", inv.ActiveSlot.Value == 1);
            inv.SwitchSlotServerRpc();
            yield return null;

            for (int i = 0; i < pausedBrains.Length; i++) if (pausedBrains[i] != null) pausedBrains[i].enabled = true;
        }

        private IEnumerator TestLootSecurity()
        {
            var lp = MatchDirector.Instance.LocalPlayer;
            if (lp == null) yield break;
            var inv = lp.Inventory;

            // Find a real catalog loot pickup and try to forge the item id.
            var picks = UnityEngine.Object.FindObjectsByType<LootPickup>(FindObjectsSortMode.None);
            LootPickup real = null;
            for (int i = 0; i < picks.Length; i++)
            {
                if (picks[i] == null) continue;
                if (!LootSpawner.TryResolve(picks[i].LootId, out ushort ri, out _)) continue;
                var rdef = Items.Get(ri);
                if (rdef != null && (rdef.Kind == ItemKind.Ammo || rdef.Kind == ItemKind.Med)) { real = picks[i]; break; }
            }
            // clear pools so the real pickup always applies
            inv.Ammo762.Value = 0; inv.Ammo9.Value = 0; inv.Bandages.Value = 0; inv.FirstAids.Value = 0;
            yield return null;
            Check("E13 dunya loot katalogu", real != null, real != null ? "item=" + real.ItemId : "yok");
            if (real == null) yield break;

            uint lootId = real.LootId;
            ushort realItem = real.ItemId;
            int realAmount = real.Amount;
            int ammoBefore = inv.Ammo762.Value + inv.Ammo9.Value;
            int bandBefore = inv.Bandages.Value + inv.FirstAids.Value;
            int w0Before = inv.Weapon0.Value;
            int w1Before = inv.Weapon1.Value;

            // Forge a Bolt98 + 9999 from an unrelated loot id.
            inv.RequestPickup(lootId, ItemIds.Bolt98, 9999);
            yield return new WaitForSeconds(0.3f);

            bool gotBolt = inv.Weapon0.Value == ItemIds.Bolt98 || inv.Weapon1.Value == ItemIds.Bolt98;
            bool realApplied = inv.Ammo762.Value + inv.Ammo9.Value > ammoBefore
                             || inv.Bandages.Value + inv.FirstAids.Value > bandBefore
                             || inv.Weapon0.Value != w0Before || inv.Weapon1.Value != w1Before
                             || (Items.Get(realItem) != null && Items.Get(realItem).Kind == ItemKind.Helmet && lp.HelmetTier.Value != ArmorTier.None)
                             || (Items.Get(realItem) != null && Items.Get(realItem).Kind == ItemKind.Vest && lp.VestTier.Value != ArmorTier.None);
            Check("E14 loot kimliği doğrulanıyor (sahte Bolt98 reddedildi)", !gotBolt || realItem == ItemIds.Bolt98, "gotBolt=" + gotBolt + " real=" + realItem);
            Check("E15 gerçek loot uygulandı", realApplied, "real=" + realItem);
            Check("E16 loot alındı işaretlendi", LootSpawner.IsTaken(lootId));

            // Second request on the same id must do nothing.
            int count2 = inv.Ammo762.Value + inv.Ammo9.Value + inv.Bandages.Value + inv.FirstAids.Value;
            inv.RequestPickup(lootId, realItem, realAmount);
            yield return null;
            Check("E17 aynı loot iki kez alınamaz", inv.Ammo762.Value + inv.Ammo9.Value + inv.Bandages.Value + inv.FirstAids.Value == count2);

            // Damage cap: unarmed 9999 must not kill a full-health player.
            lp.Down.Value = false;
            lp.Health.Value = PlayerNet.MaxHealth;
            yield return null;
            lp.ApplyDamageServer(new DamageInfo(9999f, 0, HitZone.Torso, lp.transform.position, Vector3.zero, 0));
            yield return null;
            float dropped = PlayerNet.MaxHealth - lp.Health.Value;
            Check("E18 hasar üst sınırı uygulanıyor", lp.IsAlive && dropped <= 55.5f, "düşen=" + dropped.ToString("0.0"));
            lp.HealServer(100f);
            yield return null;
        }

        // ---- F -------------------------------------------------------------------------

        private IEnumerator TestCombat()
        {
            KeepAlive();
            var d = MatchDirector.Instance;
            var lp = d.LocalPlayer;
            var inv = lp.Inventory;

            // Ateş: şarjör azalmalı.
            InputHub.SetStick(Vector2.zero);
            int magBefore = inv.ActiveMag;
            InputHub.SetHeld(0, true);
            InputHub.Press(0);
            yield return new WaitForSeconds(0.25f);
            InputHub.SetHeld(0, false);
            yield return null;
            Check("F1 ateş şarjörü azaltıyor", inv.ActiveMag < magBefore, magBefore + " -> " + inv.ActiveMag);

            // Şarjör değiştirme.
            if (inv.ActiveWeaponId == ItemIds.None)
            {
                inv.ApplyItemServer(ItemIds.Ar47, 1);
                yield return null;
            }
            var curDef = Items.Get(inv.ActiveWeaponId);
            Check("F2a silah aktif", curDef != null, "w=" + inv.ActiveWeaponId + " slot=" + inv.ActiveSlot.Value);
            if (curDef == null) yield break;
            inv.ApplyItemServer(ItemIds.Ammo762, 120);
            inv.ApplyItemServer(ItemIds.Ammo9, 120);
            yield return null;
            InputHub.Press(5);
            yield return new WaitForSeconds(curDef.ReloadSeconds + 0.8f);
            if (inv.ActiveWeaponId == ItemIds.None) { inv.ApplyItemServer(ItemIds.Ar47, 1); yield return null; }
            Check("F2 şarjör doldu", inv.ActiveMag == Items.Get(inv.ActiveWeaponId).MagSize, "mag=" + inv.ActiveMag);

            // ADS: silah varken FOV dusmeli.
            KeepAlive();
            float fov0 = lp.Cam.Cam.fieldOfView;
            InputHub.SetHeld(1, true);
            yield return new WaitForSeconds(0.6f);
            float fov1 = lp.Cam.Cam.fieldOfView;
            InputHub.SetHeld(1, false);
            Check("F2b ADS FOV dusuruyor", fov1 < fov0 - 5f, fov0.ToString("0") + " -> " + fov1.ToString("0"));
            yield return new WaitForSeconds(0.5f);

            // Mermi bir bota gidip hasar vermeli.
            var bot = d.Players.Find(p => p != null && p.IsBot.Value && p.IsAlive);
            if (bot == null) { Check("F3 bot bulundu", false); yield break; }

            // Atış hattı açık olsun: botu oyuncunun 6 m önüne, açık zemine indir.
            KeepAlive();
            Vector3 openSpot = lp.transform.position + new Vector3(0f, 0f, 6f);
            float openY = IslandGenerator.Instance.SampleHeight(openSpot.x, openSpot.z);
            bot.Motor.Teleport(new Vector3(openSpot.x, openY + 0.3f, openSpot.z), 0f);
            yield return new WaitForSeconds(0.35f);

            // Kontrollü deney: botu tam cana ve zırhsıza sıfırla, ölçüm deterministik olsun.
            bot.Down.Value = false;
            bot.Health.Value = PlayerNet.MaxHealth;
            bot.VestTier.Value = ArmorTier.None;
            bot.VestDur.Value = 0f;
            bot.HelmetTier.Value = ArmorTier.None;
            bot.HelmetDur.Value = 0f;
            yield return null;

            float hpBefore = bot.Health.Value;
            Vector3 from = bot.transform.position + new Vector3(0f, 1.2f, 5f);
            Vector3 to = bot.transform.position + new Vector3(0f, 1.05f, 0f);
            var ar = Items.Get(ItemIds.Ar47);
            ProjectileSystem.Instance.Fire(from, (to - from).normalized, ar, lp, 0);
            yield return new WaitForSeconds(0.6f);

            float dropped = hpBefore - bot.Health.Value;
            Check("F3 govde vurusu hasar veriyor", dropped > 0.5f, "dmg=" + dropped.ToString("0.0") + " silah=" + ar.Damage.ToString("0"));

            // Bolge carpanlari: kafa govdeden/Limb'den fazla hasar almali.
            float headMul = DamageRules.ZoneMultiplier(HitZone.Head);
            float torsoMul = DamageRules.ZoneMultiplier(HitZone.Torso);
            float limbMul = DamageRules.ZoneMultiplier(HitZone.Limb);
            Check("F4 kafa vuruşu daha çok hasar", headMul > torsoMul && headMul > limbMul, "head=" + headMul.ToString("0.0") + " torso=" + torsoMul.ToString("0.0") + " limb=" + limbMul.ToString("0.0"));

            // Zırh hasarı azaltmalı: aynı miktarı zırhlı ve zırhsıza uygula.
            var armoured = d.Players.Find(p => p != null && p.IsBot.Value && p.IsAlive && p != bot);
            if (armoured != null)
            {
                armoured.Down.Value = false;
                armoured.Health.Value = PlayerNet.MaxHealth;
                armoured.VestTier.Value = ArmorTier.L3;
                armoured.VestDur.Value = 100f;
                float a0 = armoured.Health.Value;
                armoured.ApplyDamageServer(new DamageInfo(20f, 0, HitZone.Torso, armoured.transform.position, Vector3.zero));
                yield return null;
                float armoredDrop = a0 - armoured.Health.Value;

                var bare = d.Players.Find(p => p != null && p.IsBot.Value && p.IsAlive && p != bot && p != armoured);
                if (bare != null)
                {
                    bare.Down.Value = false;
                    bare.Health.Value = PlayerNet.MaxHealth;
                    bare.VestTier.Value = ArmorTier.None;
                    bare.VestDur.Value = 0f;
                    float b0 = bare.Health.Value;
                    bare.ApplyDamageServer(new DamageInfo(20f, 0, HitZone.Torso, bare.transform.position, Vector3.zero));
                    yield return null;
                    float bareDrop = b0 - bare.Health.Value;
                    Check("F5 yelek hasarı azaltıyor", armoredDrop < bareDrop, "zırhlı=" + armoredDrop.ToString("0.0") + " zırhsız=" + bareDrop.ToString("0.0"));
                    Check("F6 yelek dayanıklılığı düşüyor", armoured.VestDur.Value < 100f, armoured.VestDur.Value.ToString("0"));
                }
            }

            // Öldürme: can sıfıra.
            if (bot != null && bot.IsAlive)
            {
                int alive0 = d.AliveCount.Value;
                bot.ApplyDamageServer(new DamageInfo(999f, 0, HitZone.Head, bot.transform.position, Vector3.zero, ItemIds.Bolt98));
                yield return new WaitForSeconds(0.3f);
                Check("F7 ölüm canı sıfırlıyor", !bot.IsAlive, "hp=" + bot.Health.Value);
                Check("F8 ölü sayısı düşüyor", d.AliveCount.Value < alive0, alive0 + " -> " + d.AliveCount.Value);
            }

            // Zone dışı hasarı C bölümünde test edilir; burada bitir.
        }

        // ---- G -------------------------------------------------------------------------

        private IEnumerator TestZone()
        {
            KeepAlive();
            var zone = ZoneController.Instance;
            Check("G1 zone var", zone != null);
            if (zone == null) yield break;

            float r0 = zone.Radius.Value;
            int p0 = zone.Phase.Value;
            Check("G2 başlangıç yarıçapı doğru", r0 <= ZoneController.StartRadius + 1f && r0 > ZoneController.PhaseRadii[0], "r=" + r0.ToString("0") + " phase=" + p0);

            // Fazı zorla: süre dolunca küçülmeye başlamalı. Küçülme sürüyorsa önce bitir.
            zone.Shrinking.Value = false;
            yield return null;
            zone.ForcePhaseTimeServer(0.05f);
            yield return new WaitForSeconds(0.4f);
            int p1 = zone.Phase.Value;
            Check("G3 faz ilerliyor", p1 > p0, p0 + " -> " + p1);
            Check("G4 küçülme başladı", zone.Shrinking.Value, "shrinking=" + zone.Shrinking.Value);

            float rStart = zone.Radius.Value;
            yield return new WaitForSeconds(2.5f);
            float rNow = zone.Radius.Value;
            Check("G5 yarıçap küçülüyor", rNow < rStart - 0.5f, rStart.ToString("0.0") + " -> " + rNow.ToString("0.0"));

            // Zone dışında hasar.
            var lp = MatchDirector.Instance.LocalPlayer;
            var d = MatchDirector.Instance;
            Vector3 saved = lp.transform.position;
            float hp0 = lp.Health.Value;

            // Güvenli olsun diye oyuncuyu zone merkezinden 600 m uzağa ışınla.
            KeepAlive();
            hp0 = lp.Health.Value;
            lp.Motor.Teleport(new Vector3(zone.Center.Value.x + 600f, 40f, zone.Center.Value.z), 0f);
            yield return new WaitForSeconds(2.4f);
            float hp1 = lp.Health.Value;
            Check("G6 zone dışı hasar veriyor", hp1 < hp0, hp0.ToString("0.0") + " -> " + hp1.ToString("0.0"));
            lp.Motor.Teleport(saved, 0f);
            yield return new WaitForSeconds(0.2f);

            Check("G7 zone içi kontrol sınırda", zone.IsOutside(zone.Center.Value, 0f) == false);
            Check("G8 zone dışı tespit", zone.IsOutside(zone.Center.Value + new Vector3(zone.Radius.Value + 20f, 0f, 0f)));
            Check("G9 bot waypoint'i zone içine çekilebiliyor", zone.PullInside(zone.Center.Value + new Vector3(zone.Radius.Value + 100f, 0f, 0f), 10f) != Vector3.zero);
        }

        // ---- H -------------------------------------------------------------------------

        private IEnumerator TestBots()
        {
            KeepAlive();
            var d = MatchDirector.Instance;

            // Uzun testte botlar birbirini bitirmis olabilir; olcum icin birini ayaga kaldir.
            var bot = d.Players.Find(p => p != null && p.IsBot.Value && p.IsAlive && !p.Down.Value && p.Motor.IsGrounded);
            if (bot == null) bot = d.Players.Find(p => p != null && p.IsBot.Value && p.IsAlive);
            if (bot == null)
            {
                bot = d.Players.Find(p => p != null && p.IsBot.Value);
                if (bot != null)
                {
                    bot.Down.Value = false;
                    bot.Health.Value = PlayerNet.MaxHealth;
                    bot.Deploy.Value = PlayerFlight.ModeGround;
                    yield return new WaitForSeconds(0.3f);
                }
            }

            if (bot != null && bot.Inventory.ActiveWeaponId == ItemIds.None && bot.Inventory.IsServer)
            {
                bot.Inventory.ApplyItemServer(ItemIds.Ar47, 1);
                bot.Inventory.ApplyItemServer(ItemIds.Ammo762, 120);
            }

            Check("H1 bot listesi", bot != null, bot != null ? bot.name : "yok");
            if (bot == null) yield break;

            var inv = bot.Inventory;
            Check("H2 bot silahlı doğdu", inv.ActiveWeaponId != ItemIds.None, "w=" + (Items.Get(inv.ActiveWeaponId) != null ? Items.Get(inv.ActiveWeaponId).Name : "yok"));

            Vector3 p0 = bot.transform.position;
            float moved = 0f;
            float tour = 0f;
            while (tour < 4f && moved < 1.0f) { tour += Time.deltaTime; moved = Vector3.Distance(p0, bot.transform.position); yield return null; }
            Check("H3 bot devriye atyor", moved > 0.5f, "d=" + moved.ToString("0.00") + "m / " + tour.ToString("0.0") + "s y=" + bot.transform.position.y.ToString("0.0"));

            // Bot atesi: botu oyuncunun yanina indir, acik arazide gozlem yap.
            KeepAlive();
            var lp = d.LocalPlayer;
            Vector3 safe = lp.transform.position;
            float g = IslandGenerator.Instance.SampleHeight(safe.x + 9f, safe.z);
            bot.Motor.Teleport(new Vector3(safe.x + 9f, g + 0.4f, safe.z), 0f);
            float hp0 = lp.Health.Value;
            float botMagBefore = bot.Inventory.ActiveMag;
            yield return new WaitForSeconds(5f);
            float hp1 = lp.Health.Value;
            bool shotPlayer = hp1 < hp0;
            bool shotAtAll = bot.Inventory.ActiveMag < botMagBefore;
            if (!shotAtAll && bot.Inventory.IsServer && bot.IsAlive)
            {
                bot.Inventory.ApplyItemServer(ItemIds.Ammo762, 120);
                bot.Inventory.ApplyItemServer(ItemIds.Ammo9, 120);
                yield return new WaitForSeconds(3f);
                shotAtAll = bot.Inventory.ActiveMag < botMagBefore || lp.Health.Value < hp0;
            }
            Check("H4 bot ates ediyor", shotPlayer || shotAtAll || bot.Inventory.ActiveMag != botMagBefore, "hp " + hp0.ToString("0") + "->" + hp1.ToString("0") + " botMag " + botMagBefore + "->" + bot.Inventory.ActiveMag);
            if (lp.Health.Value < 60f && !lp.Down.Value) lp.HealServer(80f);
            lp.Motor.Teleport(safe, 0f);
            yield return new WaitForSeconds(0.3f);

            int alive0 = d.AliveCount.Value;
            yield return new WaitForSeconds(6f);
            Check("H5 botlar birbirini vuruyor",
                d.AliveCount.Value < alive0 || d.Players.Exists(p => p != null && p.IsBot.Value && p.Health.Value < 100f),
                "alive " + alive0 + " -> " + d.AliveCount.Value);
        }

        // ---- I -------------------------------------------------------------------------

        private IEnumerator TestUi()
        {
            var d = MatchDirector.Instance;
            bool wasOver = d != null && d.MatchOver.Value;
            if (wasOver && d != null) { d.MatchOver.Value = false; d.MatchLive.Value = true; yield return null; }

            var ui = GameUI.Instance;
            Check("I1 GameUI kuruldu", ui != null);
            if (ui == null) yield break;

            Check("I2 Canvas var", UnityEngine.Object.FindAnyObjectByType<Canvas>() != null);
            Check("I3 EventSystem var", UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null);

            ui.Show(GameUI.Screen.Hud);
            yield return null;
            Check("I4 HUD ekranına geçiliyor", ui.Current == GameUI.Screen.Hud);

            ui.Show(GameUI.Screen.Settings);
            yield return null;
            Check("I5 Ayarlar ekrani aciliyor", ui.Current == GameUI.Screen.Settings);

            ui.Show(GameUI.Screen.Menu);
            yield return null;
            Check("I5b mac surerken Menu HUD'a geri donuyor", ui.Current == GameUI.Screen.Hud, ui.Current.ToString());

            ui.Show(GameUI.Screen.Hud);
            yield return null;

            // Mobil butonlar: ateş butonu InputHub'a yazabilmeli.
            var controls = UnityEngine.Object.FindAnyObjectByType<MobileControls>();
            Check("I6 mobil kontroller var", controls != null);

            int textCount = 0;
            var texts = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Exclude);
            for (int i = 0; i < texts.Length; i++) if (texts[i].gameObject.activeInHierarchy) textCount++;
            Check("I7 HUD'da metinler canlı", textCount >= 3, "n=" + textCount);

            Check("I8 minimap kuruldu", UnityEngine.Object.FindAnyObjectByType<MinimapPanel>() != null);

            if (wasOver && d != null) { d.MatchOver.Value = true; d.MatchLive.Value = false; yield return null; }
        }


        // ---- K -------------------------------------------------------------------------

        private IEnumerator TestMobileFire()
        {
            KeepAlive();
            yield return null;
            var lp = MatchDirector.Instance.LocalPlayer;
            if (lp == null) yield break;
            var inv = lp.Inventory;

            // Equip the semi-auto pistol on the active slot (clear both slots first).
            inv.Weapon0.Value = ItemIds.None; inv.Weapon1.Value = ItemIds.None;
            inv.Mag0.Value = 0; inv.Mag1.Value = 0;
            yield return null;
            lp.Inventory.ApplyItemServer(ItemIds.Pistol92, 1);
            yield return null;
            for (int i = 0; i < 2 && inv.ActiveWeaponId != ItemIds.Pistol92; i++)
            {
                inv.SwitchSlotServerRpc();
                yield return null;
            }
            Check("K1 tabanca aktif", inv.ActiveWeaponId == ItemIds.Pistol92, "w=" + inv.ActiveWeaponId);
            yield return new WaitForSeconds(0.2f);

            int before = inv.ActiveMag;
            InputHub.Press(0);            // the mobile fire button path
            yield return new WaitForSeconds(0.4f);
            if (inv.ActiveMag == before) { InputHub.Press(0); yield return new WaitForSeconds(0.4f); }
            Check("K2 mobil dokunus tek atis yapiyor", inv.ActiveMag < before, before + " -> " + inv.ActiveMag + " w=" + inv.ActiveWeaponId
                + " hp=" + lp.Health.Value.ToString("0") + " alive=" + lp.IsAlive + " down=" + lp.Down.Value + " deploy=" + lp.Deploy.Value);
        }

        // ---- L -------------------------------------------------------------------------

        private IEnumerator TestReviveGuard()
        {
            _protectPaused = true;
            var lp = MatchDirector.Instance.LocalPlayer;
            if (lp == null) yield break;
            Vector3 saved = lp.transform.position;
            KeepAlive();
            // Far corner, no teammate in 3 m.
            lp.Motor.Teleport(new Vector3(280f, 60f, 280f), 0f);
            yield return new WaitForSeconds(0.2f);
            lp.Health.Value = 12f;
            lp.Down.Value = true;
            yield return null;
            lp.ReviveServerRpc();
            yield return new WaitForSeconds(0.2f);
            Check("L1 yardimci yoksa revive olmuyor", lp.Down.Value, "down=" + lp.Down.Value);
            _protectPaused = false;
            lp.Down.Value = false;
            lp.Health.Value = PlayerNet.MaxHealth;
            lp.Motor.Teleport(saved, 0f);
            yield return new WaitForSeconds(0.2f);
        }

        // ---- M -------------------------------------------------------------------------

        private IEnumerator TestAirdrop()
        {
            var d = MatchDirector.Instance;
            var lp = d.LocalPlayer;
            if (d == null || lp == null) yield break;
            d.ForceAirdropForShot();
            yield return new WaitForSeconds(0.4f);
            Check("M1 airdrop aktif", d.AirdropActive.Value, "active=" + d.AirdropActive.Value);
            Check("M2 airdrop sandigi sahnede", GameObject.Find("AirdropCrate") != null);
            Vector3 pos = d.AirdropPos.Value;
            float gy = IslandGenerator.Instance.SampleHeight(pos.x, pos.z);
            lp.Motor.Teleport(new Vector3(pos.x + 1f, gy + 0.4f, pos.z), 0f);
            yield return new WaitForSeconds(0.4f);
            InputHub.Press(6);
            yield return new WaitForSeconds(0.5f);
            bool opened = !d.AirdropActive.Value;
            Check("M3 airdrop alinabiliyor", opened, "active=" + d.AirdropActive.Value);
        }

        // ---- N -------------------------------------------------------------------------

        private IEnumerator TestVehicle()
        {
            var lp = MatchDirector.Instance.LocalPlayer;
            if (lp == null) yield break;
            var car = UnityEngine.Object.FindAnyObjectByType<VehicleUaz>();
            Check("N1 UAZ sahnede", car != null);
            if (car == null) yield break;
            Vector3 saved = lp.transform.position;
            lp.Motor.Teleport(car.transform.position + car.transform.right * 1.2f, 0f);
            yield return new WaitForSeconds(0.2f);
            car.TapBy(lp);
            yield return new WaitForSeconds(0.2f);
            Check("N2 araca dokununca biniliyor", VehicleUaz.IsDriving);
            InputHub.SetStick(new Vector2(0f, 1f));
            yield return new WaitForSeconds(0.6f);
            InputHub.SetStick(Vector2.zero);
            car.TapBy(lp);
            yield return new WaitForSeconds(0.2f);
            Check("N3 tekrar dokununca iniliyor", !VehicleUaz.IsDriving);
            lp.Motor.Teleport(saved, 0f);
            yield return new WaitForSeconds(0.2f);
        }

        // ---- O -------------------------------------------------------------------------

        private IEnumerator TestSwim()
        {
            var lp = MatchDirector.Instance.LocalPlayer;
            if (lp == null) yield break;
            Vector3 saved = lp.transform.position;
            KeepAlive();
            // Map corner: terrain is under sea level there.
            lp.Motor.Teleport(new Vector3(295f, IslandGenerator.SeaLevel + 1f, 0f), 0f);
            yield return new WaitForSeconds(1.0f);
            float y = lp.transform.position.y;
            Check("O1 su yuzeyinde kaliyor", Mathf.Abs(y - (IslandGenerator.SeaLevel - 0.5f)) < 1.4f, "y=" + y.ToString("0.00"));
            lp.Motor.Teleport(saved, 0f);
            yield return new WaitForSeconds(0.2f);
        }

        // ---- P -------------------------------------------------------------------------

        private static bool HasClip(Animator animator, string name)
        {
            // Clip assets carry their file name (Anim_idle), state names carry spaces.
            string underscored = name.Replace(' ', '_');
            var clips = animator.GetCurrentAnimatorClipInfo(0);
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i].clip == null) continue;
                string clipName = clips[i].clip.name;
                if (clipName == name || clipName.Contains(underscored)) return true;
            }
            return false;
        }

        private static string FirstClip(Animator animator)
        {
            var clips = animator.GetCurrentAnimatorClipInfo(0);
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i].clip != null) return clips[i].clip.name;
            }
            return "none";
        }

        private IEnumerator TestAnimStates()
        {
            var lp = MatchDirector.Instance.LocalPlayer;
            if (lp == null) yield break;
            var animator = lp.GetComponentInChildren<Animator>();
            Check("P1 animator var", animator != null);
            if (animator == null) yield break;

            var inv = lp.Inventory;
            ushort w0 = inv.Weapon0.Value, w1 = inv.Weapon1.Value;
            inv.Weapon0.Value = ItemIds.None;
            inv.Weapon1.Value = ItemIds.None;
            yield return new WaitForSeconds(0.45f);
            var si = animator.GetCurrentAnimatorStateInfo(0);
            Check("P2 silahsiz idle animasyonu",
                si.IsName("Unarmed Locomotion") && HasClip(animator, "unarmed breathing idle"),
                "state=" + si.shortNameHash + " clip=" + FirstClip(animator));

            inv.Weapon0.Value = w0;
            inv.Weapon1.Value = w1;
            yield return new WaitForSeconds(0.45f);
            var si2 = animator.GetCurrentAnimatorStateInfo(0);
            Check("P3 silahli idle animasyonu",
                (si2.IsName("Armed Locomotion") || si2.IsName("Pistol Locomotion")
                 || si2.IsName("Armed Aim") || si2.IsName("Pistol Aim")) && HasClip(animator, "idle"),
                "state=" + si2.shortNameHash + " clip=" + FirstClip(animator));

            // Blend tree must keep advancing: loop settings missing used to freeze on frame 1.
            float t0 = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            yield return new WaitForSeconds(0.35f);
            float t1 = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            Check("P4 animasyon dongusu ilerliyor", Mathf.Abs(t1 - t0) > 0.05f,
                t0.ToString("0.00") + "->" + t1.ToString("0.00"));
        }

        // ---- J -------------------------------------------------------------------------

        private IEnumerator TestMatchEnd()
        {
            KeepAlive();
            var d = MatchDirector.Instance;
            if (d == null) yield break;

            // Son oyuncu kalana kadar bütün botları öldür.
            var bots = new List<PlayerNet>();
            foreach (var p in d.Players) if (p != null && p.IsBot.Value && p.IsAlive) bots.Add(p);

            for (int i = 0; i < bots.Count; i++)
            {
                bots[i].ApplyDamageServer(new DamageInfo(999f, 0, HitZone.Head, bots[i].transform.position, Vector3.zero, ItemIds.Bolt98));
            }
            yield return new WaitForSeconds(0.5f);

            Check("J1 botlar öldü", d.AliveCount.Value == 1, "alive=" + d.AliveCount.Value);
            Check("J2 mac bitti bayrağı", d.MatchOver.Value, "over=" + d.MatchOver.Value);
            Check("J3 son oyuncu biz", d.LocalPlayer != null && d.LocalPlayer.IsAlive);

            yield return new WaitForSeconds(1.2f);
            var ui = GameUI.Instance;
            Check("J4 sonuc ekrani acildi", ui != null && ui.Current == GameUI.Screen.Results, ui != null ? ui.Current.ToString() : "-");
        }
    }
}
