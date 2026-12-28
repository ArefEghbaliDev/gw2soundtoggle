using System;

namespace GW2SoundToggle.Core.Audio;

/// <summary>
/// Wraps a failed Windows Core Audio call. Technical details are logged by the
/// caller; user-facing notifications must never expose raw HRESULTs.
/// </summary>
public sealed class AudioApiException : Exception
{
    public new int HResult { get; }

    public AudioApiException(string message, int hr)
        : base($"{message} (HRESULT 0x{hr:X8})") => HResult = hr;
}
