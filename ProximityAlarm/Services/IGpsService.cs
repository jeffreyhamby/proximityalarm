using Microsoft.Maui.Devices.Sensors;

namespace ProximityAlarm.Services;

public interface IGpsService
{
    /// <summary>Raised whenever a new location fix is obtained.</summary>
    event EventHandler<Location>? LocationUpdated;

    /// <summary>Raised when a fix could not be obtained (timeout, permission revoked, etc.).</summary>
    event EventHandler<string>? LocationError;

    bool IsTracking { get; }

    Location? LastKnownLocation { get; }

    Task<bool> RequestPermissionsAsync();

    /// <summary>Starts the background polling loop. Safe to call multiple times (no-op if already tracking).</summary>
    Task StartTrackingAsync();

    void StopTracking();
}
