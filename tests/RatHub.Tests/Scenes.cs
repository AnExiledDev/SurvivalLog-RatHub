using RatHub.Core;

namespace RatHub.Tests;

/// <summary>Small cages and rats to build scenes from.</summary>
internal static class Scenes
{
    public static CagedRat InCage(int slot, float days = 5f, float max = 10f, string name = "Rat") => new(slot, 1, name, null, days, max);

    public static Cage Cage(long id, int slots, params CagedRat[] rats) => new(id, "Cage " + id, slots, rats);

    public static LooseRat Loose(long id, float days, bool canCage = true, string place = "your bag", string name = "Rat") => new(id, 1, name, null, days, place, canCage);
}
