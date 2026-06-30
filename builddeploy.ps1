dotnet clean ProximityAlarm\ProximityAlarm.csproj
dotnet build ProximityAlarm\ProximityAlarm.csproj -f net9.0-android -c Debug
adb -s ZD222B7KYC uninstall com.proximityalarm.app
adb -s ZD222B7KYC install -r "ProximityAlarm\bin\Debug\net9.0-android\com.proximityalarm.app-Signed.apk"
adb -s ZD222B7KYC shell monkey -p com.proximityalarm.app 1