using System.Collections;
using HarmonyLib;
using LOR_DiceSystem;
using TMPro;
using UI;

namespace DeviceOfHermes.UI;

/// <summary>An ui the card reward alarm</summary>
public class CardRewardPopup
{
    static CardRewardPopup()
    {
        var harmony = new Harmony("DeviceOfHermes.UI.CardRewardPopup");

        harmony.CreateClassProcessor(typeof(PatchSetRewardAlarm)).Patch();
        harmony.CreateClassProcessor(typeof(PatchSetRewards)).Patch();
    }

    /// <summary>Open popup ui</summary>
    public static void Open(string txt, List<(LorId id, int num)> list, ConfirmRewardevent? confirmFunc = null)
    {
        var items = list.Map(i => new Wrapped { packageId = i.id.packageId, id = i.id.id, num = i.num }).Cast<FinalRewardCardInfo>().ToList();

        PatchSetRewardAlarm.SetRewardAlarm(UIAlarmPopup.instance, UIAlarmRewardType.TwistedBlue, items, null);

        _txtRef(UIAlarmPopup.instance).text = txt;

        IEnumerator R()
        {
            yield return null;

            PatchSetRewardAlarm.SetRewardAlarm(UIAlarmPopup.instance, UIAlarmRewardType.TwistedBlue, items, confirmFunc);

            _txtRef(UIAlarmPopup.instance).text = txt;
        }

        UIAlarmPopup.instance.StartCoroutine(R());
    }

    static AccessTools.FieldRef<UIAlarmPopup, TextMeshProUGUI> _txtRef
        = typeof(UIAlarmPopup).FieldRefAccess<TextMeshProUGUI>("txt_rewardAlarm");

    [HarmonyPatch(typeof(UIAlarmPopup), "SetRewardAlarm")]
    class PatchSetRewardAlarm
    {
        [HarmonyReversePatch(HarmonyReversePatchType.Original)]
        public static void SetRewardAlarm(UIAlarmPopup __instance, UIAlarmRewardType type, List<FinalRewardCardInfo> rewarditems, ConfirmRewardevent? confirmFunc)
        {
            IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var matcher = new CodeMatcher(instructions);

                matcher.MatchStartForward(CodeMatch.Calls(typeof(UIRewardAlarmCardList).Method("SetData")))
                    .SetInstruction(CodeInstruction.Call(typeof(PatchSetRewardAlarm).Method("SetData")));

                return matcher.Instructions();
            }

            List<CodeInstruction> dummy = new();

            _ = Transpiler(dummy);

            throw new NotImplementedException();
        }

        static void SetData(UIRewardAlarmCardList __instance, List<FinalRewardCardInfo> data)
        {
            _curRowRef(__instance) = 0;

            var list = _rewardListRef(__instance);

            list.Clear();

            foreach (var i in data)
            {
                if (i is Wrapped info && ItemXmlDataList.instance.GetCardItem(info.Id) is not null)
                {
                    var find = list.Find(b => b is Wrapped wrapped && wrapped.Id == info.Id);

                    if (find is not null)
                    {
                        find.num += info.num;
                    }
                    else
                    {
                        list.Add(info);
                    }
                }
                else if (ItemXmlDataList.instance.GetCardItem(i.id) is not null)
                {
                    var find = list.Find(b => b.id == i.id);

                    if (find is not null)
                    {
                        find.num += i.num;
                    }
                    else
                    {
                        list.Add(i);
                    }
                }
            }

            var x2 = _columnRef(__instance) * _slotWidthRef(__instance);
            var y = ((int)__instance.GetType().Method("GetMaxRow").Invoke(__instance, []) + _rownRef(__instance) - 1) * _slotHeightRef(__instance);

            _scrollBarRef(__instance).Let(s =>
            {
                s.SetScrollRectSize(x2, y);
                s.SetWindowPosition(0f, 0f);
            });

            __instance.SelectablePanel.ChildSelectable = _slotListRef(__instance)[0].selectable;
            __instance.UpdateRewardListPage();
        }

        static AccessTools.FieldRef<UIRewardAlarmCardList, int> _curRowRef
            = typeof(UIRewardAlarmCardList).FieldRefAccess<int>("curRow");

        static AccessTools.FieldRef<UIRewardAlarmCardList, List<FinalRewardCardInfo>> _rewardListRef
            = typeof(UIRewardAlarmCardList).FieldRefAccess<List<FinalRewardCardInfo>>("rewardList");

        static AccessTools.FieldRef<UIRewardAlarmCardList, int> _columnRef
            = typeof(UIRewardAlarmCardList).FieldRefAccess<int>("column");

        static AccessTools.FieldRef<UIRewardAlarmCardList, float> _slotWidthRef
            = typeof(UIRewardAlarmCardList).FieldRefAccess<float>("slotWidth");

        static AccessTools.FieldRef<UIRewardAlarmCardList, int> _rownRef
            = typeof(UIRewardAlarmCardList).FieldRefAccess<int>("row");

        static AccessTools.FieldRef<UIRewardAlarmCardList, float> _slotHeightRef
            = typeof(UIRewardAlarmCardList).FieldRefAccess<float>("slotHeight");

        static AccessTools.FieldRef<UIRewardAlarmCardList, UICustomScrollBar> _scrollBarRef
            = typeof(UIRewardAlarmCardList).FieldRefAccess<UICustomScrollBar>("scrollBar");

        static AccessTools.FieldRef<UIOriginCardList, List<UIOriginCardSlot>> _slotListRef
            = typeof(UIOriginCardList).FieldRefAccess<List<UIOriginCardSlot>>("slotList");
    }

    [HarmonyPatch(typeof(UIRewardAlarmCardList), "SetRewardsData")]
    class PatchSetRewards
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var matcher = new CodeMatcher(instructions);

            matcher.MatchEndForward(CodeMatch.Calls(typeof(ItemXmlDataList).Method("get_instance")), CodeMatch.IsLdloc(1), CodeMatch.IsLdfld(typeof(FinalRewardCardInfo).Field("id")), CodeMatch.IsConst(0), CodeMatch.Calls(typeof(ItemXmlDataList).Method("GetCardItem", [typeof(int), typeof(bool)])), CodeMatch.IsNewobj(typeof(DiceCardItemModel).Ctor([typeof(DiceCardXmlInfo)])), CodeMatch.IsStloc(2))
                .Advance(1)
                .Insert(CodeInstruction.Ldloca(2), CodeInstruction.Ldloc(1), CodeInstruction.Call(typeof(PatchSetRewards).Method("InjectMethod")));

            return matcher.Instructions();
        }

        static void InjectMethod(ref DiceCardItemModel card, FinalRewardCardInfo info)
        {
            if (info is Wrapped wrapped && ItemXmlDataList.instance.GetCardItem(wrapped.Id) is DiceCardXmlInfo xml)
            {
                card = new DiceCardItemModel(xml);
            }
        }
    }

    class Wrapped : FinalRewardCardInfo
    {
        public string packageId = "";

        public LorId Id => new LorId(packageId, id);
    }
}
