using System;

namespace GW2SoundToggle.Core;

/// <summary>
/// Outcome of a Guild Wars 2 mute toggle attempt.
/// </summary>
public enum AudioToggleOutcome
{
    /// <summary>The GW2 audio session was muted/unmuted successfully.</summary>
    Success,
    /// <summary>No Guild Wars 2 process is running.</summary>
    ProcessNotFound,
    /// <summary>GW2 is running but has no matching audio session yet.</summary>
    SessionNotFound,
    /// <summary>More than one candidate session was found; toggled none for safety.</summary>
    Ambiguous,
    /// <summary>A Windows Core Audio API call failed.</summary>
    ApiFailure,
}

/// <summary>
/// Result of <see cref="IAudioSessionController.ToggleGuildWars2Mute"/>. The mute
/// state is always read from Windows immediately before changing it, so the reported
/// <see cref="IsMuted"/> reflects the actual post-operation state on success.
/// </summary>
public readonly struct AudioToggleResult
{
    public AudioToggleOutcome Outcome { get; }
    public bool IsMuted { get; }
    public string? Message { get; }

    /// <summary>
    /// The exception that caused a failure outcome. Intended for structured logging/debugging
    /// only; never surfaced raw in a user-facing notification.
    /// </summary>
    public Exception? DebugException { get; }

    public bool IsSuccess => Outcome == AudioToggleOutcome.Success;

    private AudioToggleResult(AudioToggleOutcome outcome, bool isMuted, string? message, Exception? debugException)
    {
        Outcome = outcome;
        IsMuted = isMuted;
        Message = message;
        DebugException = debugException;
    }

    public static AudioToggleResult Success(bool isMuted) =>
        new(AudioToggleOutcome.Success, isMuted, null, null);

    public static AudioToggleResult Failure(AudioToggleOutcome outcome, string? message = null, bool isMuted = false, Exception? debugException = null) =>
        new(outcome, isMuted, message, debugException);
}
