# I Am Away

## Build
1. Install XIVLauncher and run the game once with Dalamud enabled.
2. Install the .NET 10 SDK (10.0.101 or newer).
3. In this folder run: `dotnet build -c Release`

## Load
1. In game, open `/xlsettings` > Experimental > Dev Plugin Locations.
2. Add the full path to the built `IAmAway.dll` (under `bin`), then save.
3. Open `/xlplugins` > Dev Tools and enable I Am Away.

## Use
- `/iamaway` opens settings
- `/iamaway on`, `/iamaway off`, `/iamaway toggle`
