using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Self-screenshot pass: run the build with -autoshot &lt;dir&gt; and it plays one solo drop,
    /// capturing exact game frames (menu, plane, freefall, chute, ground, HUD) into that folder.
    /// Nothing else triggers it, so normal builds are untouched.
    /// </summary>
    public class AutoShot : MonoBehaviour
    {
        private string _dir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            string dir = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-autoshot" && i + 1 < args.Length) dir = args[i + 1];
            }
            if (string.IsNullOrEmpty(dir)) return;

            var go = new GameObject("AutoShot");
            DontDestroyOnLoad(go);
            var shot = go.AddComponent<AutoShot>();
            shot._dir = dir;
        }

        private void Safe(string label, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AutoShot] " + label + " atlandi: " + e.Message);
            }
        }

        private IEnumerator Shot(string name, float settle = 0.8f)
        {
            yield return new WaitForSecondsRealtime(settle);
            try
            {
                Snap(name);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AutoShot] " + name + " cekilemedi: " + e.Message);
            }
            // ScreenCapture.CaptureScreenshot writes on the next end-of-frame; give it room.
            yield return new WaitForSecondsRealtime(1.0f);
        }

        private void Snap(string name)
        {
            Directory.CreateDirectory(_dir);
            string path = Path.Combine(_dir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[AutoShot] " + path);
        }

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(2.5f);
            Snap("01-menu");

            var boot = NetBootstrap.Instance;
            if (boot == null) yield break;
            boot.HostOffline(TeamMode.Solo);

            var d = MatchDirector.Instance;
            float t = 0f;
            while (t < 12f && (d == null || !d.MatchLive.Value)) { t += Time.deltaTime; yield return null; }

            // Lobby is open for 30 s before the plane exists; wait it out or 02-plane would be
            // a screenshot of the lobby screen.
            t = 0f;
            while (t < 45f && d != null && d.LobbyPhase.Value) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1.5f);
            Snap("02-plane");

            // Uçak adanın üzerine gelene kadar bekle, sonra atla. Jump only registers over land,
            // so keep pressing until the deploy state actually flips.
            var flight = FlightController.Instance;
            t = 0f;
            while (t < 30f && flight != null && flight.Progress < 0.40f) { t += Time.deltaTime; yield return null; }
            t = 0f;
            while (t < 8f && d.LocalPlayer != null && d.LocalPlayer.Deploy.Value == PlayerFlight.ModePlane)
            {
                InputHub.Press(4);
                t += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.7f);
            Snap("03-freefall");

            t = 0f;
            while (t < 8f && d.LocalPlayer != null && d.LocalPlayer.Deploy.Value != PlayerFlight.ModeChute) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1.2f);
            Snap("04-chute");

            t = 0f;
            while (t < 30f && d.LocalPlayer != null && d.LocalPlayer.Deploy.Value != PlayerFlight.ModeGround) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1.5f);
            Snap("05-ground");

            // Tani: sahnedeki ilk birkac renderer'in materyal/shader adini loga yaz.
            var rends = UnityEngine.Object.FindObjectsByType<Renderer>(UnityEngine.FindObjectsInactive.Exclude);
            int logged = 0;
            for (int i = 0; i < rends.Length && logged < 14; i++)
            {
                var r = rends[i];
                if (r == null || r.sharedMaterial == null) continue;
                Debug.Log("[AutoShot] rend " + r.name + " shader=" + r.sharedMaterial.shader.name + " mat=" + r.sharedMaterial.name);
                logged++;
            }
            var terr = UnityEngine.Terrain.activeTerrain;
            Debug.Log("[AutoShot] terrain=" + (terr != null) + " template=" + (terr != null && terr.materialTemplate != null ? terr.materialTemplate.shader.name : "null"));

            // Bir silah al ve ateş et: HUD dolu görünsün.
            if (d.LocalPlayer != null && d.LocalPlayer.Inventory != null)
            {
                d.LocalPlayer.Inventory.ApplyItemServer(ItemIds.Ar47, 1);
                d.LocalPlayer.Inventory.ApplyItemServer(ItemIds.Ammo762, 90);
                d.LocalPlayer.Inventory.ApplyItemServer(ItemIds.Vest2, 1);
                d.LocalPlayer.Inventory.ApplyItemServer(ItemIds.Helmet2, 1);
            }
            yield return new WaitForSeconds(1.2f);
            InputHub.SetHeld(0, true);
            InputHub.Press(0);
            yield return new WaitForSeconds(0.25f);
            Snap("06-armed");
            InputHub.SetHeld(0, false);

            yield return new WaitForSeconds(3f);
            Snap("07-hud");

            yield return new WaitForSeconds(1.5f);

            // ---- Full screen tour: lobby, settings, credits, results, scoreboard, airdrop, zone ----
            GameUI ui = GameUI.Instance;
            if (ui != null)
            {
                Safe("pause-transitions", () => ui.AutoTransitionsPaused = true);

                Safe("08-lobby", () => ui.Show(GameUI.Screen.Lobby));
                yield return StartCoroutine(Shot("08-lobby"));

                Safe("09-settings", () => ui.Show(GameUI.Screen.Settings));
                yield return StartCoroutine(Shot("09-settings"));

                Safe("10-credits", () => ui.OpenCreditsForShot());
                yield return StartCoroutine(Shot("10-credits"));

                Safe("11-results", () =>
                {
                    if (d != null)
                    {
                        d.MatchSeconds.Value = 754f;
                        d.MatchOver.Value = true;
                    }
                    ui.Show(GameUI.Screen.Results);
                });
                yield return StartCoroutine(Shot("11-results"));
                Safe("11-results-restore", () =>
                {
                    if (d != null) d.MatchOver.Value = false;
                });

                Safe("12-hud", () => ui.Show(GameUI.Screen.Hud));
                yield return new WaitForSecondsRealtime(0.5f);
                Safe("12-scoreboard-on", () => ui.SetScoreboardForcedForShot(true));
                yield return StartCoroutine(Shot("12-scoreboard"));
                Safe("12-scoreboard-off", () => ui.SetScoreboardForcedForShot(false));

                Safe("13-airdrop", () =>
                {
                    if (d != null) d.ForceAirdropForShot();
                });
                yield return StartCoroutine(Shot("13-airdrop"));

                Safe("14-zone", () =>
                {
                    ZoneController zone = ZoneController.Instance;
                    PlayerNet lp = d != null ? d.LocalPlayer : null;
                    if (zone == null || lp == null || lp.Motor == null) return;

                    Vector3 c = zone.Center.Value;
                    float r = zone.Radius.Value;
                    float limit = Mathf.Max(1f, IslandGenerator.MapHalf - 10f);
                    Vector3[] corners =
                    {
                        new Vector3(limit, 0f, limit),
                        new Vector3(-limit, 0f, limit),
                        new Vector3(limit, 0f, -limit),
                        new Vector3(-limit, 0f, -limit)
                    };
                    Vector3 best = corners[0];
                    float bestDist = -1f;
                    for (int i = 0; i < corners.Length; i++)
                    {
                        float dist = Vector3.Distance(new Vector3(corners[i].x, 0f, corners[i].z), new Vector3(c.x, 0f, c.z));
                        if (dist > bestDist) { bestDist = dist; best = corners[i]; }
                    }
                    float ground = IslandGenerator.Instance != null ? IslandGenerator.Instance.SampleHeight(best.x, best.z) : 0f;
                    lp.Motor.Teleport(new Vector3(best.x, ground + 1.6f, best.z), lp.Motor.Yaw);
                    Debug.Log("[AutoShot] zone out at " + best + " dist=" + bestDist + " radius=" + r);
                });
                yield return StartCoroutine(Shot("14-zone", 1.0f));

                Safe("resume-transitions", () => ui.AutoTransitionsPaused = false);
            }

            yield return new WaitForSecondsRealtime(1.5f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
