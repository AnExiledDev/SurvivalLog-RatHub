using ExiledToolkit.Web;
using Jint;
using RatHub.Core;

namespace RatHub.Tests;

/// <summary>
/// page.js exactly as the plugin embeds it, run in Jint with Exiled's Toolkit's page API (api.js, from the Toolkit's
/// source) on top of FakePage.js (Root.html, the game's HUD page and the vuplex bridge). The calls into the script are
/// the ones RatPage makes, and what the script posts is parsed with the real PageCommand, so a test sees the commands
/// the plugin would act on.
/// </summary>
internal sealed class PageScript
{
    private readonly Engine _engine = new();

    public PageScript()
    {
        _engine.Execute(Resource("RatHub.Tests.FakePage.js"));
        _engine.Execute(Resource("ExiledToolkit.api.js"));

        // The plugin sends the Toolkit's text.js and look.js along with page.js.
        _engine.Execute(Resource("ExiledToolkit.text.js"));
        _engine.Execute(Resource("ExiledToolkit.look.js"));
        _engine.Execute(Texts.Words.Script(isChinese: false));
        _engine.Execute(Resource("RatHub.page.js"));
        Hear();
    }

    /// <summary>Every command the script sent the plugin, its ready message and diag notes aside.</summary>
    public List<PageCommand> Sent { get; } = new();

    public bool HasSaidReady { get; private set; }

    public void Run(string statements)
    {
        _engine.Execute(statements);
        Hear();
    }

    public string Text(string expression) => _engine.Evaluate($"String({expression})").AsString();

    public bool Is(string expression) => _engine.Evaluate($"!!({expression})").AsBoolean();

    public void Poll() => Run("poll()");

    public void OpenHud() => Run("openHud()");

    public void Click(string expression) => Run($"click({expression})");

    /// <summary>A click at a spot in the window and a time on the page's clock.</summary>
    public void ClickAt(string expression, int x, int y, long atMs) =>
        Run($"Date.now = function () {{ return {atMs}; }}; fire({expression}, 'click', {{ clientX: {x}, clientY: {y} }})");

    public void Live(bool isLive, string keyName) => Call($"live({(isLive ? "true" : "false")},{JsText.Literal(keyName)})");

    public void Open(string viewJson) => Call($"open({viewJson})");

    public void SetData(string viewJson) => Call($"setData({viewJson})");

    public void Close() => Call("close()");

    public void Status(string text) => Call($"status({JsText.Literal(text)})");

    private void Call(string expression) => Run("window.__slrathub." + expression);

    private void Hear()
    {
        var count = (int)_engine.Evaluate("posted.length").AsNumber();
        var messages = Enumerable.Range(0, count).Select(i => _engine.Evaluate($"posted[{i}]").AsString()).ToList();

        _engine.Execute("posted.length = 0");

        foreach (var message in messages) Take(PageCommand.Parse(message));
    }

    private void Take(PageCommand command)
    {
        switch (command)
        {
            case PageCommand.Ready:
                HasSaidReady = true;
                break;
            case PageCommand.Note:
                break;
            default:
                Sent.Add(command);
                break;
        }
    }

    private static string Resource(string name)
    {
        using var stream = typeof(PageScript).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(name + " is not embedded in the test assembly");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
