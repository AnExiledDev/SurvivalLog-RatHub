using System;
using System.Collections.Generic;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using RatHub.Core;

namespace RatHub.Adapters;

/// <summary>
/// Writes the cage settings into the game's electrical table (Config_FurnitureElectrical). A cage copies its row's
/// Capacity, BasePower and FuelRate when it is placed or loaded (RatCageComponent.OnInit), so cages placed after a
/// write pick the numbers up on their own; cages already standing get them written straight in. The table is built
/// once when the game starts, so it is tried every two seconds until it has loaded, then again only when a setting
/// changes. Each number is reported to Mod Manager, and a number set back to the game's value counts as restored.
/// </summary>
internal sealed class CageTuning
{
    private const float CheckSeconds = 2f;
    private const int CageType = 6;
    private const float GamePower = 6f;
    private const float MostPower = 100f;

    private readonly Action<string> _log;
    private readonly Dictionary<(int Row, string Field), TableValue> _written = new();
    private float _power = GamePower;
    private Multiplier _food = Multiplier.Game;
    private CageSizes _sizes = CageSizes.Game;
    private float _nextCheckAt;
    private bool _isWritten;
    private bool _hasReportedFailure;

    public CageTuning(Action<string> log)
    {
        _log = log;
    }

    /// <summary>Called on the main thread at start and after each change of a cage setting.</summary>
    public void Use(float powerPerRat, Multiplier foodUse, CageSizes sizes)
    {
        _power = float.IsFinite(powerPerRat) && powerPerRat >= 0f && powerPerRat <= MostPower ? powerPerRat : GamePower;
        _food = foodUse;
        _sizes = sizes;
        _isWritten = false;
        _nextCheckAt = 0f;
    }

    public void Tick(float now)
    {
        if (_isWritten || now < _nextCheckAt) return;

        _nextCheckAt = now + CheckSeconds;

        try
        {
            _isWritten = Write();
        }
        catch (Exception ex)
        {
            if (_hasReportedFailure) return;

            _hasReportedFailure = true;
            _log($"writing the rat cage table failed, cages keep the game's numbers (logged once): {ex}");
        }
    }

    /// <summary>
    /// Copies a cage's row onto the cage the way the game does when it is placed, but never gives it fewer slots than
    /// the rats already in it. A smaller size setting stops new rats going in and never drops one.
    /// </summary>
    public static void Apply(RatCageComponent component)
    {
        var row = GameSingleton.Existing<ConfigManager>()?.Get_Config_FurnitureElectrical(component.ElectricalFurnitureId);

        if (row == null) return;

        component._MaxMouseSlots_k__BackingField = CageSizes.Slots((int)row._Capacity_k__BackingField, GameRats.MouseCount(component));
        component._PerMousePower_k__BackingField = row._BasePower_k__BackingField;
        component._PerMouseFoodRate_k__BackingField = row._FuelRate_k__BackingField;
    }

    /// <summary>True when the table holds the settings, false while the table is not loaded.</summary>
    private bool Write()
    {
        var rows = GameSingleton.Existing<ConfigManager>()?._Config_FurnitureElectrical_Dict;

        if (rows == null || rows.Count == 0) return false;

        var changed = 0;

        foreach (var row in rows.Values)
        {
            if (row == null || row._ElectricalType_k__BackingField != CageType) continue;
            if (WriteRow(row)) changed++;
        }

        foreach (var (_, cage) in GameRats.HomeCages()) Apply(cage);

        if (changed > 0) _log($"{changed} rat cage rows written: power per rat {_power:0.##}, food use {_food.Value:0.##}x, sizes {_sizes.Small}/{_sizes.Medium}/{_sizes.Large}/{_sizes.ExtraLarge}");

        return true;
    }

    private bool WriteRow(Config_FurnitureElectrical row)
    {
        const string power = nameof(Config_FurnitureElectrical.BasePower);
        const string food = nameof(Config_FurnitureElectrical.FuelRate);
        const string size = nameof(Config_FurnitureElectrical.Capacity);

        var id = row._ID_k__BackingField;
        var nextPower = Keep(id, power, TableValue.Next(row._BasePower_k__BackingField, Last(id, power), _power));
        var nextFood = Keep(id, food, TableValue.Scaled(row._FuelRate_k__BackingField, Last(id, food), _food));
        var isChanged = nextPower != row._BasePower_k__BackingField || nextFood != row._FuelRate_k__BackingField;

        row._BasePower_k__BackingField = nextPower;
        row._FuelRate_k__BackingField = nextFood;

        if (_sizes.For(id) is not { } rats) return isChanged;

        var nextSize = Keep(id, size, TableValue.Next(row._Capacity_k__BackingField, Last(id, size), rats));

        isChanged |= nextSize != row._Capacity_k__BackingField;
        row._Capacity_k__BackingField = nextSize;

        return isChanged;
    }

    private TableValue? Last(int id, string field) => _written.TryGetValue((id, field), out var seen) ? seen : null;

    /// <summary>Keeps the value for the next write, reports it to Mod Manager and gives back the number to write.</summary>
    private float Keep(int id, string field, TableValue next)
    {
        _written[(id, field)] = next;
        Report(id, field, next);

        return next.Written;
    }

    private static void Report(int id, string field, TableValue value)
    {
        const string table = nameof(Config_FurnitureElectrical);

        if (value.Written == value.Game) Claims.PutBack(Plugin.Guid, table, id, field);
        else Claims.Wrote(Plugin.Guid, table, id, field, value.Written);
    }
}
