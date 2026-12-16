using UnityEngine;

namespace Trazo.UI
{
    /// <summary>
    /// Paleta fija del juego, tomada de los mockups: papel cálido, tinta, grafito y un
    /// único acento naranja. Los mismos valores están en Trazo.uss como variables.
    /// </summary>
    public static class Palette
    {
        public static readonly Color Paper = Hex(0xFBF3E4);
        public static readonly Color PaperLight = Hex(0xFFF9EE);
        public static readonly Color PaperLine = new Color(0.76f, 0.63f, 0.46f, 0.20f);
        public static readonly Color Ink = Hex(0x231F1C);
        public static readonly Color Graphite = Hex(0x6E6862);
        public static readonly Color Orange = Hex(0xDD6B2C);
        public static readonly Color OrangeDark = Hex(0xB9531B);
        public static readonly Color OrangeLight = Hex(0xF2A46E);
        public static readonly Color Wood = Hex(0xF4DDB8);

        static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        public static Color WithAlpha(this Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
