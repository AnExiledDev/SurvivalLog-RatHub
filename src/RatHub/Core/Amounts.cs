using System;

namespace RatHub.Core;

/// <summary>A multiplier setting kept in its range. 1 is the default amount.</summary>
public readonly record struct Multiplier(float Value, float Requested)
{
    public static readonly Multiplier Game = new(1f, 1f);

    public bool IsGameAmount => Value == 1f;

    /// <summary>A value out of range, or one that is not a number, falls back to 1 and says so.</summary>
    public bool IsRejected => Value != Requested;

    public static Multiplier From(float requested, float least, float most) =>
        float.IsFinite(requested) && requested >= least && requested <= most ? new Multiplier(requested, requested) : new Multiplier(1f, requested);
}

/// <summary>
/// A table value the mod writes: what the game shipped and what the mod wrote. The game's value is read once and
/// kept, so a second write scales the game's value again rather than the mod's last one.
/// </summary>
public readonly record struct TableValue(float Game, float Written)
{
    /// <summary>
    /// The game's number for a field: the one kept from the first read while the field still holds what the mod wrote,
    /// otherwise what it holds now (the game built a new table).
    /// </summary>
    public static float GameOf(float current, TableValue? last) => last is { } written && current == written.Written ? written.Game : current;

    public static TableValue Next(float current, TableValue? last, float wanted) => new(GameOf(current, last), wanted);

    public static TableValue Scaled(float current, TableValue? last, Multiplier multiplier)
    {
        var game = GameOf(current, last);

        return new TableValue(game, multiplier.IsGameAmount ? game : game * multiplier.Value);
    }
}

/// <summary>The four cage sizes and how many rats each holds, by the game's electrical row for that size.</summary>
public readonly record struct CageSizes(int Small, int Medium, int Large, int ExtraLarge)
{
    public const int SmallRow = 12;
    public const int MediumRow = 13;
    public const int LargeRow = 14;
    public const int ExtraLargeRow = 17;

    public const int Most = 32;

    /// <summary>What the game ships.</summary>
    public static readonly CageSizes Game = new(2, 4, 8, 16);

    /// <summary>The rats a cage of this electrical row holds, or null for a row that is not one of the four sizes.</summary>
    public int? For(int electricalRow) => electricalRow switch
    {
        SmallRow => Small,
        MediumRow => Medium,
        LargeRow => Large,
        ExtraLargeRow => ExtraLarge,
        _ => null,
    };

    /// <summary>
    /// The slots a placed cage gets: the setting, but never fewer than the rats already in it, so a smaller setting
    /// never drops a rat. The game only checks the count when a rat goes in.
    /// </summary>
    public static int Slots(int wanted, int ratsInside) => Math.Max(Math.Max(1, wanted), ratsInside);
}

/// <summary>How the lifespan setting stretches a caged rat's time.</summary>
public static class Lifespan
{
    public const float SecondsPerDay = 86400f;

    /// <summary>Seconds taken off a caged rat's life at each tick, from the game's tick and the lifespan setting.</summary>
    public static float Tick(float gameTick, Multiplier lifespan) => lifespan.IsGameAmount ? gameTick : gameTick / lifespan.Value;

    /// <summary>The cage life factor for a cage with no life bonus.</summary>
    public const float NoCageBonus = 1f;

    /// <summary>
    /// How much longer rats live in a cage: 1 plus the life bonus the game gives that cage (RatCageEnhanceRules
    /// .LifeExtendSum). The game ages caged rats slower by this factor and shows their days times it. A negative bonus
    /// or one that is not a number counts as no bonus.
    /// </summary>
    public static float CageBonus(float lifeExtend) => float.IsFinite(lifeExtend) && lifeExtend > 0f ? NoCageBonus + lifeExtend : NoCageBonus;

    /// <summary>Days a caged rat has left at the setting, from the seconds the game keeps for it and its cage's life bonus.</summary>
    public static float CagedDays(float remainSeconds, Multiplier lifespan, float cageBonus) => Math.Max(0f, remainSeconds) / SecondsPerDay * lifespan.Value * cageBonus;

    /// <summary>The days a rat of this kind lives in this cage at the setting.</summary>
    public static float CagedMaxDays(int lifeDays, Multiplier lifespan, float cageBonus) => lifeDays * lifespan.Value * cageBonus;

    /// <summary>
    /// Days a loose rat has left, the way the game counts it when the rat goes into a cage: the hours until it expires,
    /// times its time scale (1 when it has none).
    /// </summary>
    public static float LooseDays(int startHour, int hoursLeft, int nowHour, float timeScale) =>
        Math.Max(0, startHour + hoursLeft - nowHour) * (timeScale > 0f ? timeScale : 1f) / 24f;
}
