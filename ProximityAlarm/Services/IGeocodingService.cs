namespace ProximityAlarm.Services;

public record GeocodeResult(double Latitude, double Longitude, string DisplayName);

public interface IGeocodingService
{
    /// <summary>Resolves a free-text address/place query to coordinates via OSM Nominatim.</summary>
    Task<IReadOnlyList<GeocodeResult>> SearchAsync(string query, CancellationToken token = default);
}
