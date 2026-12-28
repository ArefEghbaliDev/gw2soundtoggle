using System;
using System.Collections.Generic;

namespace GW2SoundToggle.Core.Audio;

/// <summary>
/// A single audio session candidate. <see cref="IsMuted"/> reads/writes the actual
/// Windows mute state on every access; nothing is cached.
/// </summary>
public interface IAudioSessionHandle : IDisposable
{
    int ProcessId { get; }
    bool IsMuted { get; set; }
}

/// <summary>
/// Provides the candidate audio sessions on the current active render endpoint.
/// A fresh enumeration is performed on each toggle so device switches, game
/// restarts, and session recreation are handled without stale references.
/// </summary>
public interface IAudioSessionSource
{
    IReadOnlyList<IAudioSessionHandle> EnumerateSessions();
}
