using System;
using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using Blish_HUD.Input;
using Blish_HUD.Settings;
using GW2SoundToggle.Settings;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.BitmapFonts;

namespace GW2SoundToggle;

/// <summary>
/// Simple settings view for the GW2 Sound Toggle module.
///
/// Follows the ZoomKeeperSettingsView pattern: a Blish HUD <see cref="View"/> built with
/// standard controls, bound to <see cref="ModuleSettings"/> entries.
/// </summary>
internal sealed class GW2SoundToggleSettingsView : View
{
    private readonly GW2SoundToggleModule _module;
    private ModuleSettings? _settings;
    private FlowPanel? _root;
    private bool _built;

    private Checkbox _enableCheckbox = null!;
    private Checkbox _notifyCheckbox = null!;
    private KeybindingAssigner _hotkeyAssigner = null!;

    public GW2SoundToggleSettingsView(GW2SoundToggleModule module)
    {
        _module = module ?? throw new ArgumentNullException(nameof(module));
    }

    protected override void Build(Container buildPanel)
    {
        _settings = _module.Settings;
        ModuleSettings? settings = _settings;
        if (settings == null) return;

        BitmapFont font12 = GameService.Content.DefaultFont12;
        BitmapFont font14 = GameService.Content.DefaultFont14;
        BitmapFont font16 = GameService.Content.DefaultFont16;

        var root = new FlowPanel
        {
            Size = buildPanel.Size,
            FlowDirection = ControlFlowDirection.SingleTopToBottom,
            ControlPadding = new Vector2(0, 6),
            OuterControlPadding = new Vector2(10, 10),
            WidthSizingMode = SizingMode.Fill,
            HeightSizingMode = SizingMode.AutoSize,
            AutoSizePadding = new Point(0, 15),
            Parent = buildPanel
        };
        _root = root;

        AddWrappedLabel(root, "GW2 Sound Toggle", font16, Color.White);
        AddWrappedLabel(
            root,
            "Toggles Guild Wars 2's Windows audio session on/off with a keyboard shortcut (default Ctrl+S). Only GW2's audio session is affected; Blish HUD, other applications, and the Windows master volume are never touched.",
            font12,
            Control.StandardColors.DisabledText);

        // Toggle switch.
        FlowPanel toggleRow = CreateRow(ControlFlowDirection.LeftToRight, new Vector2(16, 4));
        _enableCheckbox = new Checkbox
        {
            Text = settings.EnableHotkey.DisplayName,
            Checked = settings.EnableHotkey.Value,
            BasicTooltipText = settings.EnableHotkey.Description,
            Parent = toggleRow
        };
        _enableCheckbox.CheckedChanged += OnEnableCheckedChanged;

        // Notifications switch.
        FlowPanel notifyRow = CreateRow(ControlFlowDirection.LeftToRight, new Vector2(16, 4));
        _notifyCheckbox = new Checkbox
        {
            Text = settings.ShowNotifications.DisplayName,
            Checked = settings.ShowNotifications.Value,
            BasicTooltipText = settings.ShowNotifications.Description,
            Parent = notifyRow
        };
        _notifyCheckbox.CheckedChanged += OnNotifyCheckedChanged;

        // Hotkey assigner.
        _hotkeyAssigner = new KeybindingAssigner(settings.Hotkey.Value)
        {
            KeyBindingName = settings.Hotkey.DisplayName,
            Width = 380,
            NameWidth = 230,
            BasicTooltipText = settings.Hotkey.Description,
            Parent = root
        };
        _hotkeyAssigner.BindingChanged += OnHotkeyBindingChanged;

        AddWrappedLabel(
            root,
            "Press the configured shortcut while Guild Wars 2 is focused to mute or unmute only GW2's audio. The shortcut can be changed by double-clicking the hotkey box above.",
            font12,
            Control.StandardColors.DisabledText);

        _built = true;
        _module.AttachView(this);
    }

    protected override void Unload()
    {
        _built = false;

        if (_enableCheckbox != null)
            _enableCheckbox.CheckedChanged -= OnEnableCheckedChanged;
        if (_notifyCheckbox != null)
            _notifyCheckbox.CheckedChanged -= OnNotifyCheckedChanged;
        if (_hotkeyAssigner != null)
            _hotkeyAssigner.BindingChanged -= OnHotkeyBindingChanged;

        _module.DetachView(this);
    }

    internal void AttachView(GW2SoundToggleSettingsView view)
    {
        // No-op: the module holds the view reference via GetSettingsView.
    }

    internal void DetachView(GW2SoundToggleSettingsView view)
    {
        // No-op.
    }

    private FlowPanel CreateRow(ControlFlowDirection direction, Vector2 controlPadding)
    {
        int width = _root != null ? Math.Max(240, _root.Width - 40) : 300;
        return new FlowPanel
        {
            Width = width,
            HeightSizingMode = SizingMode.AutoSize,
            FlowDirection = direction,
            ControlPadding = controlPadding,
            OuterControlPadding = Vector2.Zero,
            Parent = _root
        };
    }

    private Label AddWrappedLabel(Container parent, string text, BitmapFont font, Color color)
    {
        int width = _root != null ? Math.Max(240, _root.Width - 40) : 300;
        var label = new Label
        {
            Font = font,
            TextColor = color,
            WrapText = true,
            AutoSizeWidth = false,
            AutoSizeHeight = true,
            Width = width,
            Parent = parent
        };
        label.Text = text;
        return label;
    }

    private void OnEnableCheckedChanged(object sender, CheckChangedEvent e)
    {
        if (_settings == null) return;
        _settings.EnableHotkey.Value = e.Checked;
    }

    private void OnNotifyCheckedChanged(object sender, CheckChangedEvent e)
    {
        if (_settings == null) return;
        _settings.ShowNotifications.Value = e.Checked;
    }

    private void OnHotkeyBindingChanged(object sender, EventArgs e)
    {
        GameService.Settings.Save();
    }
}
