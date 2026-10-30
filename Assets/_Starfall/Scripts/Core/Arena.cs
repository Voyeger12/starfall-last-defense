using UnityEngine;

namespace Starfall
{
    /// <summary>World-space play field. The playable width is fixed so every aspect ratio plays the same.</summary>
    public static class Arena
    {
        public const float HalfWidth = 12.5f;
        public const float MinHalfHeight = 9f;

        public static float Top { get; private set; } = 9f;
        public static float Bottom { get; private set; } = -9f;
        public static float ViewHalfWidth { get; private set; } = 16f;
        /// <summary>Lowest flight level of the player (just above the shield dome).</summary>
        public static float PlayerY => Bottom + Mathf.Lerp(3.5f, 1.3f, OpenBlend);
        /// <summary>Highest flight level of the player.</summary>
        public static float PlayerMaxY => Bottom + Mathf.Lerp(6.6f, 10.5f, OpenBlend);

        /// <summary>0 = over the colony (flight strip above the dome), 1 = open space of an away mission (full height).
        /// Driven by <see cref="ShieldGrid.SetOpenSpace"/>, eased so the corridor widens and narrows smoothly.</summary>
        public static float OpenBlend;

        /// <summary>Picks an orthographic size so the play field always fits (pillar/letter-box free).</summary>
        public static void Fit(Camera cam)
        {
            float aspect = Mathf.Max(0.5f, cam.aspect);
            float size = Mathf.Max(MinHalfHeight, (HalfWidth + 0.6f) / aspect);
            cam.orthographicSize = size;
            Top = size;
            Bottom = -size;
            ViewHalfWidth = size * aspect;
        }

        public static bool IsOutside(Vector2 p, float margin)
        {
            return p.y > Top + margin || p.y < Bottom - margin || p.x > ViewHalfWidth + margin || p.x < -ViewHalfWidth - margin;
        }
    }
}
