namespace LimbufOfHermes;

/// <summary>A unit buf the SinkingProtection</summary>
public class BattleUnitBuf_Limbuf_SinkingProtection : LimbufBase
{
    /// <summary>Impl keywordId</summary>
    protected override string keywordId => "LimbufOfHermes_SinkingProtection";

    /// <summary>Impl bufType</summary>
    public override KeywordBuf bufType => LimKeywordBuf.SinkingProtection;

    /// <summary>Impl positiveType</summary>
    public override BufPositiveType positiveType => BufPositiveType.Positive;

    /// <summary>Impl paramInBufDesc</summary>
    public override int paramInBufDesc => base.paramInBufDesc * 10;

    /// <summary>Impl BeforeRollDice</summary>
    public override void BeforeRollDice(BattleDiceBehavior behavior)
    {
        if (this.IsDestroyed())
        {
            return;
        }

        if (base._owner.IsImmune(LimKeywordBuf.Sinking) || base._owner.IsImmune(this.bufType))
        {
            return;
        }

        if (base._owner.bufListDetail.GetActivatedBuf(LimKeywordBuf.Sinking) is BattleUnitBuf_Limbuf_Sinking sinking)
        {
            var num = sinking.stack.Min(this.stack * 10);

            behavior.ApplyDiceStatBonus(new AdvancedDiceStatBonus { highrollGlobalWeight = num });
        }
    }

    /// <summary>Impl OnRoundEnd</summary>
    public override void OnRoundEnd()
    {
        Destroy();
    }
}
