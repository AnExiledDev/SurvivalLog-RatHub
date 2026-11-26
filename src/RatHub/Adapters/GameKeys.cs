using ExiledToolkit.Game;
using GameCore.HotUpdate.Battle.Show;

namespace RatHub.Adapters;

/// <summary>
/// Whether the game is taking typed text in one of its menus (the item search), so a letter typed there is text and
/// never Rat Hub's key. Static because a Harmony patch has nowhere else to look.
/// </summary>
internal static class GameKeys
{
    public static void Apply(PatchKit hooks) =>
        hooks.Patch(typeof(GameKeys), typeof(HotKeyManager), "Update", postfix: nameof(NoteGameTyping), done: "Rat Hub's key does nothing while you type in the game's text boxes", consequence: "typing Rat Hub's key in the game's item search may also open the window");

    public static bool IsGameTyping { get; private set; }

    /// <summary>A postfix, so it runs every frame, even while the Toolkit holds the game's hotkeys back. It only reads a field.</summary>
    private static void NoteGameTyping(HotKeyManager __instance) => IsGameTyping = __instance != null && __instance._isTextInputActive;
}
