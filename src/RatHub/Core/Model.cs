using System;
using System.Collections.Generic;

namespace RatHub.Core;

/// <summary>A rat in one slot of a cage. Days are at the lifespan setting.</summary>
public sealed record CagedRat(int Slot, int ConfigId, string Name, string? Icon, float Days, float MaxDays);

/// <summary>A rat cage at home, with the rats in it in slot order.</summary>
public sealed record Cage(long Id, string Name, int Slots, IReadOnlyList<CagedRat> Rats)
{
    public int Room => Math.Max(0, Slots - Rats.Count);

    /// <summary>The cage's own picture, or null when the game has none.</summary>
    public string? Icon { get; init; }

    /// <summary>Its power and food, or null when they could not be read.</summary>
    public CageWork? Work { get; init; }
}

/// <summary>Why a cage makes no power, in the numbers the game's cage panel uses.</summary>
public enum CageStop
{
    Running = 0,
    NoRats = 1,
    NoFood = 2,
    MainsOn = 3,
    BatteryFull = 4,
}

/// <summary>What a cage makes and eats right now.</summary>
/// <param name="Power">Power per 10 minutes when it runs, with every bonus counted.</param>
/// <param name="PerRat">Power per 10 minutes for each rat.</param>
/// <param name="Food">The satiety left in the cage's food.</param>
/// <param name="FoodDays">How long that food lasts. 0 when nothing eats it.</param>
/// <param name="CatPercent">The power bonus from a cat, 0 for none.</param>
/// <param name="IsCatWatching">Whether the cat is at this cage, which gives the bigger bonus.</param>
/// <param name="HasPet">Whether the player has a pet that could put rats in cages.</param>
public sealed record CageWork(CageStop Stop, float Power, float PerRat, float Food, float FoodDays, Meal? Eating, int CatPercent, bool IsCatWatching, IReadOnlyList<FeedBonus> Feeds, bool HasPet, bool CanPetsPut);

/// <summary>The food the rats are eating now, with how much of it is left from 0 to 1.</summary>
public sealed record Meal(string Name, string? Icon, float Left);

/// <summary>What a special food in the cage raises.</summary>
public enum FeedKind
{
    Power = 0,
    Food = 1,
    Life = 2,
}

public sealed record FeedBonus(FeedKind Kind, int Percent, float Hours);

/// <summary>
/// A live rat in the bag, a home storage or an auto trap. CanCage is false for one the game would refuse, such as a partially
/// eaten rat.
/// </summary>
public sealed record LooseRat(long ItemId, int ConfigId, string Name, string? Icon, float Days, string Place, bool CanCage)
{
    /// <summary>Whether an auto trap holds it.</summary>
    public bool IsInTrap { get; init; }
}

/// <summary>What the window can show right now.</summary>
public abstract record RatScene
{
    private RatScene()
    {
    }

    public sealed record NoGame : RatScene;

    /// <summary>A game is loaded but the cages can't be reached, with the reason as a full sentence.</summary>
    public sealed record NotReady(string Reason) : RatScene;

    public sealed record Home(IReadOnlyList<Cage> Cages, IReadOnlyList<LooseRat> Loose) : RatScene;
}

/// <summary>One rat going into one cage.</summary>
/// <param name="IsFromTrap">Whether an auto trap held the rat when the move was planned.</param>
public readonly record struct Move(long ItemId, long CageId, bool IsFromTrap = false);
