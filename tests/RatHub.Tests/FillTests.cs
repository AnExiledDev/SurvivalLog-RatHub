using RatHub.Core;
using Xunit;
using static RatHub.Tests.Scenes;

namespace RatHub.Tests;

public class FillTests
{
    [Fact]
    public void The_rats_closest_to_dying_get_the_room_first()
    {
        var cages = new[] { Cage(10, 2, InCage(0)), Cage(20, 2) };
        var loose = new[] { Loose(1, 8f), Loose(2, 1.5f), Loose(3, 4f), Loose(4, 0.5f) };

        var moves = FillPlan.Moves(cages, loose);

        Assert.Equal(new[] { new Move(4, 10), new Move(2, 20), new Move(3, 20) }, moves);
    }

    [Fact]
    public void The_picked_cage_fills_before_the_others()
    {
        var cages = new[] { Cage(10, 2), Cage(20, 2) };
        var loose = new[] { Loose(1, 1f), Loose(2, 2f), Loose(3, 3f) };

        var moves = FillPlan.Moves(cages, loose, firstCageId: 20);

        Assert.Equal(new[] { new Move(1, 20), new Move(2, 20), new Move(3, 10) }, moves);
    }

    [Fact]
    public void A_rat_the_game_would_refuse_is_left_out()
    {
        var moves = FillPlan.Moves(new[] { Cage(10, 4) }, new[] { Loose(1, 1f, canCage: false), Loose(2, 3f) });

        Assert.Equal(new[] { new Move(2, 10) }, moves);
    }

    [Fact]
    public void Full_cages_and_no_rats_give_nothing_to_do()
    {
        Assert.Empty(FillPlan.Moves(new[] { Cage(10, 1, InCage(0)) }, new[] { Loose(1, 1f) }));
        Assert.Empty(FillPlan.Moves(new[] { Cage(10, 4) }, Array.Empty<LooseRat>()));
    }

    [Fact]
    public void A_cage_set_smaller_than_the_rats_in_it_has_no_room()
    {
        Assert.Equal(0, Cage(10, 1, InCage(0), InCage(1)).Room);
    }

    [Fact]
    public void A_rat_in_a_trap_goes_in_too_and_the_move_says_where_it_was()
    {
        var moves = FillPlan.Moves(new[] { Cage(10, 2) }, new[] { Loose(1, 5f), Loose(2, 3f) with { IsInTrap = true } });

        Assert.Equal(new[] { new Move(2, 10, IsFromTrap: true), new Move(1, 10) }, moves);
    }

    [Fact]
    public void A_fill_runs_one_move_at_a_time_and_counts_how_it_went()
    {
        var run = new FillRun();

        run.Start(new[] { new Move(1, 10), new Move(2, 10), new Move(3, 10) });

        Assert.Equal(3, run.Left);
        Assert.True(run.TryNext(out var first));
        Assert.Equal(new Move(1, 10), first);
        Assert.False(run.Record(isPut: true));
        Assert.True(run.TryNext(out _));
        Assert.False(run.Record(isPut: false));
        Assert.True(run.TryNext(out _));
        Assert.True(run.Record(isPut: true));
        Assert.Equal(2, run.Put);
        Assert.Equal(1, run.Missed);
        Assert.False(run.TryNext(out _));
    }

    [Fact]
    public void Starting_again_forgets_the_last_fill()
    {
        var run = new FillRun();

        run.Start(new[] { new Move(1, 10), new Move(2, 10) });
        run.TryNext(out _);
        run.Record(isPut: true);
        run.Start(new[] { new Move(5, 10) });

        Assert.Equal(1, run.Left);
        Assert.Equal(0, run.Put);
    }
}
