using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PubgClone.EditorTools
{
    /// <summary>Starts the headless end-to-end suite: opens the match scene and plays it.</summary>
    public static class AutoTest
    {
        [MenuItem("PubgClone/Auto Test")]
        public static void Run()
        {
            PlayerPrefs.SetInt(AutoTestDriver.FlagKey, 1);
            PlayerPrefs.Save();
            EditorSceneManager.OpenScene("Assets/Scenes/Match.unity");
            EditorApplication.isPlaying = true;
            Debug.Log("[AutoTest] started");
        }
    }
}
