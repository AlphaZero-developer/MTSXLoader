using System.Collections.Generic;

// Each Unity process starts with empty preferences, including the last selected logo.
public static class SessionPrefs
{
    static readonly Dictionary<string, object> Values = new Dictionary<string, object>();

    static T Read<T>(string key, T fallback) =>
        Values.TryGetValue(key, out var value) && value is T typed ? typed : fallback;

    public static bool HasKey(string key) => Values.ContainsKey(key);
    public static void DeleteKey(string key) => Values.Remove(key);
    public static void Save() { }
    public static int GetInt(string key) => Read(key, 0);
    public static int GetInt(string key, int fallback) => Read(key, fallback);
    public static string GetString(string key) => Read(key, "");
    public static string GetString(string key, string fallback) => Read(key, fallback);
    public static float GetFloat(string key) => Read(key, 0f);
    public static void SetInt(string key, int value) => Values[key] = value;
    public static void SetString(string key, string value) => Values[key] = value;
    public static void SetFloat(string key, float value) => Values[key] = value;
}
