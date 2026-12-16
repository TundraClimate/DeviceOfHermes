using UnityEngine;

namespace DeviceOfHermes;

/// <summary>Prelude of DeviceOfHermes</summary>
public static class Prelude
{
    /// <summary>Log message</summary>
    public static void Log(object message) => Debug.Log(message);

    /// <summary>Log warn message</summary>
    public static void LogWarn(object message) => Debug.LogWarning(message);

    /// <summary>Log error message</summary>
    public static void LogErr(object message) => Debug.LogError(message);
}
