using System;
using System.Collections;
using UnityEngine;

namespace PubgClone
{
    /// <summary>
    /// Starts a local match on launch when the build is run with -autoplay, so a screenshot
    /// pass (or a smoke test) does not need a finger on the menu.
    /// </summary>
    public class AutoPlay : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            bool on = false;
            for (int i = 0; i < args.Length; i++) if (args[i] == "-autoplay") on = true;
            if (!on) return;

            var go = new GameObject("AutoPlay");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoPlay>();
        }

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(1.5f);
            var boot = NetBootstrap.Instance;
            if (boot != null) boot.HostOffline(TeamMode.Solo);
        }
    }
}
