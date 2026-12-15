# `using LimbufOfHermes;`

名前空間`LimbufOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# AssistDefense

リンバスの"援護防御"と同じような挙動をするバフです。

> 味方が敵に一方攻撃されるとき、数値を1消耗して敵の攻撃対象を自分に変更し、援護防御ページを使用
> 援護防御を保有する味方が複数名いるなら、最も高い数値を持つ味方が優先して発動
> 幕の終了時に消滅

```cs
// 援護防御に援護防御ページをセット(1回のみ、OnWaveStartなどで)
owner.bufListDetail.AddBuf(new BattleUnitBuf_Limbuf_AssistDefenseCard(new LorId(/* ここにページのID */)));

// 援護防御を獲得
owner.bufListDetail.AddKeywordBufThisRoundByCard(LimKeywordBuf.AssistDefense, 1);

// ページが援護防御ページかどうか
card.IsAssistDefenseCard();
```

カスタム援護防御を作成することも可能です。

```cs
// カスタム援護防御本体
class BattleUnitBuf_CustomAssistDefense : BattleUnitBuf_Limbuf_AssistDefense
{
    // keywordIdの変更
    protected override string keywordId => "MyCustomAssistDefense";

    // Noneか固有のものにしないと既存の援護防御に吸収される
    public override KeywordBuf bufType => KeywordBuf.None;

    // --- 他固有効果
}

// バフを付与
owner.bufListDetail.AddBuf(new BattleUnitBuf_CustomAssistDefense());
```

`BattleUnitBuf_Limbuf_AssistDefenseCard`は先頭にあるものを参照して援護防御を行います。  
以下のように追加することで更新を行うことが出来ます。

```cs
owner.bufListDetail.GetActivatedBufList().Insert(0, new BattleUnitBuf_Limbuf_AssistDefenseCard(id));
```

追加したバフを除去することで元の援護防御ページに戻すことも可能です。

## Events

### `ILimbuf.OnAssistDefense.OnAssistDefense(BattleUnitModel victim)`

援護防御を発動させたときに実行されます。

- `victim`: 一方攻撃をされた対象です。

### `ILimbuf.OnSuccessAssistDefense.OnSuccessAssistDefense(BattleUnitModel victim, BattlePlayingCardDataInUnitModel defenseCard)`

援護防御でページが作成されたときに実行されます。

- `victim`: 一方攻撃をされた対象です。
- `defenseCard`: 作成された援護防御ページです。

### `ILimbuf.OnDefensedByAssist.OnDefensedByAssist(BattleUnitModel actor)`

援護防御をされたときに実行されます。

- `actor`: 援護防御を発動させた味方です。
