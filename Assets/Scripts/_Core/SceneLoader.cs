using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Scene loads for menu / lobby / race. Uses build list only — add scenes in File → Build Settings.
/// </summary>
public static class SceneLoader
{
    public static bool IsSceneInBuild(string sceneName)
    {
        return GetBuildIndexBySceneName(sceneName) >= 0;
    }

    public static int GetBuildIndexBySceneName(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            return -1;
        }

        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (string.IsNullOrEmpty(path))
            {
                continue;
            }

            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (name == sceneName)
            {
                return i;
            }
        }

        return -1;
    }

    public static void Load(string sceneName, LoadSceneMode mode = LoadSceneMode.Single)
    {
        if (!IsSceneInBuild(sceneName))
        {
            Debug.LogError($"[SceneLoader] Scene \"{sceneName}\" is not in Build Settings.");
            return;
        }

        SceneManager.LoadScene(sceneName, mode);
    }

    public static AsyncOperation LoadAsync(string sceneName, LoadSceneMode mode = LoadSceneMode.Single)
    {
        if (!IsSceneInBuild(sceneName))
        {
            Debug.LogError($"[SceneLoader] Scene \"{sceneName}\" is not in Build Settings.");
            return null;
        }

        return SceneManager.LoadSceneAsync(sceneName, mode);
    }
}
