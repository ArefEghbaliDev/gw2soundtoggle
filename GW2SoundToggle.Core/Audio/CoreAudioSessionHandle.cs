using System;
using System.Runtime.InteropServices;
using GW2SoundToggle.Core.Audio.CoreAudioInterop;

namespace GW2SoundToggle.Core.Audio;

/// <summary>
/// Wraps a single Core Audio session (IAudioSessionControl2) so its mute state can be
/// read and written. The underlying COM pointer is kept alive by <see cref="_control"/>
/// and released deterministically on <see cref="Dispose"/>.
///
/// <see cref="IsMuted"/> queries <see cref="ISimpleAudioVolume"/> on every access, so
/// the value always reflects the actual Windows state (including changes made outside
/// this module, e.g. via the Windows Volume Mixer).
/// </summary>
internal sealed class CoreAudioSessionHandle : IAudioSessionHandle
{
    private readonly ComReference<IAudioSessionControl2> _control;
    private readonly IntPtr _sessionPtr; // underlying IAudioSessionControl2 pointer

    public int ProcessId { get; }

    public CoreAudioSessionHandle(int processId, IntPtr sessionPtr, ComReference<IAudioSessionControl2> control)
    {
        ProcessId = processId;
        _sessionPtr = sessionPtr;
        _control = control;
    }

    public bool IsMuted
    {
        get
        {
            using var volume = QuerySimpleAudioVolume();
            int hr = volume.Value.GetMute(out bool muted);
            if (hr != CoreAudioConstants.S_OK) throw new AudioApiException("ISimpleAudioVolume.GetMute failed.", hr);
            return muted;
        }
        set
        {
            using var volume = QuerySimpleAudioVolume();
            // LPCGUID is an input-only pointer; a local non-readonly variable is required
            // because a readonly field cannot be passed by ref.
            Guid eventContext = Guid.Empty;
            int hr = volume.Value.SetMute(value, ref eventContext);
            if (hr != CoreAudioConstants.S_OK) throw new AudioApiException("ISimpleAudioVolume.SetMute failed.", hr);
        }
    }

    private ComReference<ISimpleAudioVolume> QuerySimpleAudioVolume()
    {
        // static readonly Guid fields cannot be passed by ref, so copy to a local.
        Guid simpleAudioVolumeIid = CoreAudioConstants.IID_ISimpleAudioVolume;
        int hr = Marshal.QueryInterface(_sessionPtr, ref simpleAudioVolumeIid, out IntPtr volumePtr);
        if (hr != CoreAudioConstants.S_OK || volumePtr == IntPtr.Zero)
            throw new AudioApiException("Failed to obtain ISimpleAudioVolume for the audio session.", hr);
        return new ComReference<ISimpleAudioVolume>(
            (ISimpleAudioVolume)Marshal.GetObjectForIUnknown(volumePtr)!);
    }

    public void Dispose() => _control.Dispose();
}
