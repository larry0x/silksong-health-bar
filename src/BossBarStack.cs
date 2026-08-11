using System.Collections.Generic;

namespace SilksongHealthBar
{
    /// <summary>
    /// Keeps concurrent boss bars from drawing on top of each other. The first
    /// one to appear sits at the bottom of the screen, the next stacks above
    /// it, and so on.
    ///
    /// Only bars that are actually on screen take a slot. Upstream gave a slot
    /// to every boss bar the moment it was created, so a room holding three
    /// high-health enemies would push the one you were fighting two slots up,
    /// with empty space beneath it.
    /// </summary>
    internal static class BossBarStack
    {
        /// <summary>Height of one slot: the bar itself plus the gap above it.</summary>
        private static readonly float SlotHeight = Style.Boss.Size.y + Style.Boss.StackSpacing;

        private static readonly List<BossHealthBar> Shown = new List<BossHealthBar>();

        /// <summary>Called when a bar is built. It takes no slot until it is shown.</summary>
        internal static void Track(BossHealthBar bar)
        {
            bar.PlaceAt(Style.Boss.StackBaseOffset);
        }

        internal static void SetShown(BossHealthBar bar, bool shown)
        {
            if (bar == null)
            {
                return;
            }

            if (shown)
            {
                if (Shown.Contains(bar))
                {
                    return;
                }

                Shown.Add(bar);
            }
            else if (!Shown.Remove(bar))
            {
                return;
            }

            Reposition();
        }

        internal static void Forget(BossHealthBar bar)
        {
            if (Shown.Remove(bar))
            {
                Reposition();
            }
        }

        private static void Reposition()
        {
            // Destroyed bars compare equal to null through Unity's operator,
            // so sweep them out before handing out slots.
            Shown.RemoveAll(bar => bar == null);

            for (var i = 0; i < Shown.Count; i++)
            {
                Shown[i].PlaceAt(Style.Boss.StackBaseOffset + (i * SlotHeight));
            }
        }
    }
}
