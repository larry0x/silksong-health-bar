using UnityEngine;

namespace SilksongHealthBar
{
    /// <summary>
    /// Every number the upstream mod exposed as a config entry, frozen at the
    /// value its Config.Bind call defaulted to. There is no config file and no
    /// menu: the machine this runs on has no mouse and no graphical shell, so
    /// an in-game settings panel would be unreachable.
    ///
    /// Where upstream's README table and upstream's code disagreed, the code
    /// won, because the code is what the game actually ran.
    /// </summary>
    internal static class Style
    {
        /// <summary>How often each bar re-reads health and re-tests range.</summary>
        internal const float TickInterval = 0.1f;

        /// <summary>How often the manager looks for enemies without a bar.</summary>
        internal const float ScanInterval = 0.25f;

        /// <summary>Health above which an enemy gets the wide bar at the bottom.</summary>
        internal const int BossHpThreshold = 105;

        /// <summary>
        /// Health above which an enemy gets no bar at all. Some non-enemy
        /// objects carry a HealthManager with an absurd health value, and a
        /// bar for those is meaningless.
        /// </summary>
        internal const int NoBarAboveHp = 3000;

        /// <summary>Below this fraction the numbers turn white, to stay readable.</summary>
        internal const float LowHealthWhiteFraction = 0.49f;

        /// <summary>
        /// Crimson, #DC143C. Upstream drew both bars in a light grey,
        /// #beb8b8, and kept this red for its damage numbers: it is the
        /// value its config panel writes when you reset it to defaults.
        /// So it is the mod's own red, rather than one invented here, and
        /// it is a health bar red rather than a pure #FF0000.
        /// </summary>
        private static readonly Color BarRed = Rgba(0xdc, 0x14, 0x3c, 0xff);

        internal static class Enemy
        {
            internal static readonly Color Fill = BarRed;
            internal static readonly Color Background = Rgba(0x00, 0x00, 0x00, 0x85);
            internal static readonly Color Numbers = Rgba(0x0e, 0x04, 0x04, 0xff);

            internal static readonly Vector2 Size = new Vector2(135f, 25f);

            /// <summary>Where the bar sits relative to the enemy, in world units.</summary>
            internal static readonly Vector3 WorldOffset = new Vector3(0f, 2f, 0f);

            /// <summary>Extra height of the numbers above the bar, in world units.</summary>
            internal const float NumbersWorldOffset = 0.3f;

            /// <summary>World-space canvases are sized in pixels, then shrunk by this.</summary>
            internal const float CanvasScale = 0.01f;

            internal const float FillMarginTop = 2f;
            internal const float FillMarginBottom = 2f;

            /// <summary>The bar fades out this long after the last health change.</summary>
            internal const float HideDelay = 1.5f;

            /// <summary>Beyond this distance from the player the bar is hidden.</summary>
            internal const float VisibleRange = 50f;

            internal const int NumbersFontSize = 32;
            internal const int SortingOrder = 100;
            internal const int NumbersSortingOrder = 101;
        }

        internal static class Boss
        {
            internal static readonly Color Fill = BarRed;
            internal static readonly Color Background = Rgba(0xff, 0xff, 0xff, 0x50);
            internal static readonly Color Numbers = Rgba(0x0e, 0x04, 0x04, 0xff);

            internal static readonly Vector2 Size = new Vector2(900f, 25f);

            /// <summary>The canvas scales as if the screen were this size.</summary>
            internal static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

            internal const float FillMarginLeft = 2f;
            internal const float FillMarginRight = 2f;
            internal const float FillMarginTop = 2f;
            internal const float FillMarginBottom = 2f;

            /// <summary>Beyond this distance from the player the bar is hidden.</summary>
            internal const float VisibleRange = 20f;

            internal const int NumbersFontSize = 18;
            internal const int SortingOrder = 200;

            /// <summary>Height of the first bar above the bottom of the screen.</summary>
            internal const float StackBaseOffset = 60f;

            /// <summary>Gap between stacked bars when several bosses are alive.</summary>
            internal const float StackSpacing = 10f;

            internal static readonly Vector2 NumbersSize = new Vector2(200f, 20f);
        }

        private static Color Rgba(int r, int g, int b, int a)
        {
            return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
        }
    }
}
