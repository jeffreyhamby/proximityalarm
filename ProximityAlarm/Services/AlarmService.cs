using Plugin.LocalNotification;
using Plugin.LocalNotification.AndroidOption;
using ProximityAlarm.Models;

namespace ProximityAlarm.Services;

public interface IAlarmService
{
    void Fire(GeoFence fence, double distanceMeters);
}

public class AlarmService : IAlarmService
{
    public void Fire(GeoFence fence, double distanceMeters)
    {
        var label = string.IsNullOrWhiteSpace(fence.Label) ? "Destination" : fence.Label;

        var notification = new NotificationRequest
        {
            NotificationId = fence.Id.GetHashCode(),
            Title = "Proximity Alarm",
            Description = $"You're within {fence.RadiusMeters:N0} m of \"{label}\" (now {distanceMeters:N0} m away).",
            ReturningData = fence.Id,
            Android = new AndroidOptions
            {
                ChannelId = "proximity_alarm_channel",
                AutoCancel = false,
                Ongoing = true,
                VibrationPattern = new[] { 0L, 500L, 250L, 500L },
            },
            // Bundled custom alarm tone (see Resources/Raw/alarm_sound.*); falls back to the
            // default notification sound on platforms/configs where it isn't found.
            Sound = "alarm_sound"
        };

        // Fire-and-forget is acceptable here: this runs off the GPS polling thread,
        // and we don't want a notification-service hiccup to break the location loop.
        _ = NotificationCenter.Current.Show(notification);
    }
}
