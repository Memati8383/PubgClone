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

            yield return new WaitForSeconds(2f);
            Snap("02-plane");

            // Uçak adanın üzerine gelene kadar bekle, sonra atla.
            var flight = FlightController.Instance;
            t = 0f;
            while (t < 20f && flight != null && flight.Progress < 0.40f) { t += Time.deltaTime; yield return null; }
            InputHub.Press(4);

            t = 0f;
            while (t < 5f && d.LocalPlayer != null && d.LocalPlayer.Deploy.Value == PlayerFlight.ModePlane) { t += Time.deltaTime; yield return null; }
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
                d.LocalPlayer.Inventory.RequestPickup(880001u, ItemIds.Ar47, 1);
                d.LocalPlayer.Inventory.RequestPickup(880002u, ItemIds.Ammo762, 90);
                d.LocalPlayer.Inventory.RequestPickup(880003u, ItemIds.Vest2, 1);
                d.LocalPlayer.Inventory.RequestPickup(880004u, ItemIds.Helmet2, 1);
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
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
