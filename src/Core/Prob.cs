namespace DeviceOfHermes;

/// <summary>Prob class</summary>
public static class Prob
{
    /// <summary>Returns true 50%</summary>
    public static bool Either => RandomUtil.valueForProb > 0.5f;

    /// <summary>Returns true if succ prob</summary>
    public static bool Success(float percentage) => RandomUtil.valueForProb > percentage / 100f;
}
