using RatHub.Core;
using Xunit;

namespace RatHub.Tests;

public class AmountTests
{
    private static readonly Multiplier Double = Multiplier.From(2f, 0.25f, 10f);

    [Fact]
    public void A_multiplier_out_of_range_falls_back_to_the_game_amount()
    {
        Assert.Equal(2f, Double.Value);
        Assert.False(Double.IsRejected);
        Assert.Equal(1f, Multiplier.From(50f, 0.25f, 10f).Value);
        Assert.True(Multiplier.From(50f, 0.25f, 10f).IsRejected);
        Assert.True(Multiplier.From(float.NaN, 0.25f, 10f).IsGameAmount);
    }

    [Fact]
    public void Scaling_twice_scales_the_game_value_and_not_the_last_write()
    {
        var first = TableValue.Scaled(0.0868f, null, Double);
        var second = TableValue.Scaled(first.Written, first, Multiplier.From(3f, 0.1f, 10f));

        Assert.Equal(0.0868f * 2f, first.Written, 5);
        Assert.Equal(0.0868f, second.Game, 5);
        Assert.Equal(0.0868f * 3f, second.Written, 5);
    }

    [Fact]
    public void A_table_the_game_built_again_is_read_as_the_game_value()
    {
        var first = TableValue.Next(6f, null, 10f);

        // The game rebuilt its table with 6 again, so 6 is the game's number, not the 10 the mod wrote.
        Assert.Equal(6f, TableValue.GameOf(6f, first));
        Assert.Equal(6f, TableValue.GameOf(10f, first));
        Assert.Equal(8f, TableValue.GameOf(8f, first));
    }

    [Fact]
    public void Putting_the_game_amount_back_writes_the_game_value()
    {
        var first = TableValue.Scaled(0.0868f, null, Double);
        var back = TableValue.Scaled(first.Written, first, Multiplier.Game);

        Assert.Equal(0.0868f, back.Written, 5);
    }

    [Fact]
    public void The_cage_sizes_start_at_the_game_values()
    {
        Assert.Equal(2, CageSizes.Game.For(CageSizes.SmallRow));
        Assert.Equal(4, CageSizes.Game.For(CageSizes.MediumRow));
        Assert.Equal(8, CageSizes.Game.For(CageSizes.LargeRow));
        Assert.Equal(16, CageSizes.Game.For(CageSizes.ExtraLargeRow));
        Assert.Null(CageSizes.Game.For(15));
    }

    [Fact]
    public void A_smaller_cage_setting_never_drops_a_rat()
    {
        Assert.Equal(5, CageSizes.Slots(2, 5));
        Assert.Equal(8, CageSizes.Slots(8, 5));
        Assert.Equal(1, CageSizes.Slots(0, 0));
    }

    [Fact]
    public void A_longer_lifespan_slows_the_aging_and_shows_more_days()
    {
        Assert.Equal(300f, Lifespan.Tick(600f, Double));
        Assert.Equal(600f, Lifespan.Tick(600f, Multiplier.Game));
        Assert.Equal(10f, Lifespan.CagedDays(5f * Lifespan.SecondsPerDay, Double), 3);
        Assert.Equal(0f, Lifespan.CagedDays(-100f, Double));
    }

    [Fact]
    public void A_loose_rat_counts_down_in_game_hours_times_its_time_scale()
    {
        Assert.Equal(2f, Lifespan.LooseDays(startHour: 100, hoursLeft: 240, nowHour: 292, timeScale: 1f), 3);
        Assert.Equal(4f, Lifespan.LooseDays(100, 240, 292, 2f), 3);
        Assert.Equal(2f, Lifespan.LooseDays(100, 240, 292, 0f), 3);
        Assert.Equal(0f, Lifespan.LooseDays(100, 240, 400, 1f));
    }

    [Fact]
    public void Two_cages_of_one_size_get_a_number_each()
    {
        var names = CageNames.Numbered(new[] { "Small Rat Cage", "Large Rat Cage", "Small Rat Cage" });

        Assert.Equal(new[] { "Small Rat Cage 1", "Large Rat Cage", "Small Rat Cage 2" }, names);
    }
}
