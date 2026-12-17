using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExistingGalleryFix
{
    public enum GalleryTargetKind { Artwork, Readable, Door, ScenePortal }

    [DisallowMultipleComponent]
    public sealed class GalleryTarget : MonoBehaviour
    {
        public GalleryTargetKind kind;
        public string title = "작품";
        [TextArea(3, 12)] public string description;
        [TextArea(4, 16)] public string[] pages = new string[0];
        public Texture[] images = new Texture[0];
        public Rect[] imageUVs = new Rect[0];
        public GalleryDoor door;
        public string destinationScene;
        public GameObject legacyPanel;

        public string Prompt
        {
            get
            {
                if (kind == GalleryTargetKind.Door && door != null)
                    return door.IsOpen ? "[E] 문 닫기" : "[E] 문 열기";
                if (kind == GalleryTargetKind.ScenePortal) return "[E] " + title;
                return "[E] " + title + (kind == GalleryTargetKind.Artwork ? " 감상" : " 읽기");
            }
        }
        public void Use(GalleryInteractionController visitor)
        {
            if (kind == GalleryTargetKind.Door && door != null) { door.Toggle(visitor.transform.position); return; }
            if (kind == GalleryTargetKind.ScenePortal)
            {
                if (!string.IsNullOrEmpty(destinationScene) && Application.CanStreamedLevelBeLoaded(destinationScene))
                    SceneManager.LoadScene(destinationScene);
                else visitor.ShowMessage("이동 안내", "이동할 공간이 아직 준비되지 않았습니다.");
                return;
            }
            visitor.Read(this);
        }
    }
}
