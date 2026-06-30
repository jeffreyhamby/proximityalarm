using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;

namespace ProximityAlarm.Services;

public class GpsService : IGpsService
{
    private CancellationTokenSource? _cts;
    private Task? _pollingTask;

    public event EventHandler<Location>? LocationUpdated;
    public event EventHandler<string>? LocationError;

    public bool IsTracking { get; private set; }
    public Location? LastKnownLocation { get; private set; }

    public async Task<bool> RequestPermissionsAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();

        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        }

        if (status != PermissionStatus.Granted)
        {
            // Android won't re-prompt once previously denied — same fallback as the speed limit app.
            if (status == PermissionStatus.Denied)
            {
                AppInfo.ShowSettingsUI();
            }
            return false;
        }

#if ANDROID
        // Background tracking requires the separate ACCESS_BACKGROUND_LOCATION permission on API 29+.
        var bgStatus = await Permissions.CheckStatusAsync<Permissions.LocationAlways>();
        if (bgStatus != PermissionStatus.Granted)
        {
            bgStatus = await Permissions.RequestAsync<Permissions.LocationAlways>();
            if (bgStatus != PermissionStatus.Granted)
            {
                // Foreground-only tracking will still work while the app is visible;
                // alert the caller so the UI can explain the limitation.
                LocationError?.Invoke(this, "Background location not granted; alarm will only check while the app is open.");
            }
        }
#endif

        return true;
    }

    public async Task StartTrackingAsync()
    {
        if (IsTracking) return;

        var granted = await RequestPermissionsAsync();
        if (!granted)
        {
            LocationError?.Invoke(this, "Location permission was not granted.");
            return;
        }

        try
        {
            LastKnownLocation = await Geolocation.GetLastKnownLocationAsync();
            if (LastKnownLocation is not null)
                LocationUpdated?.Invoke(this, LastKnownLocation);
        }
        catch (Exception ex)
        {
            LocationError?.Invoke(this, $"Could not get last known location: {ex.Message}");
        }

        _cts = new CancellationTokenSource();
        IsTracking = true;

#if ANDROID
        Platforms.Android.TrackingService.Start();
#endif

        _pollingTask = Task.Run(() => PollLoopAsync(_cts.Token));
    }

    public void StopTracking()
    {
        IsTracking = false;
        _cts?.Cancel();
        _cts = null;

#if ANDROID
        Platforms.Android.TrackingService.Stop();
#endif
    }

    private async Task PollLoopAsync(CancellationToken token)
    {
        var request = new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(10));

        while (!token.IsCancellationRequested)
        {
            try
            {
                var location = await Geolocation.GetLocationAsync(request, token);
                if (location is not null)
                {
                    LastKnownLocation = location;
                    LocationUpdated?.Invoke(this, location);
                }
            }
            catch (FeatureNotEnabledException)
            {
                LocationError?.Invoke(this, "Device location services are turned off.");
            }
            catch (PermissionException)
            {
                LocationError?.Invoke(this, "Location permission was revoked.");
                break;
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                LocationError?.Invoke(this, $"GPS error: {ex.Message}");
            }

            try
            {
                // Proximity checks don't need second-level resolution like a speed limit lookup does;
                // poll less aggressively to save battery during long-running background tracking.
                await Task.Delay(TimeSpan.FromSeconds(5), token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
