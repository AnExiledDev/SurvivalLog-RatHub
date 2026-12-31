using RatHub.Core;
using Xunit;
using static RatHub.Tests.Scenes;

namespace RatHub.Tests;

/// <summary>A rat that dies or is stolen moves every rat after it one slot down before the window shows it.</summary>
public class RatPickTests
{
    [Fact]
    public void The_rat_in_the_slot_it_was_shown_in_is_taken()
    {
        var rats = new[] { InCage(0, 2f), InCage(1, 4f), InCage(2, 6f) };

        Assert.Equal(1, RatPick.Find(rats, new PageCommand.Take(20, 1, 1, 4))?.Slot);
    }

    [Fact]
    public void A_rat_that_moved_down_a_slot_is_still_the_one_taken()
    {
        var rats = new[] { InCage(0, 4f), InCage(1, 6f) };

        Assert.Equal(0, RatPick.Find(rats, new PageCommand.Take(20, 1, 1, 4))?.Slot);
    }

    [Fact]
    public void A_rat_that_is_gone_is_not_swapped_for_another()
    {
        var rats = new[] { InCage(0, 2f), InCage(1, 6f) };

        Assert.Null(RatPick.Find(rats, new PageCommand.Take(20, 1, 1, 4)));
    }

    [Fact]
    public void A_rat_with_a_little_longer_to_live_is_not_taken_for_one_that_died()
    {
        Assert.Null(RatPick.Find(new[] { InCage(0, 0.2f) }, new PageCommand.Take(20, 0, 1, 0.1)));
    }

    [Fact]
    public void A_rat_of_another_kind_with_the_same_days_is_left_alone()
    {
        Assert.Null(RatPick.Find(new[] { InCage(0, 4f) }, new PageCommand.Take(20, 0, 2, 4)));
    }

    [Fact]
    public void Time_that_passed_since_the_window_was_drawn_does_not_lose_the_rat()
    {
        Assert.Equal(0, RatPick.Find(new[] { InCage(0, 3.85f) }, new PageCommand.Take(20, 0, 1, 4))?.Slot);
    }

    [Fact]
    public void Of_rats_that_look_the_same_the_one_in_the_clicked_slot_is_taken()
    {
        Assert.Equal(1, RatPick.Find(new[] { InCage(0, 4f), InCage(1, 4f) }, new PageCommand.Take(20, 1, 1, 4))?.Slot);
    }
}
