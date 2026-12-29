using LOR_DiceSystem;
using HarmonyLib;

namespace DeviceOfHermes;

/// <summary>A modifier module the card limit</summary>
public class CardLimitModifier : DeckEquipUIHandler
{
    static CardLimitModifier()
    {
        var harmony = new Harmony("DeviceOfHermes.CardLimitModifier");

        harmony.CreateClassProcessor(typeof(PatchCardLimit)).Patch();
        harmony.CreateClassProcessor(typeof(PatchCardLimitUI)).Patch();
    }

    /// <summary>Sets card limit in deck</summary>
    public static void SetCardLimitInDeck(LorId card, int num, Predicate<UnitDataModel>? predicate = null)
    {
        predicate ??= _ => true;

        cardLimit[card] = (num, predicate);
    }

    /// <summary>Impl OnRefresh</summary>
    public override void OnRefresh(UnitDataModel unit)
    {
        currentModel = unit;
    }

    static UnitDataModel? currentModel;

    static Dictionary<LorId, (int limit, Predicate<UnitDataModel> predicate)> cardLimit = new();

    [HarmonyPatch(typeof(DiceCardXmlInfo), "get_Limit")]
    class PatchCardLimit
    {
        static Exception Finalizer(Exception __exception, ref int __result, DiceCardXmlInfo __instance)
        {
            if (cardLimit.TryGetValue(__instance.id, out var lim) && currentModel is UnitDataModel unit && lim.predicate(unit))
            {
                __result = lim.limit;
            }

            return __exception;
        }
    }

    [HarmonyPatch(typeof(DiceCardItemModel), "GetLimit")]
    class PatchCardLimitUI
    {
        static Exception Finalizer(Exception __exception, ref int __result, DiceCardItemModel __instance)
        {
            if (cardLimit.TryGetValue(__instance.GetID(), out var lim) && currentModel is UnitDataModel unit && lim.predicate(unit))
            {
                __result = lim.limit;
            }

            return __exception;
        }
    }
}
