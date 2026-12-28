using System;

namespace GW2SoundToggle.Core.Audio.CoreAudioInterop;

internal static class CoreAudioConstants
{
    // CLSCTX flags (from objbase.h). CLSCTX_ALL = INPROC_SERVER | INPROC_HANDLER |
    //                        LOCAL_SERVER | REMOTE_SERVER = 0x17.
    public const int CLSCTX_INPROC_SERVER = 0x1;
    public const int CLSCTX_ALL = 0x17;

    // EDataFlow / ERole values for the default render endpoint.
    public const int DataFlowRender = 0;   // eRender
    public const int RoleConsole = 0;      // eConsole (default endpoint)

    // HRESULT values.
    public const int S_OK = 0;
    public const int S_FALSE = 1;
    public const int E_NOINTERFACE = unchecked((int)0x80004002);
    public const int E_FAIL = unchecked((int)0x80004005);

    // Returned by IAudioSessionControl2.GetProcessId when the session is not
    // associated with a single process (e.g. a system-sounds session). Such
    // sessions cannot be matched to GW2 by process ID and are skipped.
    public const int AUDCLNT_S_NO_SINGLE_PROCESS = 0x0889000D;

    // Guild Wars 2 executable process names (without extension).
    public const string Gw2ProcessName32 = "Gw2";
    public const string Gw2ProcessName64 = "Gw2-64";

    // Windows Core Audio COM class / interface identifiers (verified against the
    // Windows SDK / CSCore CoreAudioAPI interop).
    public static readonly Guid CLSID_MMDeviceEnumerator = new("BCDE0395-E52F-467C-8E3D-C4579291692E");
    public static readonly Guid IID_IMMDeviceEnumerator = new("A95664D2-9614-4F35-A746-DE8DB63617E6");
    public static readonly Guid IID_IMMDevice = new("D666063F-1587-4E43-81F1-B948E807363F");
    public static readonly Guid IID_IAudioSessionManager2 = new("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");
    public static readonly Guid IID_IAudioSessionEnumerator = new("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8");
    public static readonly Guid IID_IAudioSessionControl2 = new("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D");
    public static readonly Guid IID_ISimpleAudioVolume = new("87CE5498-68D6-44E5-9215-6DA47EF883D8");
}
