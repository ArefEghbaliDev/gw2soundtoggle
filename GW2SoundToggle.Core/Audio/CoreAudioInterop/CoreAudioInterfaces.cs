using System;
using System.Runtime.InteropServices;

namespace GW2SoundToggle.Core.Audio.CoreAudioInterop;

/// <summary>
/// Direct COM interop declarations for the Windows Core Audio session APIs used by
/// this module. The methods are declared in vtable order so the CLR dispatches to the
/// correct slot on the underlying COM interface. Indices were verified against the
/// Windows SDK headers and the production-tested CSCore CoreAudioAPI interop.
///
/// Only methods actually called are declared. Methods that appear *before* a called
/// method in the vtable must still be declared (their ordinal determines the called
/// method's slot); trailing methods may be omitted.
///
/// Design constraints (per the implementation plan):
///   * SetMute/ReadMute are invoked only on the session matched to a GW2 process ID.
///   * The master volume and entire endpoints are never touched.
/// </summary>

[ComImport]
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDeviceEnumerator
{
    // vtable slot 3
    int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr ppDevices);
    // vtable slot 4
    int GetDefaultAudioEndpoint(int dataFlow, int role, out IntPtr ppDevice);
}

[ComImport]
[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMMDevice
{
    // vtable slot 3
    int Activate([In] ref Guid iid, int dwClsCtx, IntPtr pActivationParams, out IntPtr ppInterface);
}

[ComImport]
[Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioSessionManager2
{
    // vtable slot 3 (IAudioSessionManager)
    int GetAudioSessionControl(ref Guid audioSessionGuid, int streamFlags, out IntPtr ppSessionControl);
    // vtable slot 4 (IAudioSessionManager)
    int GetSimpleAudioVolume(ref Guid audioSessionGuid, [MarshalAs(UnmanagedType.Bool)] bool crossProcessSession, out IntPtr ppAudioVolume);
    // vtable slot 5 (IAudioSessionManager2)
    int GetSessionEnumerator(out IntPtr ppSessionEnumerator);
}

[ComImport]
[Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioSessionEnumerator
{
    // vtable slot 3
    int GetCount(out int pSessionCount);
    // vtable slot 4
    int GetSession(int index, out IntPtr ppSession);
}

[ComImport]
[Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioSessionControl2
{
    // IAudioSessionControl (slots 3-11)
    int GetState(out int pState);                                  // 3
    int GetDisplayName(out IntPtr pDisplayName);                   // 4
    int SetDisplayName(IntPtr pDisplayName, [In] ref Guid eventContext); // 5
    int GetIconPath(out IntPtr pIconPath);                         // 6
    int SetIconPath(IntPtr pIconPath, [In] ref Guid eventContext); // 7
    int GetGroupingParam(out Guid pGroupingParam);                 // 8
    int SetGroupingParam([In] ref Guid pGroupingParam, [In] ref Guid pEventContext); // 9
    int RegisterAudioSessionNotification(IntPtr pNewNotifications);// 10
    int UnregisterAudioSessionNotification(IntPtr pNotifications); // 11

    // IAudioSessionControl2 (slots 12+)
    int GetSessionIdentifier(out IntPtr pSessionIdentifier);       // 12
    int GetSessionInstanceIdentifier(out IntPtr pSessionInstanceIdentifier); // 13
    int GetProcessId(out int pProcessId);                          // 14 - the only method called
}

[ComImport]
[Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISimpleAudioVolume
{
    // vtable slot 3
    int SetMasterVolume(float fLevel, [In] ref Guid pEventContext);
    // vtable slot 4
    int GetMasterVolume(out float pfLevel);
    // vtable slot 5
    int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMuted, [In] ref Guid pEventContext);
    // vtable slot 6
    int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMuted);
}
