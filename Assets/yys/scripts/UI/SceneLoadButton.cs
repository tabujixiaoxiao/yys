using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoadButton : MonoBehaviour
{
    public string sceneName = "Shikis";

    public void LoadConfiguredScene()
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("SceneLoadButton sceneName is empty.");
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
