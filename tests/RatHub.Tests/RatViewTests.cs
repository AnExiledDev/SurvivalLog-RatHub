using System.Text.Json;
using RatHub.Core;
using Xunit;
using static RatHub.Tests.Scenes;

namespace RatHub.Tests;

public class RatViewTests
{
    private static JsonElement View(RatScene scene, int filling = 0) => JsonDocument.Parse(RatView.For(scene, filling)).RootElement;

    [Fact]
    public void A_home_lists_the_cages_and_the_loose_rats_closest_to_dying_first()
    {
        var home = new RatScene.Home(
            new[] { Cage(10, 4, InCage(1, 3.26f, 14f, "Gray Rat"), InCage(0, 9.04f, 10f)) },
            new[] { Loose(5, 2f), Loose(3, 0.44f, canCage: false, place: "Wardrobe"), Loose(4, 2f) });

        var view = View(home, filling: 2);
        var cage = view.GetProperty("cages")[0];
        var rats = cage.GetProperty("rats");
        var loose = view.GetProperty("loose");

        Assert.True(view.GetProperty("home").GetBoolean());
        Assert.Equal(2, view.GetProperty("filling").GetInt32());
        Assert.Equal(4, cage.GetProperty("slots").GetInt32());
        Assert.Equal(0, rats[0].GetProperty("slot").GetInt32());
        Assert.Equal(3.3, rats[1].GetProperty("days").GetDouble());
        Assert.Equal(14, rats[1].GetProperty("max").GetDouble());
        Assert.Equal(new long[] { 3, 4, 5 }, loose.EnumerateArray().Select(rat => rat.GetProperty("id").GetInt64()));
        Assert.False(loose[0].GetProperty("ok").GetBoolean());
        Assert.Equal("Wardrobe", loose[0].GetProperty("place").GetString());
        Assert.Equal(0.4, loose[0].GetProperty("days").GetDouble());
    }

    [Fact]
    public void Away_from_home_the_window_shows_why()
    {
        var view = View(new RatScene.NotReady("you are away from home"));

        Assert.True(view.GetProperty("game").GetBoolean());
        Assert.False(view.GetProperty("home").GetBoolean());
        Assert.Equal("you are away from home", view.GetProperty("note").GetString());
    }

    [Fact]
    public void With_no_game_the_window_has_nothing_to_show()
    {
        Assert.False(View(new RatScene.NoGame()).GetProperty("game").GetBoolean());
    }

    [Fact]
    public void Days_never_show_below_zero()
    {
        Assert.Equal(0d, RatView.Days(-3f));
        Assert.Equal(1.5d, RatView.Days(1.45f + 0.001f));
    }
}
