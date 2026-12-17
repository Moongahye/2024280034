using UnityEngine;

namespace NocturneGallery
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class GalleryArtwork : MonoBehaviour
    {
        [Tooltip("Drag your original artwork here. Its aspect ratio is preserved.")]
        public Texture2D artwork;
        public string title = "Untitled";
        [TextArea] public string description = "Concept art / Character design";
        public string catalogueNumber = "01";
        public Renderer picture;
        public TextMesh caption;
        public TextMesh placeholder;
        public Vector2 opening = new Vector2(2.4f, 2.8f);
        private MaterialPropertyBlock properties;

        private void OnEnable() { Apply(); }
        private void OnValidate() { Apply(); }

        public void Apply()
        {
            if (picture != null)
            {
                picture.gameObject.SetActive(artwork != null);
                if (artwork != null)
                {
                    float aspect = (float)artwork.width / Mathf.Max(1, artwork.height);
                    float width = Mathf.Min(opening.x, opening.y * aspect);
                    float height = width / aspect;
                    picture.transform.localScale = new Vector3(width, height, 1);
                    properties = properties ?? new MaterialPropertyBlock();
                    picture.GetPropertyBlock(properties);
                    properties.SetTexture("_BaseMap", artwork);
                    properties.SetTexture("_MainTex", artwork);
                    properties.SetColor("_BaseColor", GalleryPalette.White);
                    properties.SetColor("_Color", GalleryPalette.White);
                    picture.SetPropertyBlock(properties);
                }
            }
            if (caption != null) caption.text = catalogueNumber + "   /   " + title;
            if (placeholder != null)
            {
                placeholder.gameObject.SetActive(artwork == null);
                placeholder.text = catalogueNumber + "\n\nARTWORK\n\nDrag a texture into\nGallery Artwork";
            }
        }
    }
}
