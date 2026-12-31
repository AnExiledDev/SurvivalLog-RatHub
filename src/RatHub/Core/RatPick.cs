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
    /// <summary>How far the days left can be from what the window showed. Time can run fast while the player sleeps.</summary>
    private const double DaysSlack = 0.2;

    /// <summary>The rat of that kind with those days left, the nearest to the slot it was shown in. Null when it is gone.</summary>
    public static CagedRat? Find(IEnumerable<CagedRat> rats, PageCommand.Take take) =>
        rats.Where(rat => rat.ConfigId == take.ConfigId && Math.Abs(RatView.Days(rat.Days) - take.Days) <= DaysSlack + 0.001)
            .OrderBy(rat => Math.Abs(RatView.Days(rat.Days) - take.Days))
            .ThenBy(rat => Math.Abs(rat.Slot - take.Slot))
            .FirstOrDefault();
}
