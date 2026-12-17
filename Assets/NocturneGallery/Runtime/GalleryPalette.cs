using UnityEngine;

namespace NocturneGallery
{
    public static class GalleryPalette
    {
        public static readonly Color Stone = Hex("292535");
        public static readonly Color StoneLight = Hex("464054");
        public static readonly Color Shadow = Hex("111320");
        public static readonly Color Wood = Hex("30212C");
        public static readonly Color Brass = Hex("B18A50");
        public static readonly Color BrassBright = Hex("DDC495");
        public static readonly Color Velvet = Hex("482637");
        public static readonly Color Paper = Hex("F0E8DC");
        public static readonly Color Moon = Hex("9BAFDC");
        public static readonly Color Candle = Hex("FFD19A");
        public static readonly Color Mist = Hex("343048");
        public static readonly Color Ink = Hex("211E2C");
        public static readonly Color White = Hex("FFFFFF");
        public static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out var color);
            return color;
        }
    }
}
