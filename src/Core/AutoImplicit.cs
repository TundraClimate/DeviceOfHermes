namespace DeviceOfHermes;

/// <summary>An attribute of auto implements the implicit operator</summary>
[AttributeUsage(AttributeTargets.Class)]
public class AutoImplicitAttribute(string body, params Type[] targets) : Attribute
{
    /// <summary>body</summary>
    public string body = body;

    /// <summary>targets</summary>
    public Type[] targets = targets;
}
