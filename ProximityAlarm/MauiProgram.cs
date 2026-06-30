using Microsoft.Extensions.Logging;
using Plugin.LocalNotification;
using ProximityAlarm.Services;
using ProximityAlarm.ViewModels;
using ProximityAlarm.Views;

namespace ProximityAlarm;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseLocalNotification()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // HttpClient for Nominatim (OSM) geocoding requests.
        builder.Services.AddSingleton(new HttpClient());

        builder.Services.AddSingleton<IGpsService, GpsService>();
        builder.Services.AddSingleton<IGeocodingService, NominatimGeocodingService>();
        builder.Services.AddSingleton<IAlarmService, AlarmService>();
        builder.Services.AddSingleton<IProximityMonitorService, ProximityMonitorService>();

        builder.Services.AddSingleton<MainViewModel>();
        builder.Services.AddSingleton<MainPage>();

        return builder.Build();
    }
}
