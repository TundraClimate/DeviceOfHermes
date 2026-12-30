using System.Collections;

namespace DeviceOfHermes;

/// <summary>An advanced FarAreaEffect</summary>
public class AdvancedAreaEffect : FarAreaEffect
{
    /// <summary>Impl Init</summary>
    public override void Init(BattleUnitModel self, params object[] args)
    {
        base.Init(self, args);

        this.state = EffectState.None;
        this.isRunning = false;
    }

    /// <summary>Impl HasIndependentAction</summary>
    public override bool HasIndependentAction => true;

    /// <summary>Default override</summary>
    public override bool ActionPhase(float deltaTime, BattleUnitModel attacker, List<BattleFarAreaPlayManager.VictimInfo> victims, ref List<BattleFarAreaPlayManager.VictimInfo> defenseVictims)
    {
        if (!_init)
        {
            _init = true;

            DefenseVictims = defenseVictims;

            _actions.Push(ActionSeq(attacker, victims));
        }

        DeltaTime = deltaTime;

        if (_elapsed >= _arriveTime)
        {
            _elapsed = 0f;
            _arriveTime = 0f;
        }
        else
        {
            _elapsed += deltaTime;

            return false;
        }

        if (_actions.TryPeek(out var top))
        {
            var res = top.MoveNext();

            if (res)
            {
                if (top.Current is float ws)
                {
                    _arriveTime = ws;
                }

                if (top.Current is IEnumerator nested)
                {
                    _actions.Push(nested);
                }
            }
            else
            {
                _actions.Pop();
            }

        }

        return _actions.Count == 0 && _arriveTime == 0f;
    }

    /// <summary>Coroutine likes ActionPhase</summary>
    public virtual IEnumerator ActionSeq(BattleUnitModel attacker, List<BattleFarAreaPlayManager.VictimInfo> victims)
    {
        yield break;
    }

    private bool _init;

    private float _elapsed;

    private float _arriveTime;

    private Stack<IEnumerator> _actions = new();

    /// <summary>Included deltaTime</summary>
    protected float DeltaTime { get; private set; }

    /// <summary>Included defenseVictims</summary>
    protected List<BattleFarAreaPlayManager.VictimInfo> DefenseVictims { get; private set; } = new();
}

