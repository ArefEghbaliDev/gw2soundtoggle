using System;
using System.Runtime.InteropServices;

namespace GW2SoundToggle.Core.Audio.CoreAudioInterop;

internal static class NativeMethods
{
    [DllImport("ole32.dll", ExactSpelling = true, PreserveSig = true)]
    public static extern int CoCreateInstance(
        [In] ref Guid rclsid,
        IntPtr pUnkOuter,
        int dwClsContext,
        [In] ref Guid riid,
        out IntPtr ppv);
}
