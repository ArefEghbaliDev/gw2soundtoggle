# GW2 Sound Toggle — Blish HUD Module

A small Blish HUD module that toggles **only** Guild Wars 2's Windows audio session on
and off with a configurable keyboard shortcut (default **Ctrl + S**), similar to
World of Warcraft's built-in sound toggle.

## Design constraints (safety first)

The module follows these rules, which are release-blocking:

1. Never mute the Windows master volume.
2. Never mute an entire audio endpoint/device.
3. Never mute every session on the endpoint.
4. Call `ISimpleAudioVolume.SetMute` **only** on the session positively matched to a
   running Guild Wars 2 process ID.
5. If session identification is uncertain, fail safely and mute nothing.
6. Read the actual Windows mute state before toggling (so Volume Mixer changes stay in
   sync).
7. Never inject into GW2 or modify game files.
8. Keep Core Audio COM interop isolated from Blish HUD UI/input code.
9. Dispose COM objects deterministically; unregister callbacks on unload.

## Project structure

```
GW2SoundToggle.sln
├── GW2SoundToggle.Core/              netstandard2.0 — pure audio logic (testable, no COM at runtime)
│   ├── AudioToggleResult.cs          Toggle outcome + result type
│   ├── Audio/
│   │   ├── IAudioSessionController.cs  COM-free abstraction: ToggleGuildWars2Mute()
│   │   ├── IAudioSessionSource.cs      session enumeration (injectable for tests)
│   │   ├── IAudioSessionHandle.cs      single session handle (ProcessId + IsMuted)
│   │   ├── WindowsAudioSessionController.cs  real Core Audio controller
│   │   ├── CoreAudioSessionHandle.cs   wraps IAudioSessionControl2 + ISimpleAudioVolume
│   │   ├── CoreAudioSessionSource.cs   enumerates default render endpoint sessions
│   │   └── CoreAudioInterop/           verified COM declarations (GUIDs + vtable order)
│   │       ├── CoreAudioConstants.cs   verified GUIDs, CLSCTX, process names
│   │       ├── CoreAudioInterfaces.cs  [ComImport] IMMDeviceEnumerator/IMMDevice/
│   │       │                           IAudioSessionManager2/IAudioSessionEnumerator/
│   │       │                           IAudioSessionControl2/ISimpleAudioVolume
│   │       ├── ComReference.cs         deterministic Marshal.ReleaseComObject cleanup
│   │       └── NativeMethods.cs        CoCreateInstance
│   └── Properties/AssemblyInfo.cs    InternalsVisibleTo for tests
├── GW2SoundToggle/                   net472 — Blish HUD module (built against BlishHUD 1.3.2)
│   ├── GW2SoundToggleModule.cs       Module entry point (MEF export, ModuleParameters import)
│   ├── GW2SoundToggleSettingsView.cs Simple settings UI (enable, notifications, hotkey assigner)
│   ├── Notifiers.cs                  User-facing notifications (log-based; see UNVERIFIED note)
│   ├── Settings/ModuleSettings.cs    Enable hotkey, Hotkey (default Ctrl+S), Show notifications
│   ├── manifest.json                 Blish HUD module manifest
│   └── GW2SoundToggle.csproj
├── GW2SoundToggle.Tests/             net6.0 — xUnit tests (fake session source; no COM/Windows/GW2)
│   ├── AudioControllerTests.cs       11 unit tests
│   ├── FakeAudioSessionSource.cs     Fake IAudioSessionSource + IAudioSessionHandle
│   └── GW2SoundToggle.Tests.csproj
└── README.md
```

## Build

### Prerequisites

- .NET SDK (tested with .NET 10). The module targets **net472** using the
  `Microsoft.NETFramework.ReferenceAssemblies` NuGet package, so no .NET Framework
  developer pack is required on the build machine.

### Build everything

```powershell
dotnet build GW2SoundToggle.sln
```

This produces `GW2SoundToggle.bhm` (a zipped Blish HUD module package) in the
`GW2SoundToggle\bin\Debug\` or `...\Release\` folder, along with `manifest.json`.

### Run unit tests

```powershell
dotnet test GW2SoundToggle.sln
```

Tests use a fake `IAudioSessionSource` — no COM, no Windows audio, no Guild Wars 2
required. All 11 tests pass.

## Usage

1. Build the module and install `GW2SoundToggle.bhm` (or the unpacked folder with
   `manifest.json` and `GW2SoundToggle.dll`) into your Blish HUD `modules` folder.
2. Enable the module in Blish HUD.
3. Open the module settings; the shortcut defaults to **Ctrl + S** and can be rebound
   by double-clicking the hotkey box.
4. Press the shortcut while Guild Wars 2 is running to mute/unmute **only** GW2's audio.
5. Notifications (when enabled) report muted/unmuted, "not running", "session not found",
   ambiguous-session, and API failures.

## How it works (per plan)

On each hotkey press the module:

1. Finds running Guild Wars 2 processes (`Gw2.exe` / `Gw2-64.exe`).
2. Gets the current default Windows render endpoint.
3. Enumerates its audio sessions and matches each session's process ID (via
   `IAudioSessionControl2.GetProcessId`) against a GW2 process ID.
4. Reads the session's **actual** mute state (`ISimpleAudioVolume.GetMute`), inverts it,
   and writes it back (`ISimpleAudioVolume.SetMute`) on the matched session only.

Nothing is cached across calls, so game restarts, session recreation, and output-device
switches are handled by re-resolving on the next press.

## Blish HUD SDK verification

This module was implemented against **BlishHUD 1.3.2** (available in the local NuGet
cache) and follows the ZoomKeeper reference module pattern:

- `[Export(typeof(Module))]` + `[ImportingConstructor]` with `[Import("ModuleParameters")]`
- `LoadAsync()` / `OnModuleLoaded()` / `Unload()` lifecycle
- `SettingEntry<T>` with `DefineSetting(name, default, () => displayName, () => description)`
- `SettingEntry<T>.SettingChanged` event
- `KeyBinding` with `.Activated` event and `.Enabled` property
- `Logger.GetLogger<T>()` for logging
- `manifest.json` with `namespace`, `manifest_version`, `dependencies`

### ⚠️ UNVERIFIED: Notifications

The exact Blish HUD notification/toast API for version 1.3.2 could not be confirmed
from the available XML documentation. `Notifiers.cs` currently writes messages to the
Blish HUD module log (always visible in the Blish HUD console) and is clearly marked
with `TODO` comments where a real overlay notification should replace it. Before
shipping, verify the notification API against the installed `Blish_HUD.dll` and update
`BlishHudNotifier.Notify`/`NotifyError` accordingly.

## Testing

### Unit tests

11 tests pass standalone (fake `IAudioSessionSource`, no COM, no Windows required):

- Unmuted session becomes muted; muted session becomes unmuted
- Toggle reads actual state each time (not cached internal state)
- No GW2 process → `ProcessNotFound`
- GW2 running but no session → `SessionNotFound`
- Multiple matching sessions → `Ambiguous`, nothing muted
- Non-GW2 sessions are ignored and disposed
- GetMute/SetMute failures → `ApiFailure`, success not reported
- Session enumeration failure → `ApiFailure`

### Critical isolation test (manual, release-blocking)

Run on Windows with Guild Wars 2 and Blish HUD installed:

1. Play GW2 audio and audio from a browser/music player.
2. Press the shortcut repeatedly.
3. Confirm **only GW2 audio changes mute state**.
4. Confirm Windows master volume and all other application sessions remain unchanged.

If this test fails, do not release the module.
