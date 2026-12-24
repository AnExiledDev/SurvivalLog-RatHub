namespace RatHub.Core;

/// <summary>
/// Whether a game is loaded, asked only after play starts. The world can take a few frames to answer, so it is asked
/// again once a second until it does. After an answer nothing runs until play starts again. When the game's start of
/// play can't be hooked, it is asked once a second all the time.
/// </summary>
public sealed class PlayWatch
{
    public const float RetrySeconds = 1f;

    private readonly bool _isAlwaysAsking;
    private bool _isWaiting;
    private float _nextAskAt;

    public PlayWatch(bool canSeeStarts)
    {
        _isAlwaysAsking = !canSeeStarts;
        _isWaiting = _isAlwaysAsking;
    }

    public bool IsLive { get; private set; }

    public void Started()
    {
        _isWaiting = true;
        _nextAskAt = 0f;
    }

    /// <summary>The player went back to the main menu.</summary>
    public void Ended()
    {
        _isWaiting = _isAlwaysAsking;
        IsLive = false;
    }

    public bool IsDue(float now)
    {
        if (!_isWaiting || now < _nextAskAt) return false;

        _nextAskAt = now + RetrySeconds;

        return true;
    }

    /// <summary>What the game said: true or false, or null while the world is not up yet.</summary>
    public void Answer(bool? isLive)
    {
        IsLive = isLive == true;

        if (isLive != null) _isWaiting = _isAlwaysAsking;
    }
}
