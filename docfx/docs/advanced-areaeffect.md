# `using DeviceOfHermes;`

名前空間`DeviceOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# AdvancedAreaEffect

IEnumeratorを使用してCoroutineのように構築できるようにした`FarAreaEffect`です。  
`ActionSeq`メソッドを実装することによって構築することが可能です。

実行中に行う操作の簡略化されたものについては、[RencounterRoutine](rencounter-routine.md)を参照してください。

```cs
public class FarAreaEffect_Test : AdvancedAreaEffect
{
    public override void Init(BattleUnitModel self, params object[] args)
    {
        base.Init(self, args);
    }

    public override IEnumerator ActionSeq(BattleUnitModel attacker, List<BattleFarAreaPlayManager.VictimInfo> victims)
    {
        var self = attacker;
        var opponent = victims[0].unitModel;

        // ダイス目で勝利しているならダメージを与える
        GiveDamage(attacker, victims[0]);

        // self.viewに攻撃エフェクトを表示
        PrintEffect("FX_PC_RolRang_Slash_UP", self.view, opponent.view, 1f);

        // self.viewから攻撃SEを再生
        PrintSound("Roland_Duralandal_Up", self.view);

        // キャラクターモーションに紐づくSEを再生
        PrintSound(ActionDetail.S1, self.view);

        // self.viewの位置にCreatureEffectを表示します。
        PrintCreatureEffect("1/MatchGirl_Footfall", self.view);

        // self.viewのモーションを変更
        ChangeMotion(ActionDetail.Slash, self.view);

        // self.viewをpos方向に向ける
        UpdateDirection(opponent.view.WorldPosition, self.view);

        // self.viewをカメラで追う
        FollowCam(self.view, true);

        // 複数のBattleUnitViewをカメラで追う
        FollowCam([self.view]);

        // self.viewを非表示
        EnableView(self.view, false);
    }
}
```

`yield return`にて`float`値を返した場合、その値を秒数とみなしてその時間待機します。  
`yield return`にて`IEnumerator`を返した場合、展開してその`IEnumerator`を順に実行します。
