using System;
using ExiledToolkit;
using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Logic;
using RatHub.Core;

namespace RatHub.Adapters;

/// <summary>
/// While the Uninstall prep setting is on, cages go back to the game's sizes and every rat past a cage's normal size
/// goes to the player's bag, last slot first. The game without the mod would load a cage holding more rats than it
/// has room for. Power, food and lifespan need nothing: the game reads those fresh from its table, and a caged
/// rat's time never passes its normal life. Checked every three seconds while on, and only then.
/// </summary>
internal sealed class UninstallPrep
{
    private const float CheckSeconds = 3f;

    private readonly Action<string> _log;
    private float _nextCheckAt;
    private int _lastWaiting = -1;

    public UninstallPrep(Action<string> log)
    {
        _log = log;
    }

    public bool IsOn { get; private set; }

    public void Set(bool isOn)
    {
        IsOn = isOn;
        _nextCheckAt = 0f;
        _lastWaiting = -1;
    }

    public void Tick(float now)
    {
        if (!IsOn || now < _nextCheckAt) return;

        _nextCheckAt = now + CheckSeconds;

        if (!GameRats.IsAtHomeNow() || GameRats.LoadedGame()?.Role is not { } role) return;

        var cages = GameRats.HomeCages();
        var waiting = 0;
        var moved = 0;

        foreach (var (furniture, cage) in cages) moved += TakeExtras(furniture, cage, role.InstanceId, ref waiting);

        if (moved > 0) _log($"uninstall prep: {moved} rats moved from oversized cages to the bag");
        if (waiting == _lastWaiting) return;

        _lastWaiting = waiting;
        Toast(waiting > 0 ? Texts.UninstallNeedsRoom.Say(GameLanguage.IsChinese(), waiting) : Texts.UninstallDone.Pick(GameLanguage.IsChinese()));
    }

    /// <summary>Moves the cage's extra rats to the bag; adds the ones that would not fit to <paramref name="waiting"/>.</summary>
    private static int TakeExtras(Furniture furniture, RatCageComponent cage, long roleId, ref int waiting)
    {
        var normal = CageSizes.Game.For(cage.ElectricalFurnitureId) ?? cage.MaxMouseSlots;
        var moved = 0;

        CageTuning.Apply(cage);

        while (GameRats.MouseCount(cage) > normal)
        {
            var last = GameRats.MouseCount(cage) - 1;

            // The two steps of the game's OnRatCageMouseReturn. That one also shows its bag full message when the rat
            // does not fit, which would come back at every check until there is room.
            if (!Furniture.TryRestoreRatCageMouseToBag(roleId, cage.GetMice()[last])) break;

            cage.RemoveMouse(last);
            if (GameRats.MouseCount(cage) > last) break;

            moved++;
        }

        waiting += Math.Max(0, GameRats.MouseCount(cage) - normal);
        CageTuning.Apply(cage);
        if (moved > 0) furniture.NotifyRatCageUpdated();

        return moved;
    }

    private static void Toast(string text) =>
        Toasts.Show(new ToastRequest(Texts.Source.Pick(GameLanguage.IsChinese()), text) { Kind = ToastKind.Info });
}
