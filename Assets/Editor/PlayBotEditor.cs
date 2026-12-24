using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PubgClone.EditorTools
{
    public static class PlayBotEditor
    {
        [MenuItem("PubgClone/Play Bot (autopilot)")]
        public static void Run()
        {
            PlayerPrefs.SetInt(PlayBot.FlagKey, 1);
            PlayerPrefs.Save();
            EditorSceneManager.OpenScene("Assets/Scenes/Match.unity");
            EditorApplication.isPlaying = true;
            Debug.Log("[PlayBotEditor] started");
        }
    }
}
