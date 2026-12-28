using System;
using GW2SoundToggle.Core.Audio;

namespace GW2SoundToggle;

/// <summary>
/// Shows user-facing notifications for mute/unmute and error conditions.
/// </summary>
public interface INotifier
{
    void Notify(string message);
    void NotifyError(string message);
}

/// <summary>
/// Blish HUD notifier implementation.
///
/// UNVERIFIED: The exact Blish HUD notification API for version 1.3.2 could not be
/// confirmed from the available XML documentation. This implementation writes messages
/// to the Blish HUD module log (which is always visible in the Blish HUD console) and
/// is clearly marked where a real toast/overlay notification should replace it.
///
/// To use real Blish HUD notifications, replace the body of Notify/NotifyError with a
/// call such as GameService.Overlay.Notifications.CreateNotification(...) (API name
/// and signature must be verified against the installed Blish_HUD.dll).
/// </summary>
public sealed class BlishHudNotifier : INotifier
{
    private static readonly Blish_HUD.Logger Logger = Blish_HUD.Logger.GetLogger<BlishHudNotifier>();

    public void Notify(string message)
    {
        Logger.Info(message ?? string.Empty);
        // TODO: Replace with real Blish HUD notification, e.g.:
        // GameService.Overlay.Notifications.CreateNotification(message);
    }

    public void NotifyError(string message)
    {
        Logger.Warn(message ?? string.Empty);
        // TODO: Replace with real Blish HUD error notification, e.g.:
        // GameService.Overlay.Notifications.CreateNotification(message, NotificationType.Warning);
    }
}
