using System.Globalization;

namespace RatHub.Core;

/// <summary>
/// What the page script asks for. It sends "slmod|rathub|" followed by a verb and its arguments; anything else parses
/// to Unknown so it is logged and never acted on.
/// </summary>
public abstract record PageCommand
{
    public const string Prefix = "slmod|rathub|";

    private PageCommand()
    {
    }

    /// <summary>The HUD button was clicked: open the window, or close it when it is open.</summary>
    public sealed record Toggle : PageCommand;

    public sealed record Close : PageCommand;

    /// <summary>
    /// Fill every cage with room from the loose rats, the ones with the fewest days left first, starting with the cage
    /// the player picked (0 for none).
    /// </summary>
    public sealed record Fill(long FirstCageId) : PageCommand;

    /// <summary>Put one loose rat (an item id) into one cage (a furniture id).</summary>
    public sealed record Put(long ItemId, long CageId) : PageCommand;

    /// <summary>
    /// Take a rat out of a cage to the bag. The slot is where the window last showed it; its kind and days left tell it
    /// from another rat that has moved into that slot since.
    /// </summary>
    public sealed record Take(long CageId, int Slot, int ConfigId, double Days) : PageCommand;

    /// <summary>Let pets put rats in a cage, or stop them.</summary>
    public sealed record Pets(long CageId, bool IsAllowed) : PageCommand;

    /// <summary>The page script just installed itself.</summary>
    public sealed record Ready : PageCommand;

    /// <summary>The page found its script missing and asks for it again.</summary>
    public sealed record NoScript : PageCommand;

    /// <summary>The page lost what it last drew and asks for the view again.</summary>
    public sealed record Resend : PageCommand;

    /// <summary>A line the page wants in the log.</summary>
    public sealed record Note(string Text) : PageCommand;

    public sealed record Unknown(string Text) : PageCommand;

    public static PageCommand Parse(string message)
    {
        if (message == null || !message.StartsWith(Prefix)) return new Unknown(message ?? "");

        var body = message.Substring(Prefix.Length);

        if (body.StartsWith("diag|")) return new Note(body.Substring("diag|".Length));

        var parts = body.Split('|');

        return (parts[0], parts.Length) switch
        {
            ("toggle", 1) => new Toggle(),
            ("close", 1) => new Close(),
            ("fill", 1) => new Fill(0),
            ("fill", 2) when TryId(parts[1], out var first) => new Fill(first),
            ("put", 3) when TryId(parts[1], out var item) && TryId(parts[2], out var cage) => new Put(item, cage),
            ("take", 5) when TryId(parts[1], out var cage) && TryCount(parts[2], out var slot) && TryCount(parts[3], out var kind) && TryDays(parts[4], out var days) => new Take(cage, slot, kind, days),
            ("pets", 3) when TryId(parts[1], out var cage) && parts[2] is "0" or "1" => new Pets(cage, parts[2] == "1"),
            ("ready", 1) => new Ready(),
            ("noscript", 1) => new NoScript(),
            ("resend", 1) => new Resend(),
            _ => new Unknown(body),
        };
    }

    private static bool TryId(string text, out long id) => long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;

    private static bool TryCount(string text, out int count) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out count);

    private static bool TryDays(string text, out double days) => double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out days);
}
