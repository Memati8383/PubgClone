using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Live online probe: signs in, allocates a Relay room, publishes a Lobby record, then either
    /// hosts the match or joins it from a second process. Results go to Logs/onlinetest.txt.
    /// Run with -onlinehost or -onlineclient &lt;code&gt; on the command line, or from the editor menu.
    /// </summary>
    public class OnlineProbe : MonoBehaviour
    {
        public const string FlagKey = "PubgClone.OnlineProbe";
        public static string ResultPath => Path.Combine(Application.dataPath, "..", "Logs", "onlinetest.txt");

        private readonly StringBuilder _out = new StringBuilder();
        private int _pass;
        private int _fail;

        private void Log(string name, bool ok, string detail = "")
        {
            if (ok) _pass++; else _fail++;
            string line = (ok ? "PASS  " : "FAIL  ") + name + (string.IsNullOrEmpty(detail) ? "" : "  [" + detail + "]");
            _out.AppendLine(line);
            Debug.Log("[OnlineProbe] " + line);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string mode = null;
            string code = null;
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-onlinehost") mode = "host";
                else if (args[i] == "-onlineclient" && i + 1 < args.Length) { mode = "client"; code = args[i + 1]; }
            }
            if (mode == null && PlayerPrefs.GetInt(FlagKey, 0) == 1)
            {
                PlayerPrefs.SetInt(FlagKey, 0);
                PlayerPrefs.Save();
                mode = "host";
            }
            if (mode == null) return;

            var go = new GameObject("OnlineProbe");
            DontDestroyOnLoad(go);
            var probe = go.AddComponent<OnlineProbe>();
            probe._mode = mode;
            probe._code = code;
        }

        private string _mode = "host";
        private string _code;

        private IEnumerator Start()
        {
            _out.AppendLine("OnlineProbe " + _mode + "  " + DateTime.Now.ToString("HH:mm:ss"));
            yield return null;

            Task<bool> authTask = AuthAsync();
            yield return Until(authTask, 25f);
            Log("1 anonim giris", authTask.IsCompleted && authTask.Result, authTask.IsFaulted ? authTask.Exception?.GetBaseException().Message : AuthenticationService.Instance.PlayerId);

            if (_mode == "host") yield return RunHost();
            else yield return RunClient();

            // Host'un son kontrolu biz bagliyken yapilsin diye istemci oturumu biraz acik tutar.
            if (_mode == "client") yield return new WaitForSeconds(18f);

            _out.AppendLine();
            _out.AppendLine("TOTAL pass=" + _pass + " fail=" + _fail);
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, _out.ToString());

            yield return new WaitForSeconds(0.3f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static async Task<bool> AuthAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            return AuthenticationService.Instance.IsSignedIn;
        }

        private IEnumerator Until(Task task, float seconds)
        {
            float t = 0f;
            while (t < seconds && !task.IsCompleted) { t += Time.unscaledDeltaTime; yield return null; }
        }

        private IEnumerator Until(Func<bool> cond, float seconds)
        {
            float t = 0f;
            while (t < seconds && !cond()) { t += Time.unscaledDeltaTime; yield return null; }
        }

        private IEnumerator RunHost()
        {
            var boot = NetBootstrap.Instance;
            var manager = boot.Manager;

            Task<bool> hostTask = boot.HostRelayAsync(TeamMode.Solo, 8);
            yield return Until(hostTask, 30f);
            Log("2 Relay host", hostTask.IsCompleted && !hostTask.IsFaulted && hostTask.Result, boot.Status);

            yield return Until(() => manager != null && manager.IsListening, 10f);
            Log("3 host dinliyor", manager.IsListening && manager.IsServer, "code=" + boot.JoinCode);
            Log("4 katilim kodu uretildi", !string.IsNullOrEmpty(boot.JoinCode) && boot.JoinCode.Length >= 6, boot.JoinCode);

            // Lobi kaydi
            yield return new WaitForSeconds(1.5f);
            Log("5 lobi kaydi olustu", !string.IsNullOrEmpty(boot.LobbyId), boot.LobbyId);

            Task<List<Lobby>> qTask = boot.QueryLobbiesAsync();
            yield return Until(qTask, 15f);
            var lobbies = (qTask.IsCompleted && !qTask.IsFaulted) ? qTask.Result : new List<Lobby>();
            bool found = lobbies.Exists(l => l.Data != null && l.Data.ContainsKey("code") && l.Data["code"].Value == boot.JoinCode);
            Log("6 oda listesinde gorunuyor", found, "n=" + lobbies.Count + " code=" + boot.JoinCode);

            // Kodu dosyaya yaz: istemci prosesi buradan okuyacak.
            File.WriteAllText(Path.Combine(Application.dataPath, "..", "Logs", "relay_code.txt"), boot.JoinCode ?? "");

            yield return Until(() => MatchDirector.Instance != null && MatchDirector.Instance.MatchLive.Value, 15f);
            Log("7 mac basladi (host)", MatchDirector.Instance != null && MatchDirector.Instance.MatchLive.Value,
                "players=" + (MatchDirector.Instance != null ? MatchDirector.Instance.Players.Count : -1));

            // Istemcinin gelmesini bekle.
            float t = 0f;
            while (t < 40f && manager.ConnectedClientsIds.Count < 2) { t += Time.unscaledDeltaTime; yield return null; }
            Log("8 istemci baglandi", manager.ConnectedClientsIds.Count >= 2, "clients=" + manager.ConnectedClientsIds.Count + " t=" + t.ToString("0.0") + "s");

            var d = MatchDirector.Instance;
            yield return new WaitForSeconds(3f);
            Log("9 istemci sahneye girdi", d != null && d.Players.Count >= GameInfo.MaxPlayers, "players=" + (d != null ? d.Players.Count : -1));

            int humans = 0;
            if (d != null) { foreach (var p in d.Players) if (p != null && !p.IsBot.Value) humans++; }
            Log("10 iki insan oyuncu", humans == 2, "humans=" + humans);

            // istemciye zarar ver: server yetkisi
            if (d != null)
            {
                yield return new WaitForSeconds(1.5f);
                Log("11 her iki taraf ayni odada", manager.ConnectedClientsIds.Count >= 2, "clients=" + manager.ConnectedClientsIds.Count);
            }

            // Istemcinin kendi kontrollerini bitirmesi icin oturumu acik tut.
            yield return new WaitForSeconds(25f);
        }

        private IEnumerator RunClient()
        {
            var boot = NetBootstrap.Instance;
            var manager = boot.Manager;

            if (string.IsNullOrEmpty(_code))
            {
                string path = Path.Combine(Application.dataPath, "..", "Logs", "relay_code.txt");
                if (File.Exists(path)) _code = File.ReadAllText(path).Trim();
            }
            Log("2 kod okundu", !string.IsNullOrEmpty(_code), _code ?? "yok");

            Task<bool> joinTask = boot.JoinRelayAsync(_code);
            yield return Until(joinTask, 30f);
            Log("3 Relay katilim", joinTask.IsCompleted && !joinTask.IsFaulted && joinTask.Result, boot.Status);

            yield return Until(() => manager.IsConnectedClient, 20f);
            Log("4 istemci baglandi", manager.IsConnectedClient, "clientId=" + manager.LocalClientId);

            float t = 0f;
            while (t < 20f && (MatchDirector.Instance == null || MatchDirector.Instance.LocalPlayer == null)) { t += Time.unscaledDeltaTime; yield return null; }
            var d = MatchDirector.Instance;
            Log("5 yerel oyuncu dogdu", d != null && d.LocalPlayer != null, "t=" + t.ToString("0.0") + "s");
            Log("6 oyuncu sayisi", d != null && d.Players.Count >= GameInfo.MaxPlayers, "players=" + (d != null ? d.Players.Count : -1));

            yield return new WaitForSeconds(2.5f);
            var lp = d != null ? d.LocalPlayer : null;
            var island = IslandGenerator.Instance;
            // Ada kontrolu harita merkezinden olculur: oyuncu ucakta ve harita disinda olabilir.
            float ground = island != null ? island.SampleHeight(0f, 0f) : -999f;
            var localObj = manager.LocalClient != null ? manager.LocalClient.PlayerObject : null;
            Log("7a yerel NetworkObject", localObj != null, localObj != null ? localObj.name + " netId=" + localObj.NetworkObjectId : "yok");
            Log("7b director LocalPlayer alani", d != null && d.LocalPlayer != null, d != null && d.LocalPlayer != null ? d.LocalPlayer.name : "null");
            Log("7 istemcide ada uretildi", island != null && island.Pois != null && island.Pois.Count == 5 && ground > 0.5f, "ground=" + ground.ToString("0.0") + " pois=" + (island != null && island.Pois != null ? island.Pois.Count : -1));
            bool inPlane = lp != null && lp.Deploy.Value == PlayerFlight.ModePlane && lp.transform.position.y > 100f;
            Log("8 istemci ucakta (ucuş senkron)", inPlane, lp != null ? "mode=" + lp.Deploy.Value + " pos=" + lp.transform.position.ToString("0.0") : "-");
            var flight = FlightController.Instance;
            Log("8b ucus hatti istemcide", flight != null && flight.Active.Value && flight.Duration.Value > 1f, flight != null ? "sure=" + flight.Duration.Value.ToString("0.0") + "s" : "-");
            Log("9 istemcide loot var", LootSpawner.Instance != null && GameObject.Find("LootRoot") != null && GameObject.Find("LootRoot").transform.childCount > 100, "n=" + (GameObject.Find("LootRoot") != null ? GameObject.Find("LootRoot").transform.childCount : -1));
        }
    }
}
