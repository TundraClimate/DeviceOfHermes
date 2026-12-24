namespace LimbufOfHermes;

/// <summary>A unit buf the BurnProtection</summary>
public class BattleUnitBuf_Limbuf_BurnProtection : LimbufBase
{
    /// <summary>Impl keywordId</summary>
    protected override string keywordId => "LimbufOfHermes_BurnProtection";

    /// <summary>Impl bufType</summary>
    public override KeywordBuf bufType => LimKeywordBuf.BurnProtection;

    /// <summary>Impl positiveType</summary>
    public override BufPositiveType positiveType => BufPositiveType.Positive;

    /// <summary>Impl GetDamageReductionAll</summary>
    public override int GetDamageReductionAll(int dmg, DamageType dmgType, BattleUnitModel attacker, KeywordBuf buf)
    {
        if (this.IsDestroyed() || this._owner.IsImmune(this.bufType))
        {
            return 0;
        }

        if (dmgType is DamageType.Buf && buf == KeywordBuf.Burn)
        {
            return this.stack;
        }

        return base.GetDamageReductionAll(dmg, dmgType, attacker, buf);
    }

    /// <summary>Impl OnRoundEnd</summary>
    public override void OnRoundEnd()
    {
        Destroy();
    }
}
