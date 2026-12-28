using System;
using Blish_HUD.Input;
using Blish_HUD.Settings;
using Microsoft.Xna.Framework.Input;

namespace GW2SoundToggle.Settings;

/// <summary>
/// Configuration for the GW2 Sound Toggle module.
///
/// Follows the ZoomKeeperSettings pattern: settings are defined with
/// <see cref="SettingCollection.DefineSetting{T}"/> using lambdas for display name and
/// description, and changes are observed via <see cref="SettingEntry{T}.SettingChanged"/>.
/// </summary>
public class ModuleSettings
{
    public SettingEntry<bool> EnableHotkey { get; }
    public SettingEntry<KeyBinding> Hotkey { get; }
    public SettingEntry<bool> ShowNotifications { get; }

    public ModuleSettings(SettingCollection settings)
    {
        if (settings == null) throw new ArgumentNullException(nameof(settings));

        EnableHotkey = settings.DefineSetting(
            "enableHotkey",
            true,
            () => "Enable sound toggle hotkey",
            () => "Enables or disables the Guild Wars 2 sound toggle shortcut (default Ctrl+S).");

        Hotkey = settings.DefineSetting(
            "hotkey",
            new KeyBinding(ModifierKeys.Ctrl, Keys.S),
            () => "Sound toggle hotkey",
            () => "Keyboard shortcut to toggle Guild Wars 2 audio (default Ctrl+S). Double-click the hotkey box to assign a key.");

        ShowNotifications = settings.DefineSetting(
            "showNotifications",
            true,
            () => "Show notifications",
            () => "Shows muted/unmuted and error notifications.");
    }
}
