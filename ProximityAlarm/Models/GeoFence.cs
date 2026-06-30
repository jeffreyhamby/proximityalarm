namespace ProximityAlarm.Models;

public class GeoFence
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Label { get; set; } = string.Empty;

    /// <summary>Original address/place text the user typed in, if geocoded (vs. picked on map / current location).</summary>
    public string? SourceAddress { get; set; }

    public double Latitude { get; set; }
    public double Longitude { get; set; }

    /// <summary>Trigger radius, in meters.</summary>
    public double RadiusMeters { get; set; } = 500;

    public bool IsActive { get; set; } = true;

    /// <summary>Prevents immediate re-trigger once the alarm has fired, until the user re-arms it or leaves and re-enters.</summary>
    public bool HasTriggered { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
