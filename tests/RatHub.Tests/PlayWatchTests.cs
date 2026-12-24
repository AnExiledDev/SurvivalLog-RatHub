using RatHub.Core;
using Xunit;

namespace RatHub.Tests;

public sealed class PlayWatchTests
{
    [Fact]
    public void Asks_nothing_at_the_main_menu()
    {
        var watch = new PlayWatch(canSeeStarts: true);

        Assert.False(watch.IsDue(0f));
        Assert.False(watch.IsDue(100f));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Asks_once_after_a_start_that_gets_an_answer(bool isLive)
    {
        var watch = new PlayWatch(canSeeStarts: true);

        watch.Started();
        Assert.True(watch.IsDue(5f));
        watch.Answer(isLive);

        Assert.Equal(isLive, watch.IsLive);
        Assert.False(watch.IsDue(5.1f));
        Assert.False(watch.IsDue(500f));
    }

    [Fact]
    public void Asks_again_a_second_later_while_the_world_is_not_up()
    {
        var watch = new PlayWatch(canSeeStarts: true);

        watch.Started();
        Assert.True(watch.IsDue(5f));
        watch.Answer(null);

        Assert.False(watch.IsDue(5.5f));
        Assert.True(watch.IsDue(6f));
        watch.Answer(true);
        Assert.True(watch.IsLive);
        Assert.False(watch.IsDue(7f));
    }

    [Fact]
    public void A_new_start_is_asked_about_at_once()
    {
        var watch = new PlayWatch(canSeeStarts: true);

        watch.Started();
        watch.IsDue(5f);
        watch.Answer(true);
        watch.Started();

        Assert.True(watch.IsDue(5.1f));
    }

    [Fact]
    public void Going_back_to_the_menu_ends_play_and_stops_the_asking()
    {
        var watch = new PlayWatch(canSeeStarts: true);

        watch.Started();
        watch.IsDue(5f);
        watch.Answer(true);
        watch.Started();
        watch.Ended();

        Assert.False(watch.IsLive);
        Assert.False(watch.IsDue(100f));
    }

    [Fact]
    public void Keeps_asking_once_a_second_when_starts_cannot_be_seen()
    {
        var watch = new PlayWatch(canSeeStarts: false);

        Assert.True(watch.IsDue(0f));
        watch.Answer(false);
        Assert.False(watch.IsDue(0.5f));
        Assert.True(watch.IsDue(1f));
        watch.Answer(true);
        Assert.True(watch.IsLive);
        watch.Ended();
        Assert.True(watch.IsDue(2f));
    }
}
