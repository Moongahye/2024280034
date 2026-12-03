
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public string sceneName;

    public void Load()
    {
        SceneFader.Go(sceneName);
    }
}
