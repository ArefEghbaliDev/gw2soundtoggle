using System.Collections.Generic;
using GW2SoundToggle.Core.Audio;

namespace GW2SoundToggle.Tests;

/// <summary>
/// A fake audio-session source for unit tests. Sessions are never disposed by the
/// source itself; the controller owns disposal.
/// </summary>
public sealed class FakeAudioSessionSource : IAudioSessionSource
{
    public List<FakeAudioSessionHandle> Sessions { get; } = new();
    public bool EnumerateSessionsThrows { get; set; }

    public IReadOnlyList<IAudioSessionHandle> EnumerateSessions()
    {
        if (EnumerateSessionsThrows)
            throw new System.Exception("simulated session-enumeration failure");
        return Sessions;
    }
}

/// <summary>
/// A fake audio-session handle. Records whether <see cref="Dispose"/> was called.
/// </summary>
public sealed class FakeAudioSessionHandle : IAudioSessionHandle
{
    public int ProcessId { get; }
    private bool _isMuted;
    public bool IsMuted
    {
        get
        {
            if (IsMutedGetterThrows) throw new System.Exception("simulated get-mute failure");
            return _isMuted;
        }
        set
        {
            if (IsMutedSetterThrows) throw new System.Exception("simulated set-mute failure");
            _isMuted = value;
        }
    }
    public bool Disposed { get; private set; }
    public bool IsMutedGetterThrows { get; set; }
    public bool IsMutedSetterThrows { get; set; }

    public FakeAudioSessionHandle(int processId, bool isMuted = false)
    {
        ProcessId = processId;
        IsMuted = isMuted;
    }

    public void Dispose() => Disposed = true;
}
