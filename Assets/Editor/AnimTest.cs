using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PubgClone.EditorTools
{
    public static class AnimTest
    {
        [MenuItem("PubgClone/Anim Test")]
        public static void Run()
        {
            PlayerPrefs.SetInt(AnimTestDriver.FlagKey, 1);
            PlayerPrefs.Save();
            EditorSceneManager.OpenScene("Assets/Scenes/Match.unity");
            EditorApplication.isPlaying = true;
            Debug.Log("[AnimTest] started");
        }
    }
}
