using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace RatHub.Core;

/// <summary>
/// The JSON the window draws: every cage at home with its rats, and every loose rat sorted by days left. Days are
/// rounded to one place, so the view only changes when a number on screen does.
/// </summary>
public static class RatView
{
    /// <param name="filling">Rats still to move in a Fill all cages press, 0 when none is running.</param>
    public static string For(RatScene scene, int filling) => Write(json =>
    {
        switch (scene)
        {
            case RatScene.Home home:
                json.WriteBoolean("game", true);
                json.WriteBoolean("home", true);
                json.WriteNumber("filling", filling);
                WriteCages(json, home);
                WriteLoose(json, home);
                break;
            case RatScene.NotReady notReady:
                json.WriteBoolean("game", true);
                json.WriteBoolean("home", false);
                json.WriteString("note", notReady.Reason);
                break;
            default:
                json.WriteBoolean("game", false);
                json.WriteBoolean("home", false);
                break;
        }
    });

    /// <summary>Days on screen: one decimal place, never below 0.</summary>
    public static double Days(float days) => Math.Round(Math.Max(0d, days), 1, MidpointRounding.AwayFromZero);

    /// <summary>A whole number, and 0 only when the cage has no food left at all.</summary>
    private static double Satiety(float food) => food <= 0f ? 0d : Math.Max(1d, Math.Round(food));

    private static void WriteCages(Utf8JsonWriter json, RatScene.Home home)
    {
        json.WriteStartArray("cages");

        foreach (var cage in home.Cages)
        {
            json.WriteStartObject();
            json.WriteNumber("id", cage.Id);
            json.WriteString("name", cage.Name);
            json.WriteNumber("slots", cage.Slots);
            json.WriteStartArray("rats");

            foreach (var rat in cage.Rats.OrderBy(rat => rat.Slot))
            {
                json.WriteStartObject();
                json.WriteNumber("slot", rat.Slot);
                json.WriteNumber("kind", rat.ConfigId);
                json.WriteString("name", rat.Name);
                WriteIcon(json, rat.Icon);
                json.WriteNumber("days", Days(rat.Days));
                json.WriteNumber("max", Days(rat.MaxDays));
                json.WriteEndObject();
            }

            json.WriteEndArray();
            WriteIcon(json, cage.Icon);

            if (cage.Work != null) WriteWork(json, cage.Work);

            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    /// <summary>
    /// Everything is rounded to what the window shows, so a refresh where only a hidden decimal moved sends nothing.
    /// </summary>
    private static void WriteWork(Utf8JsonWriter json, CageWork work)
    {
        json.WriteNumber("stop", (int)work.Stop);
        json.WriteNumber("power", Days(work.Power));
        json.WriteNumber("each", Days(work.PerRat));
        json.WriteNumber("food", Satiety(work.Food));
        json.WriteNumber("foodDays", Days(work.FoodDays));

        if (work.Eating != null)
        {
            json.WriteStartObject("eating");
            json.WriteString("name", work.Eating.Name);
            WriteIcon(json, work.Eating.Icon);
            json.WriteNumber("left", Math.Round(Math.Clamp(work.Eating.Left, 0f, 1f) * 20) / 20);
            json.WriteEndObject();
        }

        json.WriteNumber("cat", work.CatPercent);
        json.WriteBoolean("catHere", work.IsCatWatching);
        json.WriteStartArray("feeds");

        foreach (var feed in work.Feeds)
        {
            json.WriteStartObject();
            json.WriteNumber("kind", (int)feed.Kind);
            json.WriteNumber("percent", feed.Percent);
            json.WriteNumber("hours", Math.Ceiling(feed.Hours));
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteBoolean("hasPet", work.HasPet);
        json.WriteBoolean("pets", work.CanPetsPut);
    }

    private static void WriteLoose(Utf8JsonWriter json, RatScene.Home home)
    {
        json.WriteStartArray("loose");

        foreach (var rat in home.Loose.OrderBy(rat => rat.Days).ThenBy(rat => rat.ItemId))
        {
            json.WriteStartObject();
            json.WriteNumber("id", rat.ItemId);
            json.WriteString("name", rat.Name);
            WriteIcon(json, rat.Icon);
            json.WriteNumber("days", Days(rat.Days));
            json.WriteString("place", rat.Place);
            json.WriteBoolean("ok", rat.CanCage);
            json.WriteEndObject();
        }

        json.WriteEndArray();
    }

    private static void WriteIcon(Utf8JsonWriter json, string? icon)
    {
        if (icon == null) json.WriteNull("icon");
        else json.WriteString("icon", icon);
    }

    private static string Write(Action<Utf8JsonWriter> body)
    {
        using var stream = new MemoryStream();

        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            body(json);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length);
    }
}
