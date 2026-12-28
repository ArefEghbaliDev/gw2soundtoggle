using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GW2SoundToggle.Core.Audio.CoreAudioInterop;

namespace GW2SoundToggle.Core.Audio;

/// <summary>
/// Enumerates audio sessions on the current default render endpoint using Windows Core
/// Audio. A fresh enumeration is performed on every call, so output-device switches,
/// game restarts, and session recreation are handled without retaining stale COM
/// references.
///
/// All COM objects are released deterministically; nothing is cached across calls.
/// </summary>
internal sealed class CoreAudioSessionSource : IAudioSessionSource
{
    public IReadOnlyList<IAudioSessionHandle> EnumerateSessions()
    {
        var sessions = new List<IAudioSessionHandle>();

        ComReference<IMMDeviceEnumerator>? enumeratorRef = null;
        ComReference<IMMDevice>? deviceRef = null;
        ComReference<IAudioSessionManager2>? managerRef = null;
        ComReference<IAudioSessionEnumerator>? enumeratorSessionsRef = null;

        try
        {
            // static readonly Guid fields cannot be passed by ref, so copy to locals.
            Guid enumeratorClsid = CoreAudioConstants.CLSID_MMDeviceEnumerator;
            Guid enumeratorIid = CoreAudioConstants.IID_IMMDeviceEnumerator;

            // 1. Create the MMDeviceEnumerator.
            int hr = NativeMethods.CoCreateInstance(
                ref enumeratorClsid,
                IntPtr.Zero,
                CoreAudioConstants.CLSCTX_ALL,
                ref enumeratorIid,
                out IntPtr enumeratorPtr);
            if (hr != CoreAudioConstants.S_OK)
                throw new AudioApiException("Failed to create the MMDeviceEnumerator COM object.", hr);
            enumeratorRef = new ComReference<IMMDeviceEnumerator>(
                (IMMDeviceEnumerator)Marshal.GetObjectForIUnknown(enumeratorPtr)!);

            // 2. Get the default render endpoint (the active output device).
            hr = enumeratorRef.Value.GetDefaultAudioEndpoint(
                CoreAudioConstants.DataFlowRender, CoreAudioConstants.RoleConsole, out IntPtr devicePtr);
            if (hr != CoreAudioConstants.S_OK)
                throw new AudioApiException("No default audio render endpoint is available.", hr);
            deviceRef = new ComReference<IMMDevice>(
                (IMMDevice)Marshal.GetObjectForIUnknown(devicePtr)!);

            // 3. Activate the session manager on that endpoint.
            Guid sessionManagerIid = CoreAudioConstants.IID_IAudioSessionManager2;
            hr = deviceRef.Value.Activate(
                ref sessionManagerIid, CoreAudioConstants.CLSCTX_ALL,
                IntPtr.Zero, out IntPtr managerPtr);
            if (hr != CoreAudioConstants.S_OK)
                throw new AudioApiException("Failed to activate the audio session manager.", hr);
            managerRef = new ComReference<IAudioSessionManager2>(
                (IAudioSessionManager2)Marshal.GetObjectForIUnknown(managerPtr)!);

            // 4. Enumerate the sessions on the endpoint.
            hr = managerRef.Value.GetSessionEnumerator(out IntPtr sessionEnumeratorPtr);
            if (hr != CoreAudioConstants.S_OK)
                throw new AudioApiException("Failed to obtain the audio session enumerator.", hr);
            enumeratorSessionsRef = new ComReference<IAudioSessionEnumerator>(
                (IAudioSessionEnumerator)Marshal.GetObjectForIUnknown(sessionEnumeratorPtr)!);

            // 5. Inspect each session, matching by process ID.
            hr = enumeratorSessionsRef.Value.GetCount(out int count);
            if (hr != CoreAudioConstants.S_OK)
                throw new AudioApiException("Failed to read the audio session count.", hr);

            for (int i = 0; i < count; i++)
            {
                int sessionHr = enumeratorSessionsRef.Value.GetSession(i, out IntPtr sessionPtr);
                if (sessionHr != CoreAudioConstants.S_OK || sessionPtr == IntPtr.Zero)
                    continue; // skip sessions that cannot be inspected

                var controlRef = new ComReference<IAudioSessionControl2>(
                    (IAudioSessionControl2)Marshal.GetObjectForIUnknown(sessionPtr)!);
                try
                {
                    int pidHr = controlRef.Value.GetProcessId(out int processId);
                    if (pidHr == CoreAudioConstants.AUDCLNT_S_NO_SINGLE_PROCESS)
                        continue; // session spans multiple processes; cannot attribute to GW2
                    if (pidHr != CoreAudioConstants.S_OK)
                        continue;

                    sessions.Add(new CoreAudioSessionHandle(processId, sessionPtr, controlRef));
                    // NOTE: controlRef is intentionally NOT disposed here; the session
                    // handle owns it and releases it when the handle is disposed.
                    controlRef = null; // ownership transferred to the session handle
                }
                finally
                {
                    controlRef?.Dispose();
                }
            }

            return sessions;
        }
        finally
        {
            enumeratorSessionsRef?.Dispose();
            managerRef?.Dispose();
            deviceRef?.Dispose();
            enumeratorRef?.Dispose();
        }
    }
}
