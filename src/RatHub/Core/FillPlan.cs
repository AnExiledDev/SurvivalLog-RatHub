using System.Collections.Generic;
using System.Linq;

namespace RatHub.Core;

/// <summary>
/// Which loose rat goes into which cage when the player presses Fill all cages. The rats with the fewest days left go
/// first, the same order the "add all" button in a cage uses, so the rats that would die soonest outside a
/// cage get the room. The cage the player picked fills first, then the rest in the order listed.
/// </summary>
public static class FillPlan
{
    public static IReadOnlyList<Move> Moves(IReadOnlyList<Cage> cages, IReadOnlyList<LooseRat> loose, long firstCageId = 0)
    {
        var rats = loose.Where(rat => rat.CanCage).OrderBy(rat => rat.Days).ThenBy(rat => rat.ItemId).ToList();
        var moves = new List<Move>();
        var next = 0;

        foreach (var cage in cages.OrderBy(cage => cage.Id == firstCageId ? 0 : 1))
        {
            for (var room = cage.Room; room > 0 && next < rats.Count; room--)
            {
                var rat = rats[next++];

                moves.Add(new Move(rat.ItemId, cage.Id, rat.IsInTrap));
            }
        }

        return moves;
    }
}

/// <summary>
/// A fill in progress: one move a frame, so a long fill never stalls the game. Each move is checked again by the game
/// side before it runs, since the player can move rats by hand while it goes.
/// </summary>
public sealed class FillRun
{
    private readonly Queue<Move> _moves = new();

    public bool HasWork => _moves.Count > 0;

    public int Left => _moves.Count;

    public int Put { get; private set; }

    public int Missed { get; private set; }

    public void Start(IEnumerable<Move> moves)
    {
        Clear();

        foreach (var move in moves) _moves.Enqueue(move);
    }

    public bool TryNext(out Move move) => _moves.TryDequeue(out move);

    /// <summary>The result of the move just taken. True once the last move is in.</summary>
    public bool Record(bool isPut)
    {
        if (isPut) Put++;
        else Missed++;

        return !HasWork;
    }

    public void Clear()
    {
        _moves.Clear();
        Put = 0;
        Missed = 0;
    }
}
