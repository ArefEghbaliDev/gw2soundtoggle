using System;
using System.ComponentModel.Composition;
using System.Threading.Tasks;
using Blish_HUD;
using Blish_HUD.Graphics.UI;
using Blish_HUD.Input;
using Blish_HUD.Modules;
using Blish_HUD.Modules.Managers;
using Blish_HUD.Settings;
using GW2SoundToggle.Core;
using GW2SoundToggle.Core.Audio;
using GW2SoundToggle.Settings;
using Microsoft.Xna.Framework.Input;

namespace GW2SoundToggle;

/// <summary>
/// Blish HUD module entry point for the Guild Wars 2 sound toggle.
///
/// Blish HUD integration concerns (settings, keybinding, notifications, lifetime) are
/// kept separate from Windows Core Audio operations, which live in
/// <see cref="WindowsAudioSessionController"/> (in GW2SoundToggle.Core).
///
/// The exact Blish HUD SDK API follows the ZoomKeeper reference module pattern
/// (verified against BlishHUD 1.3.2): MEF export, ModuleParameters import,
/// LoadAsync/OnModuleLoaded/Unload lifecycle, SettingEntry{T} with SettingChanged,
/// KeyBinding with Activated/Enabled.
/// </summary>
[Export(typeof(Module))]
public class GW2SoundToggleModule : Module
{
    private static readonly Logger Logger = Logger.GetLogger<GW2SoundToggleModule>();

    private ModuleSettings? _settings;
    private IAudioSessionController? _audio;
    private INotifier? _notifier;
    private KeyBinding? _keybinding;

    [ImportingConstructor]
    public GW2SoundToggleModule([Import("ModuleParameters")] ModuleParameters moduleParameters)
        : base(moduleParameters)
    {
    }

    internal ModuleSettings? Settings => _settings;

    public override IView? GetSettingsView() => new GW2SoundToggleSettingsView(this);

    protected override void DefineSettings(SettingCollection settings) => _settings = new ModuleSettings(settings);

    protected override async Task LoadAsync()
    {
        _audio = new WindowsAudioSessionController();
        _notifier = new BlishHudNotifier();

        // Subscribe to hotkey activation here (while loading). The binding is enabled
        // in OnModuleLoaded once the module is live.
        ModuleSettings? settings = _settings;
        if (settings != null)
        {
            settings.Hotkey.Value.Activated += OnHotkeyActivated;
            settings.EnableHotkey.SettingChanged += OnSettingsChanged;
            settings.Hotkey.SettingChanged += OnSettingsChanged;
            settings.ShowNotifications.SettingChanged += OnSettingsChanged;
        }

        await Task.CompletedTask;
    }

    protected override void OnModuleLoaded(EventArgs e)
    {
        ModuleSettings? settings = _settings;
        if (settings != null && settings.EnableHotkey.Value)
        {
            EnableKeyBinding(settings.Hotkey.Value, true);
        }

        base.OnModuleLoaded(e);
    }

    protected override void Unload()
    {
        ModuleSettings? settings = _settings;
        if (settings != null)
        {
            settings.Hotkey.Value.Activated -= OnHotkeyActivated;
            settings.EnableHotkey.SettingChanged -= OnSettingsChanged;
            settings.Hotkey.SettingChanged -= OnSettingsChanged;
            settings.ShowNotifications.SettingChanged -= OnSettingsChanged;

            EnableKeyBinding(settings.Hotkey.Value, false);
        }

        _audio?.Dispose();
        base.Unload();
    }

    private void OnSettingsChanged(object? sender, EventArgs e) => ApplyHotkey();

    /// <summary>
    /// (Re)registers/enables the keybinding. Always disables first so reloading the module
    /// or changing the hotkey never leaves duplicate handlers.
    /// </summary>
    private void ApplyHotkey()
    {
        ModuleSettings? settings = _settings;
        if (settings == null) return;

        EnableKeyBinding(settings.Hotkey.Value, false);
        if (!settings.EnableHotkey.Value) return;

        EnableKeyBinding(settings.Hotkey.Value, true);
    }

    private static void EnableKeyBinding(KeyBinding? binding, bool enabled)
    {
        if (binding == null) return;
        try
        {
            binding.Enabled = enabled;
        }
        catch (Exception ex)
        {
            Logger.Warn($"GW2 Sound Toggle could not {(enabled ? "enable" : "disable")} a hotkey: {ex.Message}");
        }
    }

    internal void AttachView(GW2SoundToggleSettingsView view) { }
    internal void DetachView(GW2SoundToggleSettingsView view) { }

    private void OnHotkeyActivated(object? sender, EventArgs e)
    {
        try
        {
            ModuleSettings? settings = _settings;
            if (settings == null || !settings.EnableHotkey.Value) return;

            IAudioSessionController? audio = _audio;
            if (audio == null) return;

            AudioToggleResult result = audio.ToggleGuildWars2Mute();

            if (!settings.ShowNotifications.Value) return;

            switch (result.Outcome)
            {
                case AudioToggleOutcome.Success:
                    _notifier?.Notify(result.IsMuted
                        ? "Guild Wars 2 audio muted."
                        : "Guild Wars 2 audio unmuted.");
                    break;
                case AudioToggleOutcome.ProcessNotFound:
                    _notifier?.Notify("Guild Wars 2 is not running.");
                    break;
                case AudioToggleOutcome.SessionNotFound:
                    _notifier?.Notify("Guild Wars 2 audio session not found.");
                    break;
                case AudioToggleOutcome.Ambiguous:
                    _notifier?.NotifyError(result.Message ?? "Multiple Guild Wars 2 audio sessions found.");
                    break;
                case AudioToggleOutcome.ApiFailure:
                    _notifier?.NotifyError(result.Message ?? "Failed to toggle Guild Wars 2 audio.");
                    if (result.DebugException is { } ex)
                        Logger.Error(ex, $"GW2 Sound Toggle audio API failure: {result.Message}");
                    break;
            }
        }
        catch (Exception ex)
        {
            // Never let a notification/audio failure crash the module or Blish HUD.
            Logger.Error(ex, "GW2 Sound Toggle hotkey handler failed.");
        }
    }
}
