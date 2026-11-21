using System;
using System.Collections.Generic;
using ExiledToolkit.Kit;
using UnityEngine;

namespace RatHub.Adapters;

/// <summary>
/// The Unity object that hands frames to the cage table, the uninstall prep and the session. Each distinct failure is
/// logged once, never rethrown into the game; a failure that repeats every frame would otherwise flood the log.
/// </summary>
public sealed class RatTicker : MonoBehaviour
{
    private const int MaxReportedFailures = 20;

    internal static RatSession? Session;
    internal static CageTuning? Tuning;
    internal static UninstallPrep? Uninstall;
    internal static Action<string> Log = _ => { };
    private static readonly HashSet<string> ReportedFailures = new();

    /// <summary>The Toolkit's clock at the mod's first read of it; the mod's timers count from there.</summary>
    private static double _startedAt = double.NaN;

    public RatTicker(IntPtr pointer) : base(pointer)
    {
    }

    /// <summary>Seconds since the mod first asked. Main thread only.</summary>
    internal static float Now()
    {
        var now = Clock.Now;

        if (double.IsNaN(_startedAt)) _startedAt = now;

        return (float)(now - _startedAt);
    }

    private void Update()
    {
        Run(() => Tuning?.Tick(Now()));
        Run(() => Uninstall?.Tick(Now()));
        Run(() => Session?.Update());
    }

    private static void Run(Action part)
    {
        try
        {
            part();
        }
        catch (Exception ex)
        {
            ReportFailure(ex);
        }
    }

    private static void ReportFailure(Exception ex)
    {
        if (ReportedFailures.Count >= MaxReportedFailures || !ReportedFailures.Add(ex.GetType().FullName + ": " + ex.Message)) return;

        Log("update failed (each distinct failure reported once): " + ex);

        if (ReportedFailures.Count == MaxReportedFailures) Log($"{MaxReportedFailures} distinct update failures reported; further ones are not logged");
    }
}
