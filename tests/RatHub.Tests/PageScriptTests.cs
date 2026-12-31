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
    public void Take_out_sends_the_cage_and_the_rat_it_showed()
    {
        var page = Opened();

        page.Click("panelButton('take','20|0|1|0.5')");

        Assert.Equal(new PageCommand[] { new PageCommand.Take(20, 0, 1, 0.5) }, page.Sent);
    }

    /// <summary>The next rat slides into the spot the first one left, so the second click would land on it.</summary>
    [Fact]
    public void A_double_click_takes_one_rat()
    {
        var page = Opened(new RatScene.Home(new[] { Cage(20, 2, InCage(0, 2f), InCage(1, 4f)) }, Array.Empty<LooseRat>()));

        page.ClickAt("panelButton('take','20|0|1|2')", 100, 100, atMs: 10_000);
        page.Status("Rat went to your bag.");
        page.SetData(RatView.For(new RatScene.Home(new[] { Cage(20, 2, InCage(0, 4f)) }, Array.Empty<LooseRat>()), 0));
        page.ClickAt("panelButton('take','20|0|1|4')", 101, 100, atMs: 10_200);

        Assert.Equal(new PageCommand[] { new PageCommand.Take(20, 0, 1, 2) }, page.Sent);

        page.ClickAt("panelButton('take','20|0|1|4')", 101, 100, atMs: 10_600);

        Assert.Equal(new PageCommand.Take(20, 0, 1, 4), page.Sent[^1]);
        Assert.Equal(2, page.Sent.Count);
    }

    [Fact]
    public void A_click_the_window_was_too_busy_for_does_not_block_the_next_one()
    {
        var page = Opened();

        page.ClickAt("panelButton('put','2|20')", 100, 100, atMs: 10_000);
        page.ClickAt("panelButton('put','3|20')", 100, 160, atMs: 10_100);
        page.Status("Rat went into Cage 20.");
        page.ClickAt("panelButton('put','3|20')", 100, 160, atMs: 10_300);

        Assert.Equal(new PageCommand[] { new PageCommand.Put(2, 20), new PageCommand.Put(3, 20) }, page.Sent);
    }

    [Fact]
    public void A_double_click_puts_in_one_rat_and_a_quick_click_on_another_still_counts()
    {
        var page = Opened();

        page.ClickAt("panelButton('put','2|20')", 100, 100, atMs: 10_000);
        page.Status("Rat went into Cage 20.");
        page.ClickAt("panelButton('put','3|20')", 100, 100, atMs: 10_200);
        page.Status("");
        page.ClickAt("panelButton('put','3|20')", 100, 160, atMs: 10_300);

        Assert.Equal(new PageCommand[] { new PageCommand.Put(2, 20), new PageCommand.Put(3, 20) }, page.Sent);
    }

    [Fact]
    public void One_press_at_a_time_until_the_plugin_answers()
    {
        var page = Opened();

        page.Click("panelButton('fill','20')");
        page.Click("panelButton('put','2|20')");
        page.Status("2 rats went into cages.");
        page.Click("panelButton('take','20|0|1|0.5')");

        Assert.Equal(new PageCommand[] { new PageCommand.Fill(20), new PageCommand.Take(20, 0, 1, 0.5) }, page.Sent);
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
        var page = Opened(new RatScene.NotReady("You are away from home."));

        Assert.Contains("You are away from home.", page.Text("panel().textContent"));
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

    private static RatScene.Home Working(CageWork work, params CagedRat[] rats) => new(new[] { Cage(10, 4, rats) with { Work = work } }, Array.Empty<LooseRat>());

    [Fact]
    public void A_running_cage_shows_its_power_food_and_bonuses()
    {
        var text = Opened(Working(Work(), InCage(0))).Text("panel().textContent");

        Assert.Contains("Generating", text);
        Assert.Contains("24.6 power / 10 min", text);
        Assert.Contains("6.2 per rat", text);
        Assert.Contains("Food for 3 days", text);
        Assert.Contains("40 satiety left", text);
        Assert.Contains("Eating: Oat (65%)", text);
        Assert.Contains("Cat at home: power +20%", text);
        Assert.Contains("Lifespan +50%", text);
        Assert.Contains("2.5 days left", text);
        Assert.Contains("3 empty spots", text);
    }

    [Fact]
    public void A_cage_waiting_for_a_blackout_says_what_it_would_make()
    {
        var text = Opened(Working(Work(CageStop.MainsOn), InCage(0))).Text("panel().textContent");

        Assert.Contains("Mains power is on", text);
        Assert.Contains("24.6 power / 10 min when running", text);
        Assert.Contains("0 power / 10 min", text);
    }

    [Fact]
    public void A_cage_out_of_food_and_a_dying_rat_are_counted_at_the_top()
    {
        var text = Opened(Working(Work(CageStop.NoFood, food: 0f, foodDays: 0f), InCage(0, 0.5f))).Text("document.querySelector('.ex-figs').textContent");

        Assert.Contains("1 cage has no food", text);
        Assert.Contains("1 rat has under a day left", text);
    }

    [Fact]
    public void A_dying_rat_outside_the_cages_is_counted_too()
    {
        var scene = new RatScene.Home(new[] { Cage(10, 4, InCage(0, 0.5f)) }, new[] { Loose(1, 0.3f), Loose(2, 1f) });

        Assert.Contains("2 rats have under a day left", Opened(scene).Text("document.querySelector('.ex-figs').textContent"));
    }

    [Fact]
    public void A_cage_with_a_little_food_left_does_not_say_it_has_none()
    {
        var text = Opened(Working(Work(food: 0.3f, foodDays: 0.1f), InCage(0))).Text("panel().textContent");

        Assert.DoesNotContain("No food", text);
        Assert.Contains("1 satiety left", text);
    }

    [Theory]
    [InlineData(47f, "47 hours left")]
    [InlineData(71f, "3 days left")]
    [InlineData(84f, "3.5 days left")]
    public void A_food_bonus_shows_the_time_it_really_has(float hours, string shown)
    {
        var work = Work() with { Feeds = new[] { new FeedBonus(FeedKind.Life, 50, hours) }, FoodDays = 9f };

        Assert.Contains(shown, Opened(Working(work, InCage(0, 5f, 20f))).Text("panel().textContent"));
    }

    [Fact]
    public void The_picked_cage_is_forgotten_when_the_game_ends()
    {
        var page = Opened();

        page.Click("panelButton('pick','30')");
        page.Close();
        page.Live(false, "");
        page.Live(true, "");
        page.Open(RatView.For(Home(), 0));

        Assert.Equal("2|20,3|20", Args(page, "put"));
    }

    [Fact]
    public void A_picked_cage_that_is_gone_hands_over_to_the_first_with_room()
    {
        var page = Opened();

        page.Click("panelButton('pick','30')");
        page.SetData(RatView.For(new RatScene.Home(new[] { Cage(20, 2) }, new[] { Loose(3, 6f) }), 0));

        Assert.Equal("3|20", Args(page, "put"));
    }

    [Theory]
    [InlineData(true, "10|0")]
    [InlineData(false, "10|1")]
    public void The_pet_switch_asks_for_the_other_way(bool canPetsPut, string args)
    {
        var page = Opened(Working(Work(canPetsPut: canPetsPut), InCage(0)));

        page.Click($"panelButton('pets','{args}')");

        Assert.Equal(new PageCommand[] { new PageCommand.Pets(10, !canPetsPut) }, page.Sent);
    }

    /// <summary>A refresh must not rebuild what is on screen: that is slow in the game and drops the scroll position.</summary>
    [Fact]
    public void A_refresh_keeps_the_cards_and_rows_it_already_drew()
    {
        var page = Opened();

        page.Run("var card = panelButton('pick','20'); var tile = panelButton('take','20|0|1|0.5'); var row = panelButton('put','3|20').parentElement;");
        page.SetData(RatView.For(new RatScene.Home(
            new[] { Cage(5, 2), Cage(20, 2, InCage(0, 0.4f)) },
            new[] { Loose(3, 5.9f, place: "Wardrobe") }), 0));

        Assert.True(page.Is("card === panelButton('pick','20') && tile === panelButton('take','20|0|1|0.4') && row === panelButton('put','3|5').parentElement"));
        Assert.Contains("0.4 of 10 days left", page.Text("tile.textContent"));
        Assert.Contains("5.9 days left, in Wardrobe", page.Text("row.textContent"));
        Assert.True(page.Is("panelButton('pick','10') === undefined"));
    }

    [Fact]
    public void Coming_home_brings_the_cages_back()
    {
        var page = Opened(new RatScene.NotReady("You are away from home."));

        page.SetData(RatView.For(Home(), 0));

        Assert.Equal("2|20,3|20", Args(page, "put"));
        Assert.DoesNotContain("You are away from home.", page.Text("panel().textContent"));
    }
}
