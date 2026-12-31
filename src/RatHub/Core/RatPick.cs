using System;
using System.Collections.Generic;
using System.Linq;

namespace RatHub.Core;

/// <summary>
/// Finds the rat the player clicked. The window can be a second old, and a rat that died or was stolen since moves every
/// rat after it one slot down.
/// </summary>
public static class RatPick
{
    /// <summary>
    /// How many days a rat can have lost since the window was drawn. Time can run fast while the player sleeps. A rat with
    /// more days than the window showed is another rat.
    /// </summary>
    private const double DaysSlack = 0.2;
    private const double Rounding = 0.001;

    /// <summary>The rat of that kind with those days left, the nearest to the slot it was shown in. Null when it is gone.</summary>
    public static CagedRat? Find(IEnumerable<CagedRat> rats, PageCommand.Take take) =>
        rats.Where(rat => rat.ConfigId == take.ConfigId && DaysLost(rat, take) is >= -Rounding and <= DaysSlack + Rounding)
            .OrderBy(rat => Math.Abs(DaysLost(rat, take)))
            .ThenBy(rat => Math.Abs(rat.Slot - take.Slot))
            .FirstOrDefault();

    private static double DaysLost(CagedRat rat, PageCommand.Take take) => take.Days - RatView.Days(rat.Days);
}
