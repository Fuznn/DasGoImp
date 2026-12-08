using Microsoft.Maui.Storage;

namespace DasGoImp.Services;

/// <summary>
/// Default LTFRB passenger fare classification used when opening Estimated Fare.
/// </summary>
public enum PassengerClassification
{
    Regular = 0,
    Student = 1,
    Pwd = 2,
    Senior = 3
}

/// <summary>
/// Persisted commuter and map preferences backed by <see cref="Preferences"/>.
/// </summary>
public static class UserSettingsService
{
    private const string PassengerTypeKey = "dasgo_pref_passenger_type_v1";
    private const string SnapRoadsKey = "dasgo_pref_snap_roads_v1";
    private const string AutoLocateKey = "dasgo_pref_auto_locate_v1";

    public static event Action? SettingsChanged;

    public static PassengerClassification DefaultPassengerType
    {
        get
        {
            var raw = ReadInt(PassengerTypeKey, (int)PassengerClassification.Regular);
            return Enum.IsDefined(typeof(PassengerClassification), raw)
                ? (PassengerClassification)raw
                : PassengerClassification.Regular;
        }
        set
        {
            if (DefaultPassengerType == value)
                return;

            WriteInt(PassengerTypeKey, (int)value);
            SettingsChanged?.Invoke();
        }
    }

    public static bool SnapRoutesToRoads
    {
        get => ReadBool(SnapRoadsKey, true);
        set
        {
            if (SnapRoutesToRoads == value)
                return;

            WriteBool(SnapRoadsKey, value);
            SettingsChanged?.Invoke();
        }
    }

    public static bool AutoLocateOnStart
    {
        get => ReadBool(AutoLocateKey, false);
        set
        {
            if (AutoLocateOnStart == value)
                return;

            WriteBool(AutoLocateKey, value);
            SettingsChanged?.Invoke();
        }
    }

    public static void ResetToDefaults()
    {
        WriteInt(PassengerTypeKey, (int)PassengerClassification.Regular);
        WriteBool(SnapRoadsKey, true);
        WriteBool(AutoLocateKey, false);
        SettingsChanged?.Invoke();
    }

    private static int ReadInt(string key, int fallback)
    {
        try { return Preferences.Default.Get(key, fallback); }
        catch { return fallback; }
    }

    private static void WriteInt(string key, int value)
    {
        try { Preferences.Default.Set(key, value); }
        catch { /* Keep defaults if Preferences is unavailable. */ }
    }

    private static bool ReadBool(string key, bool fallback)
    {
        try { return Preferences.Default.Get(key, fallback); }
        catch { return fallback; }
    }

    private static void WriteBool(string key, bool value)
    {
        try { Preferences.Default.Set(key, value); }
        catch { /* Keep defaults if Preferences is unavailable. */ }
    }
}

