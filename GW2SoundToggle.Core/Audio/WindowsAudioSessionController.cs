using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GW2SoundToggle.Core.Audio.CoreAudioInterop;

namespace GW2SoundToggle.Core.Audio;

/// <summary>
/// Locates the Guild Wars 2 Windows audio session and toggles its mute state.
///
/// Selection is strictly by process ID: only a session whose
/// <see cref="IAudioSessionControl2.GetProcessId"/> matches a running GW2 process is
/// ever touched. The current mute state is read from Windows immediately before being
/// inverted and applied, so toggles stay in sync with changes made outside this module
/// (e.g. the Windows Volume Mixer).
///
/// All COM objects are short-lived and released deterministically; no session reference
/// is cached across calls, which keeps the controller robust across game restarts,
/// session recreation, and output-device switches.
/// </summary>
public sealed class WindowsAudioSessionController : IAudioSessionController
{
    private readonly IAudioSessionSource _source;
    private readonly Func<IReadOnlyList<int>> _gw2ProcessIds;

    public WindowsAudioSessionController() : this(new CoreAudioSessionSource(), null) { }

    // Internal constructor enables unit tests to inject a fake session source and/or
    // a fixed set of Guild Wars 2 process IDs.
    internal WindowsAudioSessionController(IAudioSessionSource source, Func<IReadOnlyList<int>>? gw2ProcessIds = null)
    {
        _source = source;
        _gw2ProcessIds = gw2ProcessIds ?? GetGw2ProcessIds;
    }

    public AudioToggleResult ToggleGuildWars2Mute()
    {
        IReadOnlyList<int> gw2Pids;
        try
        {
            gw2Pids = _gw2ProcessIds();
        }
        catch (Exception ex)
        {
            return AudioApiFailure("Failed to enumerate running processes.", ex);
        }

        if (gw2Pids.Count == 0)
            return AudioToggleResult.Failure(AudioToggleOutcome.ProcessNotFound, "Guild Wars 2 is not running.");

        IAudioSessionHandle? selected = null;
        int matchCount = 0;

        IReadOnlyList<IAudioSessionHandle> sessions;
        try
        {
            sessions = _source.EnumerateSessions();
        }
        catch (Exception ex)
        {
            return AudioApiFailure("Failed to enumerate audio sessions.", ex);
        }

        foreach (IAudioSessionHandle candidate in sessions)
        {
            bool isGw2;
            try
            {
                isGw2 = gw2Pids.Contains(candidate.ProcessId);
            }
            catch
            {
                // A session that disappeared while being inspected is not a match.
                candidate.Dispose();
                continue;
            }

            if (!isGw2)
            {
                candidate.Dispose();
                continue;
            }

            matchCount++;
            if (selected is not null)
            {
                // More than one candidate: release the previous one and keep going so
                // every session is disposed. We report Ambiguous below.
                selected.Dispose();
            }
            selected = candidate;
        }

        if (matchCount == 0)
        {
            return AudioToggleResult.Failure(AudioToggleOutcome.SessionNotFound,
                "Guild Wars 2 audio session not found.");
        }

        if (matchCount > 1)
        {
            selected?.Dispose();
            return AudioToggleResult.Failure(AudioToggleOutcome.Ambiguous,
                "Multiple Guild Wars 2 audio sessions were found. Refusing to toggle " +
                "any of them to avoid muting the wrong session.");
        }

        // Exactly one candidate session; matchCount == 1 guarantees selected is non-null.
        IAudioSessionHandle session = selected!;

        // Read the *actual* current mute state from Windows, invert it, and apply it
        // to the matched session only.
        bool currentlyMuted;
        try
        {
            currentlyMuted = session.IsMuted;
        }
        catch (Exception ex)
        {
            session.Dispose();
            return AudioApiFailure("Failed to read the GW2 session mute state.", ex);
        }

        bool newMuted = !currentlyMuted;
        try
        {
            session.IsMuted = newMuted;
        }
        catch (Exception ex)
        {
            session.Dispose();
            return AudioApiFailure("Failed to set the GW2 session mute state.", ex);
        }

        session.Dispose();
        return AudioToggleResult.Success(newMuted);
    }

    public void Dispose()
    {
        // No COM objects are held across calls; nothing to dispose here.
    }

    private static IReadOnlyList<int> GetGw2ProcessIds()
    {
        var pids = new List<int>();
        foreach (Process process in Process.GetProcesses())
        {
            try
            {
                string? name = process.ProcessName;
                if (name.Equals(CoreAudioInterop.CoreAudioConstants.Gw2ProcessName32, StringComparison.OrdinalIgnoreCase)
                    || name.Equals(CoreAudioInterop.CoreAudioConstants.Gw2ProcessName64, StringComparison.OrdinalIgnoreCase))
                {
                    pids.Add(process.Id);
                }
            }
            finally
            {
                process.Dispose();
            }
        }
        return pids;
    }

    private static AudioToggleResult AudioApiFailure(string message, Exception? ex)
    {
        // Technical details are preserved for structured logging; user-facing text stays
        // generic and never exposes raw HRESULTs.
        return AudioToggleResult.Failure(AudioToggleOutcome.ApiFailure, message, debugException: ex);
    }
}
