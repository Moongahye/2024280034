using UnityEngine;
namespace PortfolioGalleryAudio
{
    [DisallowMultipleComponent, RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class GalleryButtonSound : MonoBehaviour
    {
        private UnityEngine.UI.Button button;
        private void Awake() { button = GetComponent<UnityEngine.UI.Button>(); }
        private void OnEnable() { if (button == null) button = GetComponent<UnityEngine.UI.Button>(); button.onClick.AddListener(Click); }
        private void OnDisable() { if (button != null) button.onClick.RemoveListener(Click); }
        private void Click() { GalleryAudioService.PlayClick(); }
    }
}
