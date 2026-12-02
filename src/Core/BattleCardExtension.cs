using HarmonyLib;
using LOR_DiceSystem;

namespace DeviceOfHermes;

/// <summary>A extension of BattleCard</summary>
public static class BattleCardExtension
{
    static BattleCardExtension()
    {
        var harmony = new Harmony("DeviceOfHermes.BattleCardExtension");

        harmony.CreateClassProcessor(typeof(PatchIsBulletId)).Patch();
    }

    extension(BattleUnitModel owner)
    {
        /// <summary>Creates new <see cref="BattlePlayingCardDataInUnitModel"/></summary>
        public BattlePlayingCardDataInUnitModel CreatePlayingCard(
            DiceCardXmlInfo cardInfo,
            BattleUnitModel? target = null,
            int targetSlotOrder = -1,
            int speedDiceResultValue = 0,
            List<BattleUnitModel>? subTargets = null
        )
        {
            var card = BattleDiceCardModel.CreatePlayingCard(cardInfo);

            card.owner = owner;

            var playcard = new BattlePlayingCardDataInUnitModel()
            {
                owner = owner,
                card = card,
                target = target,
                targetSlotOrder = targetSlotOrder,
                earlyTarget = target,
                earlyTargetOrder = targetSlotOrder,
                cardAbility = card.CreateDiceCardSelfAbilityScript(),
                cardBehaviorQueue = new(),
                speedDiceResultValue = speedDiceResultValue,
                subTargets = subTargets?
                    .Filter(unit => unit != owner)
                    .Map(unit => new BattlePlayingCardDataInUnitModel.SubTarget()
                    {
                        target = unit,
                        targetSlotOrder = RandomUtil.Range(0, unit.speedDiceResult.Count)
                    })
                    .Collect()
            };

            playcard.cardAbility?.card = playcard;

            foreach (var (i, beh) in cardInfo.DiceBehaviourList.Enumerate())
            {
                playcard.cardBehaviorQueue.Enqueue(playcard.CreateBattleDiceBehavior(beh, i));
            }

            return playcard;
        }

        /// <summary>Add card to AllcardList and set currentDiceAction</summary>
        public void UseCard(BattleUnitModel target, BattlePlayingCardDataInUnitModel playcard, bool originalSpeed = false)
        {
            if (target == owner || !target.IsTargetable(owner))
            {
                return;
            }

            var allCards = StageController.Instance.GetAllCards();
            var speed = (allCards.Count != 0).Then(() => allCards.Max(c => c.speedDiceResultValue)) + 1;

            if (!originalSpeed)
            {
                playcard.speedDiceResultValue = speed;
            }

            playcard.target = target;

            allCards.Insert(0, playcard);

            if (playcard.owner?.currentDiceAction is null)
            {
                playcard.owner?.currentDiceAction = playcard;
            }
        }

        /// <summary>Add card to AllcardList and set currentDiceAction</summary>
        public void UseCard(BattleUnitModel target, LorId cardId, bool originalSpeed = false)
        {
            if (ItemXmlDataList.instance.GetCardItem(cardId, true) is not DiceCardXmlInfo info)
            {
                return;
            }

            var card = owner.CreatePlayingCard(info);

            owner.UseCard(target, card, originalSpeed);
        }
    }

    extension(BattlePlayingCardDataInUnitModel playcard)
    {
        /// <summary>Creates new <see cref="BattleDiceBehavior"/></summary>
        public BattleDiceBehavior CreateBattleDiceBehavior(
            DiceBehaviour behaviour,
            int idx = -1
        )
        {
            var beh = new BattleDiceBehavior()
            {
                card = playcard,
                behaviourInCard = behaviour,
                abilityList = string.IsNullOrEmpty(behaviour.Script) ?
                    new() : [AssemblyManager.Instance.CreateInstance_DiceCardAbility(behaviour.Script)],
            };

            foreach (var abi in beh.abilityList)
            {
                abi.behavior = beh;
            }

            beh.SetIndex(0 > idx ? playcard?.cardBehaviorQueue?.Last()?.Index ?? 0 : idx);

            return beh;
        }

        /// <summary>Applies dice ability</summary>
        public void ApplyDiceAbility<T>(Predicate<DiceMatch> match)
            where T : DiceCardAbilityBase, new()
        {
            playcard.ForeachQueue(match, dice => dice.AddAbility(new T()));
        }

        /// <summary>Returns true if card has keyword</summary>
        public bool HasKeyword(string keyword)
        {
            if (playcard.card?.XmlData is DiceCardXmlInfo xml)
            {
                if (xml.Keywords?.Contains(keyword) == true)
                {
                    return true;
                }

                if (BattleCardAbilityDescXmlList.Instance?.GetAbilityKeywords(xml)?.Contains(keyword) == true)
                {
                    return true;
                }

                foreach (var dice in xml.DiceBehaviourList)
                {
                    if (BattleCardAbilityDescXmlList.Instance?.GetAbilityKeywords_byScript(dice.Script)?.Contains(keyword) == true)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }

    extension(BattleDiceBehavior dice)
    {
        /// <summary>Returns dice stat bonus</summary>
        public DiceStatBonus GetStatBonus() => _diceStatRef(dice);
    }

    extension(BattleDiceCardModel card)
    {
        /// sets is bullet card
        public void EnableIsBulletId(bool enable)
        {
            if (enable)
            {
                bulletAppends.Add(card.GetID());
            }
            else
            {
                bulletAppends.Remove(card.GetID());
            }
        }
    }

    extension(LorId card)
    {
        /// sets is bullet card
        public void EnableIsBulletId(bool enable)
        {
            if (enable)
            {
                bulletAppends.Add(card);
            }
            else
            {
                bulletAppends.Remove(card);
            }
        }
    }

    static AccessTools.FieldRef<BattleDiceBehavior, DiceStatBonus> _diceStatRef
        = typeof(BattleDiceBehavior).FieldRefAccess<DiceStatBonus>("_statBonus");

    static HashSet<LorId> bulletAppends = new();

    [HarmonyPatch(typeof(ThumbBulletClass), "IsBulletId")]
    class PatchIsBulletId
    {
        static Exception Finalizer(Exception __exception, ref bool __result, LorId id)
        {
            __result |= bulletAppends.Contains(id);

            return __exception;
        }
    }
}
