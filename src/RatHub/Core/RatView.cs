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
                json.WriteString("name", rat.Name);
                WriteIcon(json, rat.Icon);
                json.WriteNumber("days", Days(rat.Days));
                json.WriteNumber("max", Days(rat.MaxDays));
                json.WriteEndObject();
            }

            json.WriteEndArray();
            json.WriteEndObject();
        }

        json.WriteEndArray();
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
