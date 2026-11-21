using System;
using System.Collections.Generic;

namespace RatHub.Core;

/// <summary>A rat in one slot of a cage. Days are at the lifespan setting.</summary>
public sealed record CagedRat(int Slot, int ConfigId, string Name, string? Icon, float Days, float MaxDays);

/// <summary>A rat cage at home, with the rats in it in slot order.</summary>
public sealed record Cage(long Id, string Name, int Slots, IReadOnlyList<CagedRat> Rats)
{
    public int Room => Math.Max(0, Slots - Rats.Count);
}

/// <summary>
/// A live rat in the bag or a home storage. CanCage is false for one the game would refuse, such as a rat that was
/// partly used.
/// </summary>
public sealed record LooseRat(long ItemId, int ConfigId, string Name, string? Icon, float Days, string Place, bool CanCage);

/// <summary>What the window can show right now.</summary>
public abstract record RatScene
{
    private RatScene()
    {
    }

    public sealed record NoGame : RatScene;

    /// <summary>A game is loaded but the cages can't be reached, with the reason.</summary>
    public sealed record NotReady(string Reason) : RatScene;

    public sealed record Home(IReadOnlyList<Cage> Cages, IReadOnlyList<LooseRat> Loose) : RatScene;
}

/// <summary>One rat going into one cage.</summary>
public readonly record struct Move(long ItemId, long CageId);
