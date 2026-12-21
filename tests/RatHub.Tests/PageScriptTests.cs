using RatHub.Core;
using Xunit;
using static RatHub.Tests.Scenes;

namespace RatHub.Tests;

/// <summary>The window and the HUD button as the player uses them, driven through page.js in Jint.</summary>
public class PageScriptTests
{
    // Cage 10 is full, cage 20 has one rat and room for one more, cage 30 is empty. Rat 1 is partially eaten.
    private static RatScene.Home Home() => new(
        new[] { Cage(10, 1, InCage(0)), Cage(20, 2, InCage(0, 0.5f)), Cage(30, 4) },
        new[] { Loose(1, 1f, canCage: false), Loose(2, 3f), Loose(3, 6f, place: "Wardrobe") });

    private static PageScript Opened(RatScene? scene = null, int filling = 0)
    {
        var page = new PageScript();

        page.Open(RatView.For(scene ?? Home(), filling));

        return page;
    }

    private static string Args(PageScript page, string action) =>
        page.Text($"panelButtons('{action}').map(function (n) {{ return n.getAttribute('data-args'); }}).join(',')");

    [Fact]
    public void Put_in_cage_goes_to_the_first_cage_with_room_until_the_player_picks_another()
    {
        var page = Opened();

        Assert.Equal("2|20,3|20", Args(page, "put"));

        page.Click("panelButton('pick','30')");

        Assert.Equal("2|30,3|30", Args(page, "put"));
        Assert.Contains("Cage 30", page.Text("panel().textContent"));
    }

    [Fact]
    public void A_picked_cage_that_fills_up_hands_over_to_the_next_with_room()
    {
        var page = Opened();

        page.Click("panelButton('pick','20')");
        page.SetData(RatView.For(new RatScene.Home(
            new[] { Cage(10, 1, InCage(0)), Cage(20, 2, InCage(0), InCage(1)), Cage(30, 4) },
            new[] { Loose(3, 6f) }), 0));

        Assert.Equal("3|30", Args(page, "put"));
    }

    [Fact]
    public void Fill_all_cages_starts_with_the_cage_the_player_picked()
    {
        var page = Opened();

        page.Click("panelButton('pick','30')");
        page.Click("panelButton('fill','30')");

        Assert.Equal(new PageCommand[] { new PageCommand.Fill(30) }, page.Sent);
    }

    [Fact]
    public void Clicking_put_sends_the_rat_and_the_cage()
    {
        var page = Opened();

        page.Click("panelButton('put','2|20')");

        Assert.Equal(new PageCommand[] { new PageCommand.Put(2, 20) }, page.Sent);
    }

    [Fact]
    public void A_rat_the_game_would_refuse_has_no_put_button()
    {
        var page = Opened();

        Assert.DoesNotContain("1|", Args(page, "put"));
        Assert.Contains("Can't go in a cage", page.Text("panel().textContent"));
    }

    [Fact]
    public void Take_out_sends_the_cage_and_slot()
    {
        var page = Opened();

        page.Click("panelButton('take','20|0')");

        Assert.Equal(new PageCommand[] { new PageCommand.Take(20, 0) }, page.Sent);
    }

    [Fact]
    public void One_press_at_a_time_until_the_plugin_answers()
    {
        var page = Opened();

        page.Click("panelButton('fill','20')");
        page.Click("panelButton('put','2|20')");
        page.Status("2 rats went into cages.");
        page.Click("panelButton('take','20|0')");

        Assert.Equal(new PageCommand[] { new PageCommand.Fill(20), new PageCommand.Take(20, 0) }, page.Sent);
    }

    [Fact]
    public void Fill_is_greyed_while_a_fill_runs_and_when_every_cage_is_full()
    {
        Assert.True(Opened(filling: 2).Is("panelButton('fill').disabled"));
        Assert.Contains("2 to go", Opened(filling: 2).Text("panel().textContent"));

        var full = Opened(new RatScene.Home(new[] { Cage(10, 1, InCage(0)) }, new[] { Loose(2, 3f) }));

        Assert.True(full.Is("panelButton('fill').disabled"));
        Assert.True(full.Is("panelButton('put','2|10') === undefined"));
        Assert.Contains("Every cage is full.", full.Text("panel().textContent"));
    }

    [Fact]
    public void Days_left_show_with_the_cage_count()
    {
        var text = Opened().Text("panel().textContent");

        Assert.Contains("1 of 1 rat", text);
        Assert.DoesNotContain("1 of 1 rats", text);
        Assert.Contains("1 of 2 rats", text);
        Assert.Contains("0.5 of 10 days left", text);
        Assert.Contains("6 days left, in Wardrobe", text);
    }

    /// <summary>A day and a half is more than one day, and a rat that only lives one day has "1 of 1 day" left.</summary>
    [Fact]
    public void Days_with_a_decimal_and_a_one_day_life_read_right()
    {
        var text = Opened(new RatScene.Home(new[] { Cage(10, 2, InCage(0, 1f, 1f)) }, new[] { Loose(2, 1.5f) })).Text("panel().textContent");

        Assert.Contains("1 of 1 day left", text);
        Assert.Contains("1.5 days left, in your bag", text);
    }

    [Fact]
    public void One_day_left_reads_as_one_day()
    {
        var text = Opened().Text("panel().textContent");

        Assert.Contains("1 day left, in your bag", text);
        Assert.Contains("3 days left, in your bag", text);
    }

    [Fact]
    public void Away_from_home_shows_the_reason_and_no_buttons()
    {
        var page = Opened(new RatScene.NotReady("you are away from home"));

        Assert.Contains("you are away from home", page.Text("panel().textContent"));
        Assert.True(page.Is("panelButton('fill') === undefined"));
    }

    [Fact]
    public void The_hud_button_shows_only_in_a_game_and_opens_the_window()
    {
        var page = new PageScript();

        Assert.True(page.HasSaidReady);

        page.OpenHud();
        page.Poll();
        page.Live(true, "");

        Assert.True(page.Is("hudButton()"));

        page.Click("hudButton()");

        Assert.Equal(new PageCommand[] { new PageCommand.Toggle() }, page.Sent);
    }

    [Fact]
    public void The_footer_names_the_key_when_one_is_set()
    {
        var page = Opened();

        Assert.Contains("Esc closes the window", page.Text("panel().textContent"));

        page.Live(true, "F7");

        Assert.Contains("F7 or Esc closes the window", page.Text("panel().textContent"));
    }

    [Fact]
    public void Close_sends_close_without_holding_the_buttons()
    {
        var page = Opened();

        page.Click("panelButton('close')");
        page.Click("panelButton('fill','20')");

        Assert.Equal(new PageCommand[] { new PageCommand.Close(), new PageCommand.Fill(20) }, page.Sent);
    }
}
