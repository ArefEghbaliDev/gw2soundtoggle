using System;
using System.Runtime.InteropServices;

namespace GW2SoundToggle.Core.Audio.CoreAudioInterop;

/// <summary>
/// Wraps a Runtime Callable Wrapper (RCW) over a COM interface and releases it
/// deterministically via <see cref="Marshal.ReleaseComObject"/>. Used so that
/// Core Audio COM objects are not left alive until the garbage collector runs.
/// </summary>
internal sealed class ComReference<T> : IDisposable where T : class
{
    private T? _value;
    private bool _disposed;

    public ComReference(T value) => _value = value;

    public T Value
    {
        get
        {
            if (_disposed) throw new ObjectDisposedException(nameof(ComReference<T>));
            return _value!;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_value is not null)
        {
            Marshal.ReleaseComObject(_value);
            _value = null;
        }
    }
}
