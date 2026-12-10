using System.Reflection.Emit;
using LOR_DiceSystem;
using HarmonyLib;
using UnityEngine;

namespace DeviceOfHermes.CustomDice;

internal static class CustomDicePatch
{
    static Harmony harmony = new Harmony("DeviceOfHermes.CustomDice");

    public static void Init()
    {
        Patch(typeof(PatchOnUseCard));
        Patch(typeof(PatchOnEndBattle));
        Patch(typeof(PatchOnLoseParrying));
        Patch(typeof(PatchStandbyResolve));
        Patch(typeof(PatchOnTakeDamage));
        Patch(typeof(PatchClearDices));
        Patch(typeof(PatchStartParrying));
        Patch(typeof(PatchDecision));
        Patch(typeof(PatchOnParryingResultDecided));
        Patch(typeof(PatchOnEndAction));
        Patch(typeof(PatchSetBehaviourResult));
        Patch(typeof(PatchOnDiceRollen));
        Patch(typeof(PatchDiceMin));
        Patch(typeof(PatchDiceMax));
        Patch(typeof(PatchOnBeforeGiveDamage));

        DiceUIChanger.Init();
    }

    private static void Patch(Type ty)
    {
        harmony.CreateClassProcessor(ty).Patch();
    }

    [HarmonyPatch(typeof(BattleUnitModel), "OnUseCard")]
    class PatchOnUseCard
    {
        static void Prefix(BattlePlayingCardDataInUnitModel card)
        {
            foreach (var abi in card.GetDiceBehaviorList().Map(beh => beh.abilityList).Flatten())
            {
                if (abi is UnbreakableDice unb)
                {
                    if (unb._isBreaked)
                    {
                        unb.OnUseBreaked(card);
                    }
                }

                if (abi is RevengeDice rev)
                {
                    rev.OnRevenge(card);
                }
            }

            if (card.owner is not null && UnbreakableDice.Stash.ContainsKey(card.owner))
            {
                UnbreakableDice.Stash.Remove(card.owner);
            }
        }
    }

    [HarmonyPatch(typeof(BattlePlayingCardDataInUnitModel), "OnEndBattle")]
    class PatchOnEndBattle
    {
        static void Prefix(BattlePlayingCardDataInUnitModel __instance)
        {
            var owner = __instance.owner;

            if (owner is null)
            {
                return;
            }

            if (RevengeDice.CurrentRevenge.ContainsValue(__instance))
            {
                RevengeDice.CurrentRevenge.Remove(__instance.owner);
            }

            if (UnbreakableDice.Stash.TryGetValue(owner, out var queue))
            {
                if (queue.Count < 1)
                {
                    return;
                }

                var xmlInfo = queue.Peek().card.card.XmlData;
                var target = queue.Peek().card.target;
                var speed = queue.Peek().card.speedDiceResultValue;

                var usedSlot = queue.Peek().card.slotOrder;
                var earlyTarget = queue.Peek().card.targetSlotOrder;
                var targetSlot = StageController.Instance.GetAllCards()
                    .Find(c => c.owner == target && c.targetSlotOrder == usedSlot && c.slotOrder != earlyTarget)?
                    .Let(c => c.slotOrder) ?? -1;

                var playcard = owner.CreatePlayingCard(xmlInfo, target, targetSlotOrder: targetSlot, speedDiceResultValue: speed)
                    .Also(it =>
                    {
                        it.cardBehaviorQueue = new();
                    });

                while (queue.Count > 0)
                {
                    var beh = queue.Dequeue();

                    var behInCard = beh.behaviourInCard.Copy();

                    behInCard.Dice = behInCard.Min;

                    var newBeh = new BattleDiceBehavior()
                    {
                        card = playcard,
                        behaviourInCard = behInCard,
                        abilityList = beh.abilityList,
                    };

                    foreach (var abi in newBeh.abilityList)
                    {
                        abi.behavior = newBeh;
                    }

                    ref var newFStat = ref _firstStatBonusRef(newBeh);

                    newFStat = _firstStatBonusRef(beh);

                    var dice = beh.abilityList?.OfType<UnbreakableDice>()?.FirstOrDefault()?.statDice;

                    if (dice is not null)
                    {
                        newFStat = dice.StatBonus.Copy();
                    }

                    playcard.cardBehaviorQueue.Enqueue(newBeh);
                }

                StageController.Instance.GetAllCards().Insert(0, playcard);
            }
        }

        static AccessTools.FieldRef<BattleDiceBehavior, DiceStatBonus> _firstStatBonusRef =
            typeof(BattleDiceBehavior).FieldRefAccess<DiceStatBonus>("_firstStatBonus");
    }

    [HarmonyPatch(typeof(BattlePlayingCardDataInUnitModel), "OnLoseParrying")]
    class PatchOnLoseParrying
    {
        static void Postfix(BattlePlayingCardDataInUnitModel __instance)
        {
            var beh = __instance.currentBehavior;
            var owner = __instance.owner;

            if (beh is not null && owner is not null)
            {
                if (UnbreakableDice.IsUnbreakableDice(beh) && !UnbreakableDice.IsBreakedDice(beh))
                {
                    if (!UnbreakableDice.Stash.ContainsKey(owner))
                    {
                        UnbreakableDice.Stash.Add(owner, new());
                    }

                    foreach (var abi in beh.abilityList)
                    {
                        if (abi is UnbreakableDice unb)
                        {
                            unb._isBreaked = true;
                        }
                    }

                    if (beh.TargetDice?.card.speedDiceResultValue is int targetNum)
                    {
                        if (targetNum >= beh.card.speedDiceResultValue)
                        {
                            beh.card.speedDiceResultValue = targetNum + 1;
                        }
                    }

                    UnbreakableDice.Stash[owner].Enqueue(beh);
                }
            }
        }
    }

    [HarmonyPatch(typeof(StageController), "ActivateStartBattleEffectPhase")]
    class PatchStandbyResolve
    {
        static Exception Finalizer(Exception __exception, List<BattlePlayingCardDataInUnitModel> ____allCardList)
        {
            foreach (var card in ____allCardList.AsDefer(out var list))
            {
                if (card.cardAbility is IRevengeCard && card.owner is not null)
                {
                    RevengeDice.AddRevengeCard(card.owner, card);

                    list.Remove(card);

                    continue;
                }

                var behs = card.card.CreateDiceCardBehaviorList();

                List<BattleDiceBehavior> revenges = new();
                List<BattleDiceBehavior> secondlies = new();
                BattleUnitModel? owner = null;

                foreach (var dice in behs)
                {
                    if (dice.Type is BehaviourType.Standby && dice.Detail is BehaviourDetail.Slash or BehaviourDetail.Penetrate or BehaviourDetail.Hit && dice.abilityList.Exists(abi => abi is RevengeDice))
                    {
                        dice.card = card;
                        owner = dice.owner;

                        revenges.Add(dice);
                    }

                    if (dice.Type is BehaviourType.Standby && dice.abilityList.Exists(abi => abi is SecondlyDice))
                    {
                        dice.card = card;

                        secondlies.Add(dice);
                    }
                }

                if (owner is not null)
                {
                    var xmlInfo = revenges[0].card.card.XmlData;

                    RevengeDice.AddRevengeCard(owner, xmlInfo, revenges);
                }

                if (secondlies.Count != 0)
                {
                    SecondlyDice.AddSecondlyDice(card, secondlies);
                }
            }

            foreach (var unit in BattleObjectManager.instance.GetAliveList())
            {
                if (unit?.cardSlotDetail?.keepCard?.cardBehaviorQueue is null)
                {
                    continue;
                }

                List<BattleDiceBehavior> behs = new();

                foreach (var dice in unit.cardSlotDetail.keepCard.cardBehaviorQueue)
                {
                    if (!dice.abilityList.Exists(abi => abi is RevengeDice or SecondlyDice))
                    {
                        behs.Add(dice);
                    }
                }

                unit.cardSlotDetail.keepCard.cardBehaviorQueue.Clear();

                foreach (var dice in behs)
                {
                    unit.cardSlotDetail.keepCard.cardBehaviorQueue.Enqueue(dice);
                }
            }

            return __exception;
        }
    }

    [HarmonyPatch(typeof(BattleUnitModel), "OnTakeDamageByAttack")]
    class PatchOnTakeDamage
    {
        static void Prefix(BattleUnitModel __instance, BattleDiceBehavior atkDice)
        {
            if (!atkDice.owner.IsTargetable(__instance))
            {
                return;
            }

            if (RevengeDice.IsRevengeNow(atkDice.owner))
            {
                return;
            }

            if (!RevengeDice.IsRevengeNow(__instance) && RevengeDice.Cards.TryGetValue(__instance, out var res))
            {
                if (res.Count < 1)
                {
                    return;
                }

                var playcard = res.Peek();

                var speed = atkDice.card.speedDiceResultValue + 1;
                var target = atkDice.owner;

                if (playcard.speedDiceResultValue >= speed)
                {
                    speed = playcard.speedDiceResultValue;
                }

                playcard.Let(it =>
                {
                    it.target = target;
                    it.earlyTarget = target;
                    it.speedDiceResultValue = speed;
                });

                foreach (var beh in playcard.cardBehaviorQueue)
                {
                    if (beh.Type == BehaviourType.Standby)
                    {
                        var newBeh = beh.behaviourInCard.Copy();

                        newBeh.Type = BehaviourType.Atk;

                        beh.behaviourInCard = newBeh;
                    }

                }

                var abis = playcard.cardBehaviorQueue.FlatMap(beh => beh.abilityList.OfType<RevengeDice>());

                abis.Foreach(rev => rev.OnBeforeRevenge(playcard, atkDice));

                if (abis.All(rev => !rev.isReuse))
                {
                    res.Dequeue();
                }
                else
                {
                    abis.Foreach(abi => abi.isReuse = false);
                }

                RevengeDice.CurrentRevenge.Add(__instance, playcard);
                StageController.Instance.GetAllCards().Insert(0, playcard);
            }
        }
    }

    [HarmonyPatch(typeof(StageController), "ArrangeCardsPhase")]
    class PatchClearDices
    {
        static void Prefix()
        {
            RevengeDice.Cards.Clear();
            RevengeDice.CurrentRevenge.Clear();
        }
    }

    [HarmonyPatch(typeof(StageController), "StartParrying")]
    class PatchStartParrying
    {
        static bool Prefix(BattlePlayingCardDataInUnitModel cardA, BattlePlayingCardDataInUnitModel cardB)
        {
            if (cardA.cardBehaviorQueue.Count > 0 && cardA.cardBehaviorQueue.All(beh => beh.abilityList.Exists(abi => abi is RevengeDice)))
            {
                StageController.Instance.StartActionNoPatch(cardA);

                return false;
            }

            if (cardB.cardBehaviorQueue.Count > 0 && cardB.cardBehaviorQueue.All(beh => beh.abilityList.Exists(abi => abi is RevengeDice)))
            {
                StageController.Instance.StartActionNoPatch(cardB);

                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(BattleParryingManager), "Decision")]
    class PatchDecision
    {
        [HarmonyReversePatch]
        public static void Decision(BattleParryingManager __instance)
        {
            IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var target = typeof(BattleParryingManager).Method("ActionPhase");

                var matcher = new CodeMatcher(instructions);

                matcher.MatchStartForward(CodeMatch.IsLdarg(), CodeMatch.Calls(target))
                    .SetOpcodeAndAdvance(OpCodes.Nop)
                    .SetOpcodeAndAdvance(OpCodes.Nop);

                return matcher.Instructions();
            }

            List<CodeInstruction> dummy = new();

            _ = Transpiler(dummy);
        }
    }

    [HarmonyPatch(typeof(BattleParryingManager), "Decision")]
    class PatchOnParryingResultDecided
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var target = typeof(BattleParryingManager).Method("ActionPhase");
            var inject = typeof(PatchOnParryingResultDecided).Method("InjectMethod");

            var matcher = new CodeMatcher(instructions);

            matcher.MatchStartForward(CodeMatch.IsLdarg(), CodeMatch.Calls(target))
                .Insert(
                    new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(matcher.Instruction),
                    new CodeInstruction(OpCodes.Call, inject)
                );

            return matcher.Instructions();
        }

        static void InjectMethod(BattleParryingManager __instance)
        {
            var pRes = _decidedResultRef(__instance);

            Hermes.Say("======");
            Hermes.Say($"ParringResult: {pRes}");

            if (!RerollDice(__instance) || !RerollDice(__instance))
            {
                Hermes.Say($"End parrying");

                return;
            }
        }

        static bool RerollDice(BattleParryingManager __instance)
        {
            var loserTeam = _loserTeamRef(__instance);

            if (loserTeam is null)
            {
                Hermes.Say($"Result is draw");

                return false;
            }

            var loserUsing = loserTeam.playingCard;

            Hermes.Say($"Loser using: {loserUsing.card.XmlData.Name}:{loserUsing.currentBehaviorUI?.Index}");

            if (!SecondlyDice._table.TryGetValue(loserUsing, out var additFields))
            {
                Hermes.Say($"Loser hasen't SecondlyDice");

                return false;
            }

            if ((loserUsing.currentBehavior?.abilityList?.OfType<SecondlyDice>()?.Count() ?? 0) != 0)
            {
                Hermes.Say("Dice was already rerolled");

                return false;
            }

            if (!additFields._secondlyDiceQueue.TryPeek(out var secondly))
            {
                Hermes.Say("secondly is not remaining");

                return false;
            }

            if (loserUsing.currentBehavior is not null)
            {
                Hermes.Say("Hook OnLoseParrying before Reroll");

                loserUsing.OnLoseParrying();

                additFields._tempBehavior = loserUsing.currentBehavior;
            }

            Hermes.Say($"Reroll with new SecondlyDice");

            loserUsing.currentBehavior = secondly.Also(dice =>
            {
                dice.SetIndex(loserUsing.currentBehavior?.Index ?? loserUsing.cardBehaviorQueue.Count);
            });

            PatchDecision.Decision(__instance);

            var newRes = _decidedResultRef(__instance);

            Hermes.Say($"Created new Result: {newRes}");

            return true;
        }
    }

    [HarmonyPatch(typeof(BattleParryingManager), "EndAction")]
    class PatchOnEndAction
    {
        static void Prefix(BattleParryingManager.ParryingTeam ____teamEnemy, BattleParryingManager.ParryingTeam ____teamLibrarian)
        {
            if (SecondlyDice._table.TryGetValue(____teamEnemy.playingCard, out var enemyAdditFields))
            {
                enemyAdditFields.EndAction(____teamEnemy.playingCard);
            }

            if (SecondlyDice._table.TryGetValue(____teamEnemy.playingCard, out var librarianAdditFields))
            {
                librarianAdditFields.EndAction(____teamLibrarian.playingCard);
            }
        }
    }

    [HarmonyPatch(typeof(BattleParryingManager), "SetBehaviourResultData")]
    class PatchSetBehaviourResult
    {
        static void Postfix(BattleParryingManager __instance, BattleParryingManager.ParryingTeam team, BattleParryingManager.ParryingTeam opponentTeam, BattleCardTotalResult result)
        {
            if (team.playingCard is null)
            {
                return;
            }

            if (!SecondlyDice._table.TryGetValue(team.playingCard, out var additFields))
            {
                return;
            }

            var beh = Mem.Take(ref additFields._tempSecondly);

            if (beh is null)
            {
                return;
            }

            if (!opponentTeam.DiceExists())
            {
                return;
            }

            var diceBehaviourResultData = default(DiceBehaviourResultData);
            var parryingDiceType = beh.Detail switch
            {
                BehaviourDetail.Slash or BehaviourDetail.Penetrate or BehaviourDetail.Hit => BattleParryingManager.ParryingDiceType.Attack,
                _ => BattleParryingManager.ParryingDiceType.Defense,
            };

            if (parryingDiceType != BattleParryingManager.ParryingDiceType.Attack)
            {
                if (parryingDiceType == BattleParryingManager.ParryingDiceType.Defense)
                {
                    diceBehaviourResultData.actionType = ActionType.Def;
                }
            }
            else
            {
                diceBehaviourResultData.actionType = ActionType.Atk;
            }

            diceBehaviourResultData.skip = false;
            diceBehaviourResultData.passingEvasion = false;
            diceBehaviourResultData.BreakState = false;

            diceBehaviourResultData.passingEvasion = beh.passingEvasion;
            diceBehaviourResultData.BreakState = beh.breakState;

            diceBehaviourResultData.behaviourDetail = beh.Detail;

            if (beh.card.card.GetSpec().Ranged == CardRange.Far)
            {
                diceBehaviourResultData.range = CardRange.Far;
            }
            else
            {
                diceBehaviourResultData.range = CardRange.Near;
            }

            diceBehaviourResultData.actionDetail = MotionConverter.MotionToAction(beh.behaviourInCard.MotionDetail);

            if (beh.behaviourInCard.MotionDetailDefault != MotionDetail.N && !beh.owner.customBook.ContainsCategory(beh.card.card.GetCategory()))
            {
                diceBehaviourResultData.actionDetail = MotionConverter.MotionToAction(beh.behaviourInCard.MotionDetail);
            }

            diceBehaviourResultData.actionStartDir = ActionDirection.Front;

            var decidedResult = _decidedResultRef(__instance);

            if (decidedResult == BattleParryingManager.ParryingDecisionResult.Draw)
            {
                diceBehaviourResultData.result = Result.Draw;
            }
            else if (decidedResult == BattleParryingManager.ParryingDecisionResult.WinEnemy)
            {
                if (beh.owner.faction is Faction.Enemy)
                {
                    diceBehaviourResultData.result = Result.Win;
                }
                else
                {
                    diceBehaviourResultData.result = Result.Lose;
                }
            }
            else if (beh.owner.faction is Faction.Player)
            {
                diceBehaviourResultData.result = Result.Win;
            }
            else
            {
                diceBehaviourResultData.result = Result.Lose;
            }

            if (diceBehaviourResultData.result == Result.Lose && opponentTeam.GetBehaviourType() == BehaviourType.Atk && diceBehaviourResultData.range != CardRange.Far)
            {
                diceBehaviourResultData.actionDetail = ActionDetail.Damaged;
            }

            result.SetBehaviourResult(diceBehaviourResultData);
        }
    }

    [HarmonyPatch(typeof(RencounterManager), "PrintActivatedAbility")]
    class PatchOnDiceRollen
    {
        static void Prefix(
            BattleCardBehaviourResult ____currentEnemyBehaviourResult,
            BattleCardBehaviourResult ____currentLibrarianBehaviourResult,
            BattleUnitView ____enemy,
            BattleUnitView ____librarian
        )
        {
            PrepareDice(____currentEnemyBehaviourResult, ____enemy);
            PrepareDice(____currentLibrarianBehaviourResult, ____librarian);
        }

        static void PrepareDice(BattleCardBehaviourResult result, BattleUnitView view)
        {
            var playCard = result.playingCard;

            if (playCard is null)
            {
                return;
            }

            if (!SecondlyDice._table.TryGetValue(playCard, out var additFields))
            {
                return;
            }

            if (additFields._uiBehaviorDict.TryGetValue(result.behaviourIdx, out var beh))
            {
                view.diceActionUI.currentDice.PrepareDice(new BattleDiceBehaviourUI(beh));
                view.diceActionUI.currentDice.SetDiceFace(beh.DiceResultValue);
                view.diceActionUI.currentDice.SetDiceValue(true, beh.DiceResultValue);

                additFields._uiBehaviorDict.Remove(result.behaviourIdx);
            }
        }
    }

    [HarmonyPatch(typeof(BattleDiceBehavior), "GetDiceMin")]
    class PatchDiceMin
    {
        [HarmonyReversePatch(HarmonyReversePatchType.Original)]
        static int GetDiceMin(BattleDiceBehavior __instance) => throw new NotImplementedException();

        static Exception Finalizer(Exception __exception, BattleDiceBehavior __instance, ref int __result)
        {
            var targetDice = __instance.TargetDice;

            if (targetDice is null)
            {
                return __exception;
            }

            if (__instance.abilityList.Exists(abi => abi is EqualDice) || targetDice.abilityList.Exists(abi => abi is EqualDice))
            {
                float selfMin = GetDiceMin(__instance);
                float enemMin = GetDiceMin(targetDice);

                var num = Mathf.CeilToInt((selfMin + enemMin) / 2);

                __result = num;
            }

            return __exception;
        }
    }

    [HarmonyPatch(typeof(BattleDiceBehavior), "GetDiceMax")]
    class PatchDiceMax
    {
        [HarmonyReversePatch(HarmonyReversePatchType.Original)]
        static int GetDiceMax(BattleDiceBehavior __instance) => throw new NotImplementedException();

        static Exception Finalizer(Exception __exception, BattleDiceBehavior __instance, ref int __result)
        {
            var targetDice = __instance.TargetDice;

            if (targetDice is null)
            {
                return __exception;
            }

            if (__instance.abilityList.Exists(abi => abi is EqualDice) || targetDice.abilityList.Exists(abi => abi is EqualDice))
            {
                float selfMin = GetDiceMax(__instance);
                float enemMin = GetDiceMax(targetDice);

                var num = Mathf.CeilToInt((selfMin + enemMin) / 2);

                __result = num;
            }

            return __exception;
        }
    }

    [HarmonyPatch(typeof(BattlePlayingCardDataInUnitModel), "BeforeGiveDamage")]
    class PatchOnBeforeGiveDamage
    {
        static Exception Finalizer(Exception __exception, BattlePlayingCardDataInUnitModel __instance, BattleDiceBehavior behavior)
        {
            var target = __instance.target;

            if (target is not null && RevengeDice.Cards.TryGetValue(target, out var res) && res.TryPeek(out var next))
            {
                next.cardBehaviorQueue
                    .FlatMap(card => card.abilityList.OfType<RevengeDice>())
                    .Foreach(abi => abi.OnBeforeDecideRevenge(next, behavior));
            }

            return __exception;
        }
    }

    private static AccessTools.FieldRef<BattleParryingManager, BattleParryingManager.ParryingDecisionResult> _decidedResultRef
        = typeof(BattleParryingManager).FieldRefAccess<BattleParryingManager.ParryingDecisionResult>("_decisionResult");

    private static AccessTools.FieldRef<BattleParryingManager, BattleParryingManager.ParryingTeam> _loserTeamRef
        = typeof(BattleParryingManager).FieldRefAccess<BattleParryingManager.ParryingTeam>("_currentLoserTeam");

    private class DiceUIChanger
    {
        public static void Init()
        {
            Patch(typeof(PatchOnDiceInit));
            Patch(typeof(PatchOnDiceTick));
        }

        [HarmonyPatch(typeof(BattleSimpleActionUI_Dice), "PrepareDice", [typeof(List<BattleCardBehaviourResult>)])]
        class PatchOnDiceInit
        {
            static void Postfix(BattleSimpleActionUI_Dice __instance, List<BattleCardBehaviourResult> battleDiceBehaviorResults)
            {
                if (battleDiceBehaviorResults.Count <= 0)
                {
                    return;
                }

                ChangeDiceUI(__instance, battleDiceBehaviorResults[0].behaviourRawData);
            }
        }

        [HarmonyPatch(typeof(BattleSimpleActionUI_Dice), "PrepareDice", [typeof(BattleDiceBehaviourUI)])]
        class PatchOnDiceTick
        {
            static void Postfix(BattleSimpleActionUI_Dice __instance, BattleDiceBehaviourUI b)
            {
                ChangeDiceUI(__instance, b.behaviourInCard);
            }
        }

        static void ChangeDiceUI(BattleSimpleActionUI_Dice __instance, DiceBehaviour beh)
        {
            var ability = AssemblyManager.Instance.CreateInstance_DiceCardAbility(beh.Script);
            var face = __instance.img_diceFace;
            var center = __instance.imgDetailIcon_Center;

            face.gameObject.GetComponent<_2dxFX_HSV>()?.Let(c => UnityObject.Destroy(c));
            center.gameObject.GetComponent<_2dxFX_HSV>()?.Let(c => UnityObject.Destroy(c));

            if (ability is UnbreakableDice)
            {
                center.sprite = beh.Detail switch
                {
                    BehaviourDetail.Slash => HermesConstants.UnbreakableSlashBeh,
                    BehaviourDetail.Penetrate => HermesConstants.UnbreakablePenetrateBeh,
                    BehaviourDetail.Hit => HermesConstants.UnbreakableHitBeh,
                    _ => center.sprite,
                };

                face.gameObject.AddComponent<_2dxFX_HSV>().Also(c =>
                {
                    c._HueShift = 0f;
                    c._Saturation = 1.55f;
                    c._ValueBrightness = 0.60f;
                });
            }
            else if (ability is RevengeDice)
            {
                face.gameObject.AddComponent<_2dxFX_HSV>().Also(c =>
                {
                    c._HueShift = 90f;
                    c._Saturation = 1.5f;
                    c._ValueBrightness = 1f;
                });

                center.gameObject.AddComponent<_2dxFX_HSV>().Also(c =>
                {
                    c._HueShift = 90f;
                    c._Saturation = 1.5f;
                    c._ValueBrightness = 1f;
                });
            }
            else if (ability is EqualDice)
            {
                center.sprite = beh.Detail switch
                {
                    BehaviourDetail.Slash => HermesConstants.EqualSlashBeh,
                    BehaviourDetail.Penetrate => HermesConstants.EqualPenetrateBeh,
                    BehaviourDetail.Hit => HermesConstants.EqualHitBeh,
                    BehaviourDetail.Guard => HermesConstants.EqualGuardBeh,
                    BehaviourDetail.Evasion => HermesConstants.EqualEvasionBeh,
                    _ => center.sprite,
                };

                face.gameObject.AddComponent<_2dxFX_HSV>().Also(c =>
                {
                    if (beh.Type is BehaviourType.Atk or BehaviourType.Standby)
                    {
                        c._HueShift = 140f;
                        c._Saturation = 5f;
                        c._ValueBrightness = 1f;
                    }
                    else
                    {
                        c._HueShift = -70;
                        c._Saturation = 5f;
                        c._ValueBrightness = 1f;
                    }
                });
            }
        }
    }
}
