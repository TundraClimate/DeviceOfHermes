namespace DeviceOfHermes;

/// <summary>A class of Deconstructions</summary>
public static class DeconExtension
{
    /// <summary>Impl LorId</summary>
    public static void Deconstruct(this LorId lid, out string pid, out int id)
    {
        pid = lid.packageId;
        id = lid.id;
    }
}
