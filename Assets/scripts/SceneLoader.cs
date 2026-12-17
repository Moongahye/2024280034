using UnityEngine;
using PortfolioGalleryAudio;

public class SceneLoader : MonoBehaviour
{
    public string sceneName;
    public void Load()
    {
        if (SceneFader.IsTransitioning || string.IsNullOrWhiteSpace(sceneName)) return;
        GalleryAudioService.PlayEnter();
        SceneFader.Go(sceneName);
    }
}
