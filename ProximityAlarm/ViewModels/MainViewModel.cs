using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using ProximityAlarm.Models;
using ProximityAlarm.Services;

namespace ProximityAlarm.ViewModels;

public class MainViewModel : BindableObject
{
    private readonly IGeocodingService _geocoding;
    private readonly IProximityMonitorService _monitor;
    private readonly IGpsService _gps;

    public ObservableCollection<GeoFence> Fences { get; } = new();
    public ObservableCollection<GeocodeResult> SearchResults { get; } = new();

    private string _searchText = string.Empty;
    public string SearchText { get => _searchText; set { _searchText = value; OnPropertyChanged(); } }

    private GeocodeResult? _selectedResult;
    public GeocodeResult? SelectedResult { get => _selectedResult; set { _selectedResult = value; OnPropertyChanged(); } }

    private double _radiusMeters = 500;
    public double RadiusMeters { get => _radiusMeters; set { _radiusMeters = value; OnPropertyChanged(); } }

    private string _label = string.Empty;
    public string Label { get => _label; set { _label = value; OnPropertyChanged(); } }

    private string _statusMessage = string.Empty;
    public string StatusMessage { get => _statusMessage; set { _statusMessage = value; OnPropertyChanged(); } }

    public ICommand SearchCommand { get; }
    public ICommand UseCurrentLocationCommand { get; }
    public ICommand AddFenceCommand { get; }
    public ICommand RemoveFenceCommand { get; }
    public ICommand ReArmFenceCommand { get; }

    public MainViewModel(IGeocodingService geocoding, IProximityMonitorService monitor, IGpsService gps)
    {
        _geocoding = geocoding;
        _monitor = monitor;
        _gps = gps;

        SearchCommand = new Command(async () => await SearchAsync());
        UseCurrentLocationCommand = new Command(async () => await UseCurrentLocationAsync());
        AddFenceCommand = new Command(AddFence, () => SelectedResult is not null);
        RemoveFenceCommand = new Command<GeoFence>(RemoveFence);
        ReArmFenceCommand = new Command<GeoFence>(f => _monitor.ResetTrigger(f.Id));

        _monitor.FenceTriggered += (_, fence) =>
            MainThread.BeginInvokeOnMainThread(() => StatusMessage = $"Alarm fired for \"{fence.Label}\"");

        _monitor.Start();
    }

    private async Task SearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchText)) return;

        StatusMessage = "Searching…";
        SearchResults.Clear();

        try
        {
            var results = await _geocoding.SearchAsync(SearchText);
            foreach (var r in results) SearchResults.Add(r);
            StatusMessage = results.Count == 0 ? "No matches found." : $"{results.Count} result(s).";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Search failed: {ex.Message}";
        }
    }

    private async Task UseCurrentLocationAsync()
    {
        var loc = _gps.LastKnownLocation ?? await Microsoft.Maui.Devices.Sensors.Geolocation.GetLastKnownLocationAsync();
        if (loc is null)
        {
            StatusMessage = "Current location not available yet.";
            return;
        }

        SelectedResult = new GeocodeResult(loc.Latitude, loc.Longitude, "Current location");
        ((Command)AddFenceCommand).ChangeCanExecute();
    }

    private void AddFence()
    {
        if (SelectedResult is null) return;

        var fence = new GeoFence
        {
            Label = string.IsNullOrWhiteSpace(Label) ? SelectedResult.DisplayName : Label,
            SourceAddress = SelectedResult.DisplayName,
            Latitude = SelectedResult.Latitude,
            Longitude = SelectedResult.Longitude,
            RadiusMeters = RadiusMeters
        };

        _monitor.AddFence(fence);
        Fences.Add(fence);

        Label = string.Empty;
        SelectedResult = null;
        SearchText = string.Empty;
        SearchResults.Clear();
        StatusMessage = $"Alarm added: \"{fence.Label}\" within {fence.RadiusMeters:N0} m.";
    }

    private void RemoveFence(GeoFence fence)
    {
        _monitor.RemoveFence(fence.Id);
        Fences.Remove(fence);
    }
}
