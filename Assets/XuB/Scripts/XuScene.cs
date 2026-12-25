using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatAdventure.XuB
{
    // Team Build Settings stay untouched. A developer can play the imported scenes directly.
    internal static class XuScene
    {
        public static bool TryOpen(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.LoadScene(sceneName);
                return true;
            }
#if UNITY_EDITOR
            string path = sceneName == "Level05_Graybox"
                ? "Assets/Scenes/Level05_Graybox.unity"
                : "Assets/XuB/Scenes/" + sceneName + ".unity";
            if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path) != null)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    path, new LoadSceneParameters(LoadSceneMode.Single));
                return true;
            }
#endif
            return false;
        }

        public static void Open(string sceneName)
        {
            if (!TryOpen(sceneName))
                Debug.LogWarning("Add the destination scene to the build: " + sceneName);
        }
    }
}
