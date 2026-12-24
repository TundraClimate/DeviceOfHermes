namespace LimbufOfHermes;

/// <summary>A unit buf the BleedVulnerable</summary>
public class BattleUnitBuf_Limbuf_BleedVulnerable : LimbufBase
{
    /// <summary>Impl keywordId</summary>
    protected override string keywordId => "LimbufOfHermes_BleedVulnerable";

    /// <summary>Impl bufType</summary>
    public override KeywordBuf bufType => LimKeywordBuf.BleedVulnerable;

    /// <summary>Impl positiveType</summary>
    public override BufPositiveType positiveType => BufPositiveType.Negative;

    /// <summary>Impl GetDamageReductionAll</summary>
    public override int GetDamageReductionAll(int dmg, DamageType dmgType, BattleUnitModel attacker, KeywordBuf buf)
    {
        if (this.IsDestroyed() || this._owner.IsImmune(this.bufType))
        {
            return 0;
        }

        if (dmgType is DamageType.Buf && buf == KeywordBuf.Bleeding)
        {
            return -this.stack;
        }

        return base.GetDamageReductionAll(dmg, dmgType, attacker, buf);
    }

    /// <summary>Impl OnRoundEnd</summary>
    public override void OnRoundEnd()
    {
        Destroy();
    }
}
