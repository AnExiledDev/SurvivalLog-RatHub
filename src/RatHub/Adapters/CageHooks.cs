using System;
using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using RatHub.Core;

namespace RatHub.Adapters;

/// <summary>
/// The three places the cage settings reach into the game while it runs. The lifespan setting slows how fast a caged
/// rat ages, so the seconds the game keeps for it never pass the rat's normal life (the game cuts anything past that
/// on load). Static because a Harmony patch has nowhere else to look. Each hook fails soft: the default numbers
/// stay in use.
/// </summary>
internal static class CageHooks
{
    private static Action<string> _log = _ => { };
    private static bool _hasReportedFailure;

    /// <summary>The RatLifespan setting, set on the main thread when it changes.</summary>
    public static Multiplier Lifespan { get; set; } = Multiplier.Game;

    public static void Apply(PatchKit hooks, Action<string> log)
    {
        _log = log;

        hooks.Patch(typeof(CageHooks), typeof(RatCageComponent), nameof(RatCageComponent.TickLifeAndCollectDeadMice), prefix: nameof(BeforeAging),
            done: "caged rats age at the RatLifespan setting and cages use the power and food settings",
            consequence: "caged rats age at the game's rate, and placed cages pick up a changed setting only after a reload");
        hooks.Patch(typeof(CageHooks), typeof(Furniture), nameof(Furniture.BuildRatCagePanelData), postfix: nameof(AfterPanelData),
            done: "the game's cage panel shows days left at the RatLifespan setting",
            consequence: "the game's cage panel shows days left at the game's rate");
        hooks.Patch(typeof(CageHooks), typeof(RatCageComponent), nameof(RatCageComponent.LoadGame), postfix: nameof(AfterLoad),
            done: "a loaded cage keeps every rat in it after a size change",
            consequence: "a loaded cage holding more rats than its size shows as full until rats come out");
    }

    /// <summary>
    /// Runs before the game takes time off every rat in a cage, every 600 game seconds. Writes the cage's numbers first,
    /// so a setting changed away from home reaches the cage before its next power and food count.
    /// </summary>
    private static void BeforeAging(RatCageComponent __instance, ref float tickSeconds)
    {
        try
        {
            if (__instance != null) CageTuning.Apply(__instance);

            tickSeconds = Core.Lifespan.Tick(tickSeconds, Lifespan);
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }
    }

    private static void AfterPanelData(RatCagePanelData __result)
    {
        try
        {
            var mice = __result?.Mice;
            var stretch = Lifespan.Value;

            if (mice == null || Lifespan.IsGameAmount) return;

            for (var i = 0; i < mice.Count; i++)
            {
                if (mice[i] is not { } mouse) continue;

                mouse.RemainDays *= stretch;
                mouse.MaxDays *= stretch;
            }
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }
    }

    private static void AfterLoad(RatCageComponent __instance)
    {
        try
        {
            if (__instance != null) CageTuning.Apply(__instance);
        }
        catch (Exception ex)
        {
            ReportOnce(ex);
        }
    }

    private static void ReportOnce(Exception ex)
    {
        if (_hasReportedFailure) return;

        _hasReportedFailure = true;
        _log($"a rat cage hook failed, that cage keeps the game's numbers (logged once): {ex}");
    }
}
