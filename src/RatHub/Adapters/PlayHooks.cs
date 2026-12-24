using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace RatHub.Adapters;

/// <summary>
/// Tells the session when play starts and when it ends. AgentManager.StartBattle runs at every start of play: a load,
/// a new game, a trip and the tutorial. GameSaveManager.BattleToMain runs when the player leaves a save for the main
/// menu, but not when they quit the tutorial. That does no harm: the button is not on the menu, and opening the window
/// asks the game again. The start runs in the middle of the game's load, so it only sets a mark and the session looks on
/// the next frame.
/// </summary>
internal static class PlayHooks
{
    private static bool _hasStarted;
    private static bool _hasEnded;

    /// <summary>True when both hooks are in; without them the session has to keep asking.</summary>
    public static bool Apply(PatchKit hooks)
    {
        const string consequence = "whether a game is loaded is checked once a second instead";

        var seesStarts = hooks.Patch(typeof(PlayHooks), typeof(AgentManager), nameof(AgentManager.StartBattle), new[] { typeof(GameSaveData), typeof(GameMode) },
            postfix: nameof(AfterStart), consequence: consequence);
        var seesEnds = hooks.Patch(typeof(PlayHooks), typeof(GameSaveManager), nameof(GameSaveManager.BattleToMain), null,
            postfix: nameof(AfterLeave), consequence: consequence);

        return seesStarts && seesEnds;
    }

    public static bool TakeStart()
    {
        var hasStarted = _hasStarted;

        _hasStarted = false;

        return hasStarted;
    }

    public static bool TakeEnd()
    {
        var hasEnded = _hasEnded;

        _hasEnded = false;

        return hasEnded;
    }

    private static void AfterStart()
    {
        _hasStarted = true;
        _hasEnded = false;
    }

    private static void AfterLeave()
    {
        _hasEnded = true;
        _hasStarted = false;
    }
}
