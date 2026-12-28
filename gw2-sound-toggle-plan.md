# GW2 Sound Toggle — Blish HUD Module Implementation Plan

## 1. Overview

Build a small Blish HUD module that lets a player toggle Guild Wars 2's audio on and off with a configurable keyboard shortcut. The default shortcut should be **Ctrl + S**, providing behavior similar to World of Warcraft's built-in sound toggle.

The module must control **only the Guild Wars 2 audio session** in Windows. It must not mute the Windows master output, the selected audio device, Blish HUD, a browser, voice chat, music players, or any other application.

### Expected user experience

1. The player launches Guild Wars 2 and Blish HUD.
2. The module detects or locates the active Guild Wars 2 audio session.
3. The player presses the configured shortcut (default: `Ctrl + S`).
4. The module toggles the mute state of the GW2 audio session.
5. Pressing the shortcut again restores the session's previous unmuted state by toggling mute off.
6. If the game or its audio session is unavailable, the module fails gracefully and shows a useful notification rather than affecting another audio session.

## 2. Scope and non-goals

### In scope

- A Blish HUD module with a configurable keybinding.
- Default shortcut: `Ctrl + S`.
- Muting and unmuting the GW2 process's Windows audio session.
- Finding the correct session using the GW2 process ID.
- Handling session recreation, game restarts, and missing sessions.
- Optional Blish HUD notifications and a simple settings UI.
- Safe COM interop/resource cleanup if Core Audio COM interfaces are used directly.

### Explicitly out of scope

- Changing the Windows master volume or muting an entire output device.
- Muting Blish HUD.
- Muting all applications or every session on the current audio device.
- Injecting code into GW2, modifying game files, or reading/writing game memory.
- Changing GW2's in-game audio settings or configuration files.
- Implementing audio capture, playback, recording, or mixing.
- Automatically changing volume levels; the initial feature is a mute toggle only.

## 3. Technical approach

### 3.1 Use Windows Core Audio

Use the Windows Core Audio session APIs to locate and control the audio session belonging to the Guild Wars 2 process.

Relevant COM interfaces include:

- `IMMDeviceEnumerator` — enumerate audio endpoints.
- `IMMDevice` — obtain the selected render endpoint.
- `IAudioSessionManager2` — enumerate sessions associated with an endpoint.
- `IAudioSessionEnumerator` — iterate over audio sessions.
- `IAudioSessionControl2` — retrieve the process ID associated with a session.
- `ISimpleAudioVolume` — read and set the session mute state.

The key operation is `ISimpleAudioVolume.SetMute(bool, Guid)`. It changes the mute state of one audio session, not the system-wide output volume.

Implementation options:

1. **Preferred if compatible with the project's target framework:** use a maintained .NET library that wraps Windows Core Audio session management, after checking its license, target-framework compatibility, maintenance status, and whether it exposes process-ID matching and session mute control.
2. **Fallback:** implement the required COM interfaces with explicit interop declarations in a dedicated wrapper. Keep COM details out of the Blish HUD module and UI code.

Do not assume a particular third-party library is available until the project dependencies and compatibility have been checked.

### 3.2 Target the GW2 process, not the whole audio device

The module must identify the GW2 process and match its process ID against the process ID returned by `IAudioSessionControl2`.

Suggested matching procedure:

1. Find running GW2 process instances using the expected executable process name.
2. Enumerate audio sessions on the active render endpoint.
3. For each session, query `IAudioSessionControl2.GetProcessId`.
4. Match the session process ID to a running GW2 process ID.
5. Obtain `ISimpleAudioVolume` for the matching session.
6. Read or set mute only on that session.

Do not select a session merely because its display name contains "Guild Wars 2". Do not select the first session returned by Windows. Process-ID matching is the primary identity check.

If multiple GW2 processes or matching sessions exist, define and test the selection behavior. Prefer a deterministic strategy that does not accidentally toggle unrelated sessions. If the correct session cannot be determined confidently, report that no unambiguous GW2 session was found and do nothing.

### 3.3 Endpoint and session lifecycle

Windows audio sessions are associated with render endpoints. The active output device may change while the game is running.

The implementation should:

- Enumerate the current active render endpoint when resolving a session.
- Re-enumerate endpoints and sessions when a cached session becomes invalid.
- Avoid retaining stale COM objects indefinitely.
- Handle session disappearance and recreation.
- Handle the game starting before its audio session exists.
- Handle a game restart and new process ID.
- Handle an output-device switch.
- Release COM objects and unregister callbacks during disposal.

Do not repeatedly poll at a high frequency. Resolve the session when the user presses the hotkey, with only lightweight caching if useful. If a session-change notification mechanism is implemented, use it to invalidate cached state rather than keeping fragile references alive.

## 4. Proposed architecture

Keep the module intentionally small and separate Blish HUD integration from Windows audio operations.

```text
GW2SoundToggle/
├── GW2SoundToggle.csproj
├── GW2SoundToggleModule.cs
├── Settings/
│   └── ModuleSettings.cs
├── Audio/
│   ├── IAudioSessionController.cs
│   ├── WindowsAudioSessionController.cs
│   ├── AudioSessionInfo.cs
│   └── CoreAudioInterop/
│       └── ... COM declarations, if required
└── README.md
```

### Responsibilities

#### `GW2SoundToggleModule`

- Blish HUD module entry point.
- Register the module settings.
- Register the configurable hotkey through the supported Blish HUD input/keybinding API.
- Subscribe to the hotkey activation event.
- Call the audio controller to toggle the GW2 session.
- Display notifications when enabled by the user.
- Unregister handlers and dispose resources when the module unloads.

#### `ModuleSettings`

Proposed settings:

| Setting | Default | Description |
|---|---:|---|
| Enable hotkey | Enabled | Enables or disables shortcut handling. |
| Hotkey | Ctrl + S | Configurable shortcut, if supported by the Blish HUD keybinding API. |
| Show notifications | Enabled | Shows muted/unmuted and error notifications. |

Use the Blish HUD settings/keybinding facilities supported by the module SDK version. Do not invent a custom global keyboard hook if Blish HUD already provides a suitable keybinding mechanism.

#### `IAudioSessionController`

A small abstraction that makes the audio behavior testable without depending directly on COM in module code.

Suggested operations:

```csharp
public interface IAudioSessionController : IDisposable
{
    AudioToggleResult ToggleGuildWars2Mute();
}
```

The exact return type can be adjusted to match the project's coding conventions. The result should distinguish success, no GW2 process, no matching audio session, ambiguous session, and an audio/API failure.

#### `WindowsAudioSessionController`

- Finds running GW2 process instances.
- Enumerates active render-device sessions.
- Matches sessions by process ID.
- Reads the current mute state.
- Toggles the matching session.
- Handles COM failures and stale sessions.
- Ensures deterministic cleanup of COM resources.

#### `AudioSessionInfo`

A small internal model may contain:

- Process ID.
- Session identifier, if available.
- Current mute state.
- Optional session display name for diagnostics only.

Never use the display name as the sole matching criterion.

## 5. Toggle behavior

The toggle should read the **actual current mute state from Windows** immediately before changing it.

Pseudo-code:

```csharp
public AudioToggleResult ToggleGuildWars2Mute()
{
    var session = FindGuildWars2AudioSession();

    if (session is null)
        return AudioToggleResult.SessionNotFound;

    bool currentlyMuted = session.GetMute();
    bool newMutedState = !currentlyMuted;

    session.SetMute(newMutedState, Guid.Empty);

    return AudioToggleResult.Success(newMutedState);
}
```

This is illustrative pseudocode. The real implementation must follow the chosen wrapper's API and correctly handle COM ownership and errors.

### Why read the actual state?

The player may mute or unmute GW2 using Windows Volume Mixer or another utility. The module must not rely solely on an internal Boolean that can become out of sync.

The module should therefore:
- Read the current session mute state on every hotkey activation.
- Invert that state.
- Apply the new state to the same matched session.
- Report the resulting state only after the API call succeeds.

If the session is not found, do not fall back to muting the master device or another application.

## 6. Blish HUD integration

### 6.1 Keybinding

- Register a module-specific keybinding using the supported Blish HUD input API.
- Set its default to `Ctrl + S`, if the API allows a default combination.
- Allow users to rebind it through the module settings UI.
- Respect the user's enabled/disabled setting.
- Unregister the keybinding or event handler on module unload.
- Avoid registering multiple handlers if the module is reloaded or settings are changed.

Verify the exact keybinding API and supported modifier behavior against the Blish HUD SDK version used by the project.

### 6.2 Shortcut conflicts

`Ctrl + S` may conflict with another module, overlay, or application shortcut. Make the shortcut configurable and document that users can change it if it conflicts.

Do not suppress or intercept unrelated keyboard input beyond what is necessary for the Blish HUD keybinding.

### 6.3 Notifications

When notifications are enabled:

- On successful mute: show `Guild Wars 2 audio muted`.
- On successful unmute: show `Guild Wars 2 audio unmuted`.
- If GW2 is not running: show a concise message such as `Guild Wars 2 is not running`.
- If the game is running but has no matching audio session yet: show `Guild Wars 2 audio session not found`.
- If multiple matching sessions cannot be resolved safely: show an ambiguity/error message.
- On a Windows API failure: show a generic failure message and log technical details for debugging.

Do not show a success notification before `SetMute` has succeeded.

## 7. Error handling and reliability

Handle at least these conditions:

| Condition | Required behavior |
|---|---|
| GW2 is not running | Do nothing; optionally notify. |
| GW2 is running but has not created an audio session | Do nothing; optionally notify. |
| Audio endpoint is unavailable | Do nothing; log/notify. |
| Audio session disappears during toggle | Catch the failure, invalidate cached data, and report failure. |
| GW2 restarts | Discover its new process ID and session on the next toggle. |
| User changes output device | Re-resolve the session on the next toggle. |
| Windows Core Audio returns an error | Catch/log it; never fall back to system-wide mute. |
| Module unloads | Unregister callbacks and release owned resources. |

Use structured logging where available. Avoid swallowing exceptions silently, but do not expose raw COM exception details in user-facing notifications.

## 8. Testing plan

### 8.1 Unit tests

Test the toggle logic through a fake `IAudioSessionController` or a lower-level fake session provider.

- Unmuted session becomes muted.
- Muted session becomes unmuted.
- The current state is read each time rather than relying on stale internal state.
- No session produces a failure result.
- An API exception produces a failure result.
- A failed mute operation does not report success.
- Disabled hotkey does not invoke the controller.

### 8.2 Windows integration tests

Run on Windows with Blish HUD and GW2 installed.

1. Start GW2 and wait until game audio is audible.
2. Press `Ctrl + S`; verify GW2 becomes muted.
3. Press `Ctrl + S` again; verify GW2 audio returns.
4. Play audio in another application while testing; verify it remains audible throughout.
5. Keep Blish HUD notifications enabled; verify Blish HUD sounds/notifications are not muted by the module.
6. Open Windows Volume Mixer and manually mute/unmute GW2; verify the next shortcut press toggles from the actual current state.
7. Restart GW2 and verify the module finds the new session.
8. Change the Windows output device and verify the module can find the GW2 session on the new endpoint.
9. Test pressing the shortcut before GW2's audio session exists.
10. Test unloading/reloading the module and verify there are no duplicate hotkey handlers or lingering COM resources.

### 8.3 Critical isolation test

This is a release-blocking test:

- Play GW2 audio.
- Play audio from a browser or music player.
- Press the module shortcut repeatedly.
- Confirm that **only GW2 audio changes mute state**.
- Confirm that Windows master volume and all other application sessions remain unchanged.

If this test fails, do not release the module.

## 9. Implementation milestones

### Milestone 1 — Project skeleton

- Create the Blish HUD module project using the current supported SDK/template.
- Confirm it builds and loads in Blish HUD.
- Add a minimal module settings panel.
- Verify module lifecycle and unload behavior.

**Acceptance:** The empty module loads, displays settings, and unloads cleanly.

### Milestone 2 — Windows audio session discovery

- Implement or integrate the Core Audio wrapper.
- Enumerate active render endpoints and sessions.
- Retrieve each session's process ID.
- Identify the GW2 session using process-ID matching.
- Add diagnostic logging for discovery results.

**Acceptance:** The module can reliably identify the GW2 audio session without changing any audio state.

### Milestone 3 — Session mute control

- Read the session's current mute state.
- Set mute and unmute on the matched session.
- Handle stale sessions and COM errors.
- Ensure all other application sessions and the master output are untouched.

**Acceptance:** A manual test can mute and unmute only GW2 through the controller.

### Milestone 4 — Hotkey integration

- Register the default `Ctrl + S` keybinding.
- Connect the keybinding event to the audio controller.
- Add the enabled setting and rebind support.
- Prevent duplicate event subscriptions.

**Acceptance:** Pressing the shortcut toggles the GW2 audio session while the game is focused.

### Milestone 5 — Notifications and edge cases

- Add configurable notifications.
- Handle missing game/session, multiple matches, endpoint changes, and game restarts.
- Add logging and resource cleanup.

**Acceptance:** Failure cases are handled without muting any unintended audio.

### Milestone 6 — Validation and packaging

- Run unit tests and Windows integration tests.
- Perform the critical isolation test.
- Verify module metadata, versioning, and packaging.
- Write user-facing installation and configuration instructions.

**Acceptance:** The packaged module loads correctly and passes the isolation test.

## 10. Design constraints for the implementation agent

1. **Never mute the Windows master volume.**
2. **Never mute an entire audio endpoint/device.**
3. **Never mute all sessions returned by the audio session enumerator.**
4. Only call `SetMute` on the session positively matched to a running GW2 process ID.
5. If session identification is uncertain, fail safely and do nothing.
6. Read the actual Windows mute state before toggling.
7. Do not inject into GW2 or modify game files.
8. Keep Windows Core Audio interop isolated from Blish HUD UI and input code.
9. Dispose COM objects and unregister callbacks deterministically.
10. Verify the actual Blish HUD SDK/keybinding API rather than assuming method names from examples or older versions.
11. Keep the initial version focused on mute/unmute; do not add volume sliders or unrelated audio features.

## 11. Definition of done

The module is complete when:

- It loads and unloads correctly in Blish HUD.
- `Ctrl + S` toggles GW2 audio by default.
- The keybinding can be changed by the user.
- Only the GW2 Windows audio session is muted/unmuted.
- Other applications, Blish HUD, and Windows master volume are unaffected.
- The toggle follows the actual session mute state, including changes made outside the module.
- Missing sessions and API errors fail safely.
- Restarting GW2 or changing audio devices does not leave the module stuck on stale session references.
- The critical isolation test passes.
