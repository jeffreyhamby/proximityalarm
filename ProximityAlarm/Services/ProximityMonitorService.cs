using Microsoft.Maui.Devices.Sensors;
using ProximityAlarm.Models;

namespace ProximityAlarm.Services;

public interface IProximityMonitorService
{
    IReadOnlyList<GeoFence> Fences { get; }

    event EventHandler<GeoFence>? FenceTriggered;

    void AddFence(GeoFence fence);
    void RemoveFence(string fenceId);
    void ResetTrigger(string fenceId);
    void Start();
    void Stop();
}

public class ProximityMonitorService : IProximityMonitorService
{
    private readonly IGpsService _gps;
    private readonly IAlarmService _alarm;
    private readonly List<GeoFence> _fences = new();

    public IReadOnlyList<GeoFence> Fences => _fences;

    public event EventHandler<GeoFence>? FenceTriggered;

    public ProximityMonitorService(IGpsService gps, IAlarmService alarm)
    {
        _gps = gps;
        _alarm = alarm;
    }

    public void AddFence(GeoFence fence) => _fences.Add(fence);

    public void RemoveFence(string fenceId) => _fences.RemoveAll(f => f.Id == fenceId);

    public void ResetTrigger(string fenceId)
    {
        var fence = _fences.FirstOrDefault(f => f.Id == fenceId);
        if (fence is not null) fence.HasTriggered = false;
    }

    public void Start()
    {
        _gps.LocationUpdated += OnLocationUpdated;
        _ = _gps.StartTrackingAsync();
    }

    public void Stop()
    {
        _gps.LocationUpdated -= OnLocationUpdated;
        _gps.StopTracking();
    }

    private void OnLocationUpdated(object? sender, Location current)
    {
        foreach (var fence in _fences.Where(f => f.IsActive && !f.HasTriggered))
        {
            var distance = HaversineMeters(
                current.Latitude, current.Longitude,
                fence.Latitude, fence.Longitude);

            if (distance <= fence.RadiusMeters)
            {
                fence.HasTriggered = true;
                _alarm.Fire(fence, distance);
                FenceTriggered?.Invoke(this, fence);
            }
        }
    }

    /// <summary>Great-circle distance between two points, in meters.</summary>
    public static double HaversineMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusM = 6_371_000;

        double dLat = ToRadians(lat2 - lat1);
        double dLon = ToRadians(lon2 - lon1);

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return earthRadiusM * c;
    }

    private static double ToRadians(double deg) => deg * Math.PI / 180.0;
}
