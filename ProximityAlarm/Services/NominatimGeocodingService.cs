using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProximityAlarm.Services;

public class NominatimGeocodingService : IGeocodingService
{
    // Public OSM Nominatim instance. Usage policy requires a descriptive User-Agent and
    // caps requests at 1/sec — fine for ad-hoc address lookups in this app.
    // For production volume, point this at a self-hosted Nominatim instance instead.
    private const string BaseUrl = "https://nominatim.openstreetmap.org/search";

    private readonly HttpClient _http;

    public NominatimGeocodingService(HttpClient http)
    {
        _http = http;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("ProximityAlarmApp/1.0 (contact: your-email@example.com)");
    }

    public async Task<IReadOnlyList<GeocodeResult>> SearchAsync(string query, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Array.Empty<GeocodeResult>();

        var url = $"{BaseUrl}?q={Uri.EscapeDataString(query)}&format=jsonv2&limit=5&addressdetails=0";

        using var response = await _http.GetAsync(url, token);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(token);
        var raw = await JsonSerializer.DeserializeAsync<List<NominatimEntry>>(stream, JsonOpts, token);

        if (raw is null) return Array.Empty<GeocodeResult>();

        return raw
            .Where(e => double.TryParse(e.Lat, out _) && double.TryParse(e.Lon, out _))
            .Select(e => new GeocodeResult(
                double.Parse(e.Lat, System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(e.Lon, System.Globalization.CultureInfo.InvariantCulture),
                e.DisplayName ?? query))
            .ToList();
    }

    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    private class NominatimEntry
    {
        [JsonPropertyName("lat")] public string Lat { get; set; } = "";
        [JsonPropertyName("lon")] public string Lon { get; set; } = "";
        [JsonPropertyName("display_name")] public string? DisplayName { get; set; }
    }
}
