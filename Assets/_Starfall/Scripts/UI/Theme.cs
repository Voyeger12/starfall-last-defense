using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// STARFALL design tokens – the single source of truth for colours, type and surfaces.
    ///
    /// Rules
    /// • Surfaces are calm, flat plates (Bg → Bg2 → Surface). No neon frames around containers.
    /// • Only things with meaning emit light: projectiles, engines, explosions, the focused control
    ///   and the primary call to action.
    /// • Accent (teal) = interaction / player. Accent2 (amber) = value, credits, highlights.
    ///   Danger = damage and critical states. Success = repair and positive values.
    ///   Enemy (magenta) only for hostile effects.
    /// • Focus is shown with an accent bar and a brighter plate, never with a pulsing glow.
    /// • One type family (Saira Semi Condensed): Bold for display/headlines, SemiBold for UI labels,
    ///   Regular for running text. Tracking is applied with thin spaces, never full spaces.
    /// </summary>
    public static class Theme
    {
        public static readonly Color Bg = Hex(0x0B1220);
        public static readonly Color Bg2 = Hex(0x111D2B);
        public static readonly Color Surface = Hex(0x1B3044);
        public static readonly Color SurfaceHi = Hex(0x25425B);
        public static readonly Color Line = Hex(0x2D4A62);
        public static readonly Color Text = Hex(0xE7EEF5);
        public static readonly Color TextDim = Hex(0x93AABD);
        public static readonly Color TextFaint = Hex(0x5F7689);
        public static readonly Color Accent = Hex(0x47C9DA);
        public static readonly Color Accent2 = Hex(0xE5A74F);
        public static readonly Color Danger = Hex(0xE0525A);
        public static readonly Color Success = Hex(0x5CCB8A);
        public static readonly Color Enemy = Hex(0xD65DB1);
        /// <summary>Dark text on accent-filled controls.</summary>
        public static readonly Color OnAccent = Hex(0x07131C);

        public static Color A(Color c, float a)
        {
            c.a = a;
            return c;
        }

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
