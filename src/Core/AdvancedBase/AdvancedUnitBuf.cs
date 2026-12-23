namespace DeviceOfHermes.AdvancedBase;

/// <summary>An advanced <see cref="BattleUnitBuf"/></summary>
/// <remarks>
/// Can replaces <c>BattleUnitBuf</c> into this.
/// </remarks>
/// <example><code>
/// public class BattleUnitBuf_Advance : AdvancedUnitBuf
/// {
/// }
/// </code></example>
public class AdvancedUnitBuf : BattleUnitBuf
{
    static AdvancedUnitBuf()
    {
        BattleBufTracker.Init();
    }

    /// <summary>Initialize UnitBuf</summary>
    /// <remarks>
    /// AdvancedUnitBuf is implemented force initializer.<br/>
    /// Dont calls <c>base.Init(onwer)</c>.
    /// </remarks>
    public sealed override void Init(BattleUnitModel owner)
    {
        base.Init(owner);

        if (DefaultStack > -1)
        {
            this.stack = this.DefaultStack;
        }
    }

    /// <summary>A new initializer</summary>
    public virtual void Init()
    {
    }

    /// <summary>The stack of Unitbuf on inflicted</summary>
    /// <returns>Returns default stack</returns>
    public virtual int DefaultStack => -1;

    /// <summary>Is Unitbuf is instant</summary>
    /// <returns>Is instant buf if true</returns>
    public virtual bool IsInstant { get => false; }

    /// <summary>Is saves this while reception</summary>
    public virtual bool IsSaveWhileReception => false;

    /// <summary>Returns min value of speed dice</summary>
    public virtual int GetSpeedDiceMinAdder()
    {
        return 0;
    }

    /// <summary>Returns max value of speed dice</summary>
    public virtual int GetSpeedDiceMaxAdder()
    {
        return 0;
    }

    /// <summary>The instant buf on inflicted</summary>
    /// <remarks>
    /// Only activates <see cref="IsInstant"/> is true.
    /// </remarks>
    public virtual void OnInstant()
    {
    }

    /// <summary>Other instants on inflicted</summary>
    /// <param name="instant">inflicted other instant</param>
    public virtual void OnOtherInstant(AdvancedUnitBuf instant)
    {
    }

    /// <summary>Unit on round start before <see cref="PassiveAbilityBase.OnRoundStart"/></summary>
    public virtual void OnRoundStartFirst()
    {
    }

    /// <summary>Unit on round start after <see cref="PassiveAbilityBase.OnRoundStartAfter"/></summary>
    public virtual void OnRoundStartLast()
    {
    }

    /// <summary>Unit on start battle</summary>
    public virtual void OnStartBattle()
    {
    }

    /// <summary>Unit on added keyword buf</summary>
    public virtual int OnAddKeywordBufByCard(BattleUnitBuf buf, int stack)
    {
        return 0;
    }

    /// <summary>On unit added keywordbuf</summary>
    public virtual int OnAddKeywordBuf(BattleUnitBuf buf, int stack)
    {
        return 0;
    }

    /// <summary>Reduce all break damage</summary>
    public virtual int GetBreakDamageReductionAll(int dmg, DamageType dmgType, BattleUnitModel attacker)
    {
        return 0;
    }

    /// <summary>Unitbuf stack on changed</summary>
    public virtual void OnStackChange(int last)
    {
    }

    /// <summary>All unitbufs stack on changed</summary>
    public virtual void OnStackChangeAll(BattleUnitBuf buf, int last)
    {
    }

    /// <summary>All unitbufs stack on added</summary>
    public virtual void OnAddBufAll(BattleUnitBuf buf, int addedStack)
    {
    }

    /// <summary>Unitbuf icon on clicked</summary>
    public virtual void OnClick(ClickType ty)
    {
    }

    /// <summary>On unit recover hp</summary>
    public virtual void OnRecoverHp(int recoverAmount)
    {
    }

    /// <summary>On unit take oneside action</summary>
    public virtual BattlePlayingCardDataInUnitModel? BeforeTakeOneSideAction(BattleUnitModel attacker)
    {
        return null;
    }

    /// <summary>On unit take oneside before</summary>
    public virtual void BeforeAlliesTakeOneSideAction(
        BattleUnitModel victim, BattleUnitModel attacker, BattlePlayingCardDataInUnitModel attckCard, ref BattlePlayingCardDataInUnitModel? altCard
    )
    {
    }

    /// <summary>On unit recover play point</summary>
    public virtual void OnRecoverPP(int gain)
    {
    }

    /// <summary>On unit success area attack</summary>
    public virtual void OnSuccessAreaAttack(BattleDiceBehavior behavior, BattleUnitModel target)
    {
    }

    /// <summary>On unit lose health by keyword</summary>
    public virtual void OnLoseHpByKeyword(int losed, KeywordBuf keyword)
    {
    }

    /// <summary>On unit adds keep dice</summary>
    public virtual bool OnAddKeepDice(BattleDiceBehavior behavior)
    {
        return true;
    }

    /// <summary>On unit ends encounter</summary>
    public virtual void OnEndEncounter(BattleUnitModel? target, bool isParrying, bool wasAttacker)
    {
    }

    /// <summary>Returns Healing efficient</summary>
    public virtual int GetHealingAdder(int origin)
    {
        return 0;
    }

    /// <summary>Is nullify heal</summary>
    public virtual bool IsNullifyHealing(int healNum)
    {
        return false;
    }

    /// <summary>Is takes ammo effect with nor far card</summary>
    public virtual bool IsTakeAmmoEffectNotFar(BattlePlayingCardDataInUnitModel card)
    {
        return false;
    }

    /// <summary>On unit instance card used</summary>
    public virtual void OnUseInstantCard(BattleDiceCardModel card, BattleUnitModel target, int targetSlot)
    {
    }

    /// <summary>On other unit instance card used</summary>
    public virtual void OnOtherUseInstantCard(BattleUnitModel unit, BattleDiceCardModel card, BattleUnitModel target, int targetSlot)
    {
    }

    /// <summary>On unit flips emotion coin</summary>
    public virtual void OnFlipEmotionCoin(EmotionCoinType coinType, int num)
    {
    }

    /// <summary>Unit before roll dice with first</summary>
    public virtual void BeforeRollDiceFirst(BattleDiceBehavior behavior)
    {
    }

    /// <summary>Unit before roll dice with last</summary>
    public virtual void BeforeRollDiceLast(BattleDiceBehavior behavior)
    {
    }

    /// <summary>Returns damage reducation</summary>
    public virtual int GetDamageReductionAll(int dmg, DamageType dmgType, BattleUnitModel attacker, KeywordBuf buf)
    {
        return 0;
    }

    /// <summary>On card added to hand</summary>
    public virtual void OnAddCardToHand(BattleDiceCardModel origin, ref BattleDiceCardModel card)
    {
    }

    /// <summary>The clicktype for OnClick</summary>
    public enum ClickType
    {
        /// <summary>Left</summary>
        Left,

        /// <summary>Right</summary>
        Right,

        /// <summary>Middle</summary>
        Middle,
    }

    /// <summary>Last unit the inflict this</summary>
    public BattleUnitModel? LastInflictBy;
}
