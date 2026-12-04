using HarmonyLib;
using UI;

namespace DeviceOfHermes;

internal static class DeckEquipUIMonitor
{
    internal static void Init()
    {
        var harmony = new Harmony("DeviceOfHermes.DeckEquipUIMonitor");

        harmony.CreateClassProcessor(typeof(PatchOnLoadTypes)).Patch();
        harmony.CreateClassProcessor(typeof(PatchOnSetData)).Patch();
        harmony.CreateClassProcessor(typeof(PatchOnInit)).Patch();
        harmony.CreateClassProcessor(typeof(PatchOnInsertCard)).Patch();
        harmony.CreateClassProcessor(typeof(PatchOnRemoveCard)).Patch();
    }

    static List<DeckEquipUIHandler> handlers = new();

    [HarmonyPatch(typeof(AssemblyManager), "LoadTypesFromAssembly")]
    class PatchOnLoadTypes
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var matcher = new CodeMatcher(instructions);

            matcher.MatchEndForward(CodeMatch.IsLdloc(0), CodeMatch.IsLdloc(1), CodeMatch.IsLdelem(), CodeMatch.IsStloc(2))
                .Advance(1)
                .Insert(CodeInstruction.Ldloc(2), CodeInstruction.Call(typeof(PatchOnLoadTypes).Method("InjectMethod")));

            return matcher.Instructions();
        }

        static void InjectMethod(Type type)
        {
            if (type.IsSubclassOf(typeof(DeckEquipUIHandler)))
            {
                try
                {
                    var handler = (DeckEquipUIHandler)Activator.CreateInstance(type);

                    handlers.Add(handler);
                }
                catch
                {
                    Hermes.Say($"Type:{type.FullName} has not default constructor.", MessageLevel.Warn);
                }
            }
        }
    }

    [HarmonyPatch(typeof(UIEquipDeckCardList), "SetData")]
    class PatchOnSetData
    {
        static Exception Finalizer(Exception __exception, UIEquipDeckCardList __instance, UnitDataModel unitdata)
        {
            handlers.ForEach(h =>
            {
                h.cardList = __instance;

                h.OnRefresh(unitdata);
            });

            return __exception;
        }
    }

    [HarmonyPatch(typeof(UIEquipDeckCardList), "OpenInit")]
    class PatchOnInit
    {
        static Exception Finalizer(Exception __exception, UIEquipDeckCardList __instance)
        {
            handlers.ForEach(h =>
            {
                h.cardList = __instance;

                h.OnInit();
            });

            return __exception;
        }
    }

    [HarmonyPatch(typeof(UIEquipDeckCardList), "InsertCardSlot")]
    class PatchOnInsertCard
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var matcher = new CodeMatcher(instructions);

            matcher.MatchEndForward(CodeMatch.IsLdarg(0), CodeMatch.IsConst(1), CodeMatch.IsStfld(typeof(UIEquipDeckCardList).Field("changed")))
                .Advance(1)
                .Insert(CodeInstruction.Instance, CodeInstruction.Ldarg(1), CodeInstruction.Call(typeof(PatchOnInsertCard).Method("InjectMethod")));

            return matcher.Instructions();
        }

        static void InjectMethod(UIEquipDeckCardList __instance, UIInvenCardSlot cardslot)
        {
            handlers.ForEach(h =>
            {
                h.cardList = __instance;

                h.OnInsertCard(cardslot.CardModel);
            });
        }
    }

    [HarmonyPatch(typeof(UIEquipDeckCardList), "RemoveCardSlot")]
    class PatchOnRemoveCard
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var matcher = new CodeMatcher(instructions);

            matcher.MatchEndForward(CodeMatch.IsLdarg(0), CodeMatch.IsConst(1), CodeMatch.IsStfld(typeof(UIEquipDeckCardList).Field("changed")))
                .Advance(1)
                .Insert(CodeInstruction.Instance, CodeInstruction.Ldarg(1), CodeInstruction.Call(typeof(PatchOnRemoveCard).Method("InjectMethod")));

            return matcher.Instructions();
        }

        static void InjectMethod(UIEquipDeckCardList __instance, UIOriginCardSlot slot)
        {
            handlers.ForEach(h =>
            {
                h.cardList = __instance;

                h.OnRemoveCard(slot.CardModel);
            });
        }
    }
}
