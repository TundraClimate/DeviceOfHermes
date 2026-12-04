using HarmonyLib;

namespace DeviceOfHermes;

/// <summary>Utility class the inventory models</summary>
public static class Inventory
{
    static Inventory()
    {
        var harmony = new Harmony("DeviceOfHermes.Inventory");

        harmony.CreateClassProcessor(typeof(PatchInitLibrary)).Patch();
    }

    /// <summary>Add books</summary>
    public static void AddBook(LorId id, int num, int max = -1)
    {
        if (!bInit)
        {
            onInit += () => AddBook(id, num, max);

            return;
        }

        var cur = BookInventoryModel.Instance.GetBookCount(id);

        num = max == -1 || cur + num <= max ? num : max - cur;

        foreach (var _ in 0..num)
        {
            BookInventoryModel.Instance.CreateBook(id);
        }
    }

    /// <summary>Add dropbook</summary>
    public static void AddDropBook(LorId id, int num, int max = -1)
    {
        if (!bInit)
        {
            onInit += () => AddDropBook(id, num, max);

            return;
        }

        var cur = DropBookInventoryModel.Instance.GetBookCount(id);

        num = max == -1 || cur + num <= max ? num : max - cur;

        DropBookInventoryModel.Instance.AddBook(id, num);
    }

    /// <summary>Add cards</summary>
    public static void AddCard(LorId id, int num, int max = -1)
    {
        if (!bInit)
        {
            onInit += () => AddCard(id, num, max);

            return;
        }

        var cur = InventoryModel.Instance.GetCardCount(id);

        num = max == -1 || cur + num <= max ? num : max - cur;

        InventoryModel.Instance.AddCard(id, num);
    }

    static bool bInit;

    static event Action onInit = () => { };

    [HarmonyPatch(typeof(DropBookInventoryModel), "LoadFromSaveData")]
    class PatchInitLibrary
    {
        static Exception Finalizer(Exception __exception)
        {
            if (!bInit)
            {
                bInit = true;

                onInit.Invoke();
            }

            return __exception;
        }
    }
}
