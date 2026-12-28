using RatHub.Core;

namespace RatHub.Tests;

/// <summary>Small cages and rats to build scenes from.</summary>
internal static class Scenes
{
    public static CagedRat InCage(int slot, float days = 5f, float max = 10f, string name = "Rat") => new(slot, 1, name, null, days, max);

    public static Cage Cage(long id, int slots, params CagedRat[] rats) => new(id, "Cage " + id, slots, rats);

    public static CageWork Work(CageStop stop = CageStop.Running, float food = 40f, float foodDays = 3f, bool canPetsPut = true) => new(
        stop, 24.6f, 6.15f, food, foodDays, new Meal("Oat", "oat.png", 0.63f), 20, false, new[] { new FeedBonus(FeedKind.Life, 50, 60f) }, true, canPetsPut);

    public static LooseRat Loose(long id, float days, bool canCage = true, string place = "your bag", string name = "Rat") => new(id, 1, name, null, days, place, canCage);
}
