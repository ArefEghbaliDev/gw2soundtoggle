using System;

namespace GW2SoundToggle.Core.Audio;

/// <summary>
/// Abstraction over Windows Core Audio session control so the Blish HUD module and its
/// tests do not depend directly on COM. The implementation reads the actual session
/// mute state from Windows on every toggle.
/// </summary>
public interface IAudioSessionController : IDisposable
{
    /// <summary>
    /// Toggles the mute state of the Guild Wars 2 Windows audio session.
    /// </summary>
    AudioToggleResult ToggleGuildWars2Mute();
}
