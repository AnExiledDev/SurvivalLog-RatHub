using System;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Web;
using RatHub.Core;

namespace RatHub.Adapters;

/// <summary>
/// The mod's half that lives in the game's web UI: page.js, run in the root document the game's pages sit in. It
/// draws the window and puts the Rat Hub button in the HUD's tool column. The web view can reload at any time and
/// lose the script, so Exiled's Toolkit checks for it every couple of seconds and the session puts it back when the
/// page says it is missing.
/// </summary>
internal sealed class RatPage
{
    private const string ScriptResource = "RatHub.page.js";
    private const string Global = "window.__slrathub";

    private readonly WebPage _page;

    public RatPage(Action<string> log)
    {
        _page = new WebPage(typeof(RatPage).Assembly, ScriptResource, Global, PageCommand.Prefix + "noscript", log)
        {
            Words = Texts.Words.Script,
            ToolkitScripts = new[] { WebPage.Text, WebPage.Look },
            CheckOffset = 0.6f,
        };
    }

    public void KeepInstalled(float now) => _page.KeepInstalled(now);

    public void Install() => _page.Install();

    /// <summary>The page lost its script, or loaded it afresh, so its words go with the next call.</summary>
    public void ForgetWords() => _page.ForgetWords();

    public bool Open(string viewJson) => _page.Call($"open({viewJson})");

    public bool Show(string viewJson) => _page.Call($"setData({viewJson})");

    public void Close() => _page.Call("close()");

    /// <summary>A result line: in the window's footer while it is open, as an Exiled's Toolkit toast otherwise.</summary>
    public void Status(string text, bool isWindowOpen, ToastKind kind)
    {
        _page.Call($"status({JsText.Literal(text)})");

        if (isWindowOpen || string.IsNullOrEmpty(text)) return;

        Toasts.Show(new ToastRequest(Texts.Source.Pick(GameLanguage.IsChinese()), text) { Kind = kind });
    }

    /// <summary>Whether a game is loaded (the HUD button shows only then) and the panel key's name, "" for none.</summary>
    public bool Live(bool isLive, string keyName) => _page.Call($"live({(isLive ? "true" : "false")},{JsText.Literal(keyName)})");
}
