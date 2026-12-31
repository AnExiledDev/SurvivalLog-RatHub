using System;
using System.Linq;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using ExiledToolkit.Web;
using RatHub.Core;
using UnityEngine;

namespace RatHub.Adapters;

/// <summary>
/// The window's game side, run once a frame: its open state, the view it sends to page.js, the presses the page asks
/// for and a Fill all cages press in progress (one rat a frame). Page messages arrive on the web view's thread, so
/// Exiled's Toolkit queues them and they are handled here, in this frame.
/// </summary>
internal sealed class RatSession
{
    /// <summary>The name the window holds the game's hotkeys and clicks under while it is open.</summary>
    private const string WindowName = "RatHub.panel";

    private const float RefreshSeconds = 1f;

    private static readonly Func<bool> IsTyping = () => ExiledToolkit.Typing.IsActive || GameKeys.IsGameTyping;

    private readonly PageMailbox _messages = PageInbox.Listen(PageCommand.Prefix);
    private readonly GameRats _game;
    private readonly RatPage _page;
    private readonly Func<KeyCode> _panelKey;
    private readonly Action<string> _log;
    private readonly Func<bool> _isPanelKeyDown;
    private readonly FillRun _fill = new();
    private readonly PlayWatch _play;

    private string _shownView = "";
    private float _nextRefreshAt;
    private bool? _sentLive;
    private bool _isOpen;

    public RatSession(GameRats game, RatPage page, PlayWatch play, Func<KeyCode> panelKey, Action<string> log)
    {
        _game = game;
        _page = page;
        _play = play;
        _panelKey = panelKey;
        _log = log;
        _isPanelKeyDown = () => Input.GetKeyDown(_panelKey());
    }

    public void Update()
    {
        var now = RatTicker.Now();

        _page.KeepInstalled(now);

        while (_messages.TryTake(out var message)) HandleSafely(PageCommand.Parse(message));

        FollowPlay(now);

        var panelKey = _panelKey();

        // One call to Unity on a frame with no key pressed, instead of one for each key the window listens for.
        var isAnyKeyDown = (panelKey != KeyCode.None || _isOpen) && Input.anyKeyDown;

        if (isAnyKeyDown && Hotkey.Fires(panelKey != KeyCode.None, _isPanelKeyDown, IsTyping))
        {
            Toggle();

            return;
        }

        if (_isOpen && isAnyKeyDown && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();

            return;
        }

        FillStep();

        if (_isOpen && now >= _nextRefreshAt) PushView(now);
    }

    /// <summary>
    /// One rat a frame while a fill runs. The window keeps its usual refresh once a second meanwhile. The last rat
    /// reports how it went and redraws it.
    /// </summary>
    private void FillStep()
    {
        if (!_fill.TryNext(out var move)) return;

        var outcome = _game.Put(move);

        if (!outcome.IsDone) _log("fill: " + outcome.Text);
        if (!_fill.Record(outcome.IsDone)) return;

        var isChinese = GameLanguage.IsChinese();

        Report(new Outcome(_fill.Put > 0, Texts.FillResult(isChinese, _fill.Put, _fill.Missed)));
        _fill.Clear();
        _nextRefreshAt = 0f;
    }

    /// <summary>One command that throws must not cost the rest of the frame its commands or the key checks.</summary>
    private void HandleSafely(PageCommand command)
    {
        try
        {
            Handle(command);
        }
        catch (Exception ex)
        {
            _log($"page command {command} failed: {ex}");
            Report(new Outcome(false, Texts.Failed.Pick(GameLanguage.IsChinese())));
        }
    }

    private void Handle(PageCommand command)
    {
        switch (command)
        {
            case PageCommand.Toggle:
                Toggle();
                return;
            case PageCommand.Close:
                Close();
                return;
            case PageCommand.Fill fill:
                StartFill(fill.FirstCageId);
                break;
            case PageCommand.Put put:
                Report(_game.Put(new Move(put.ItemId, put.CageId)));
                break;
            case PageCommand.Take take:
                Report(_game.Take(take));
                break;
            case PageCommand.Pets pets:
                Report(_game.LetPets(pets.CageId, pets.IsAllowed));
                break;
            case PageCommand.Ready:
                _log("page script ready");
                _page.ForgetWords();
                _sentLive = null;
                SendLive();
                ReopenAfterReload();
                return;
            case PageCommand.NoScript:
                _page.Install();
                return;
            case PageCommand.Resend:
                _shownView = "";
                break;
            case PageCommand.Note note:
                _log("page: " + note.Text);
                return;
            case PageCommand.Unknown unknown:
                _log("page said: " + unknown.Text);
                return;
            default:
                throw new InvalidOperationException("unhandled page command " + command);
        }

        // Redrawn at the next frame's refresh, so the press shows at once.
        _nextRefreshAt = 0f;
    }

    private void StartFill(long firstCageId)
    {
        var isChinese = GameLanguage.IsChinese();

        if (_fill.HasWork)
        {
            Report(new Outcome(false, Texts.StillFilling.Pick(isChinese)));

            return;
        }

        switch (_game.Read())
        {
            case RatScene.Home home:
                var moves = FillPlan.Moves(home.Cages, home.Loose, firstCageId);

                if (moves.Count > 0)
                {
                    _fill.Start(moves);
                    _log($"fill: {moves.Count} rats to move");

                    return;
                }

                Report(new Outcome(false, NothingToFill(home).Pick(isChinese)));
                return;
            case RatScene.NotReady notReady:
                Report(new Outcome(false, notReady.Reason));
                return;
            default:
                Report(new Outcome(false, Texts.NoGame.Pick(isChinese)));
                return;
        }
    }

    private static Phrase NothingToFill(RatScene.Home home)
    {
        if (home.Cages.Count == 0) return Texts.NoCages;

        return home.Loose.Any(rat => rat.CanCage) ? Texts.AllFull : Texts.NothingToFill;
    }

    private void Report(Outcome outcome)
    {
        _log(outcome.Text);
        _page.Status(outcome.Text, _isOpen, outcome.IsDone ? ToastKind.Info : ToastKind.Error);
    }

    /// <summary>The window key changed, so the page needs its new name. A page that is not up yet gets it once it is ready.</summary>
    public void KeyChanged()
    {
        if (_sentLive == null) return;

        _sentLive = null;
        SendLive();
    }

    /// <summary>Looks at the game only after play starts or ends. A trip is a start too, so it shuts the window.</summary>
    private void FollowPlay(float now)
    {
        if (PlayHooks.TakeStart())
        {
            _play.Started();
            _fill.Clear();
            Close();
        }

        if (PlayHooks.TakeEnd())
        {
            _play.Ended();
            SendLive();
        }

        if (!_play.IsDue(now)) return;

        _play.Answer(GameRats.LiveState());
        SendLive();
    }

    /// <summary>
    /// Tells the page whether a game is loaded, so the HUD button shows only then, and which key opens the window. Sent
    /// when that changes; a page that was not up yet gets it when it says it is ready.
    /// </summary>
    private void SendLive()
    {
        var isLive = _play.IsLive;

        if (!isLive)
        {
            _fill.Clear();
            Close();
        }

        if (_sentLive == isLive || !_page.Live(isLive, KeyName())) return;

        _sentLive = isLive;
        _log($"HUD button {(isLive ? "shown" : "hidden")}");
    }

    private string KeyName() => _panelKey() == KeyCode.None ? "" : _panelKey().ToString();

    private void Toggle()
    {
        if (_isOpen) Close();
        else Open();
    }

    /// <summary>With no game loaded the window stays shut and says so.</summary>
    private void Open()
    {
        if (!GameRats.IsLive)
        {
            Report(new Outcome(false, Texts.NoGame.Pick(GameLanguage.IsChinese())));

            return;
        }

        _isOpen = true;
        InputGate.Opened(WindowName);
        _shownView = ReadView(RatTicker.Now());
        _page.Open(_shownView);
        _log("window opened");
    }

    private void Close()
    {
        if (!_isOpen) return;

        _isOpen = false;
        InputGate.Closed(WindowName);
        _page.Close();
    }

    /// <summary>Sends the view only when it changed, so an idle window costs one read a second and nothing more.</summary>
    private void PushView(float now)
    {
        var view = ReadView(now);

        if (view == _shownView) return;

        if (_page.Show(view)) _shownView = view;
    }

    /// <summary>A reloaded web view starts with the window shut, so a window the game side thinks is open is drawn again.</summary>
    private void ReopenAfterReload()
    {
        if (!_isOpen) return;

        _shownView = ReadView(RatTicker.Now());
        _page.Open(_shownView);
    }

    private string ReadView(float now)
    {
        _nextRefreshAt = now + RefreshSeconds;

        return RatView.For(_game.Read(), _fill.Left);
    }
}
