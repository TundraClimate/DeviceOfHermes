using System.Collections;
using Battle.CreatureEffect;
using Battle.DiceAttackEffect;
using UnityEngine;
using HarmonyLib;
using LOR_DiceSystem;
using LOR_XML;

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

        var isEnd = _actions.Count == 0 && _arriveTime == 0f;

        if (isEnd)
        {
            UnityObject.Destroy(this.gameObject);
        }

        return isEnd;
    }

    /// <summary>Coroutine likes ActionPhase</summary>
    public virtual IEnumerator ActionSeq(BattleUnitModel attacker, List<BattleFarAreaPlayManager.VictimInfo> victims)
    {
        yield break;
    }

    /// <summary>Give damage if win</summary>
    protected void GiveDamage(BattleUnitModel attacker, BattleFarAreaPlayManager.VictimInfo target)
    {
        if (target.unitModel.IsDead())
        {
            return;
        }

        var shouldTakeDamage = false;

        if (attacker?.currentDiceAction?.card?.GetSpec()?.Ranged == CardRange.FarArea)
        {
            var sum = target.playingCard?.GetDiceBehaviorList().Sum(dice => dice.DiceResultValue);

            shouldTakeDamage = attacker.currentDiceAction.currentBehavior?.DiceResultValue > sum;

            if (shouldTakeDamage && target.playingCard is not null)
            {
                target.cardDestroyed = true;
            }
            else if (!DefenseVictims.Contains(target))
            {
                DefenseVictims.Add(target);
            }
        }
        else if (attacker?.currentDiceAction?.card?.GetSpec()?.Ranged == CardRange.FarAreaEach)
        {
            shouldTakeDamage =
                target.playingCard?.currentBehavior is null ||
                attacker.currentDiceAction.currentBehavior.DiceResultValue > target.playingCard.currentBehavior.DiceResultValue;

            if (shouldTakeDamage && target.playingCard?.currentBehavior is not null)
            {
                target.destroyedDicesIndex.Add(attacker.currentDiceAction.currentBehavior.Index);
            }
            else if (!DefenseVictims.Contains(target))
            {
                DefenseVictims.Add(target);
            }
        }

        if (!shouldTakeDamage)
        {
            return;
        }

        attacker?.currentDiceAction?.currentBehavior?.GiveDamage(target.unitModel);

        if (target.unitModel.IsDead())
        {
            target.unitModel.view.DisplayDlg(DialogType.DEATH, [_self]);
        }

        BattleManagerUI.Instance.ui_unitListInfoSummary.UpdateCharacterProfile(target.unitModel, target.unitModel.faction, target.unitModel.hp, target.unitModel.breakDetail.breakGauge, null);
        BattleManagerUI.Instance.ui_unitListInfoSummary.UpdateCharacterProfile(attacker, _self.faction, _self.hp, _self.breakDetail.breakGauge, null);
    }

    /// <summary>Prints effect</summary>
    protected DiceAttackEffect? PrintEffect(string effectRes, BattleUnitView self, BattleUnitView opponent, float scale = 1f)
    {
        return DiceEffectManager.Instance?.CreateBehaviourEffect(effectRes, scale, self, opponent, 1f)?.Also(eff => eff.SetLayer("Effect"));
    }

    /// <summary>Prints sound</summary>
    protected void PrintSound(ActionDetail sound, BattleUnitView self, bool parryWin = true)
    {
        self?.charAppearance?.soundInfo?.PlaySound(MotionConverter.ActionToMotion(sound), parryWin);
    }

    /// <summary>Prints sound</summary>
    protected void PrintSound(string sound, BattleUnitView self)
    {
        PrintSound(Resources.Load<AudioClip>($"Sounds/MotionSound/{sound}"), self);
    }

    /// <summary>Prints sound</summary>
    protected void PrintSound(AudioClip audio, BattleUnitView self)
    {
        if (self?.charAppearance?.soundInfo is CharacterSound csnd && _soundPrefabRef(csnd) is BattleEffectSound pref)
        {
            var be = UnityObject.Instantiate<BattleEffectSound>(pref, BattleSoundManager.Instance.transform);

            be?.Init(audio, BattleSoundManager.Instance.VolumeFX);
        }
    }

    /// <summary>Prints creature effect</summary>
    protected CreatureEffect PrintCreatureEffect(string resource, BattleUnitView self, BattleUnitView? target = null, float scale = 1f, float time = -1f)
    {
        return DiceEffectManager.Instance.CreateCreatureEffect(resource, scale, self, target, time).Also(c => c.AttachEffectLayer());
    }

    /// <summary>Changes motion</summary>
    protected void ChangeMotion(ActionDetail motion, BattleUnitView self)
    {
        self?.charAppearance?.ChangeMotion(motion);
    }

    /// <summary>Update direction</summary>
    protected void UpdateDirection(Vector3 pos, BattleUnitView self)
    {
        self?.model?.UpdateDirection(pos);
    }

    /// <summary>Sets cam follow</summary>
    protected void FollowCam(BattleUnitView follow, bool enable = true)
    {
        BattleCamManager.Instance.FollowOneUnit(follow.model, enable);
    }

    /// <summary>Sets cam follow</summary>
    protected void FollowCam(IEnumerable<BattleUnitView> follow)
    {
        BattleCamManager.Instance.FollowUnits(false, follow.Map(f => f.model).Collect());
    }

    /// <summary>Sets view enables</summary>
    protected void EnableView(BattleUnitView self, bool enable = true)
    {
        self?.EnableView(enable);
    }

    private bool _init;

    private float _elapsed;

    private float _arriveTime;

    private Stack<IEnumerator> _actions = new();

    /// <summary>Included deltaTime</summary>
    protected float DeltaTime { get; private set; }

    /// <summary>Included defenseVictims</summary>
    protected List<BattleFarAreaPlayManager.VictimInfo> DefenseVictims { get; private set; } = new();

    static AccessTools.FieldRef<CharacterSound, BattleEffectSound> _soundPrefabRef = typeof(CharacterSound).FieldRefAccess<BattleEffectSound>("_soundPrefab");
}

