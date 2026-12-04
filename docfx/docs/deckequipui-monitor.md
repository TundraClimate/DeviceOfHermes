# `using DeviceOfHermes;`

名前空間`DeviceOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# DeckEquipUIMonitor

デッキ編集UIの操作を監視し、イベントハンドラを呼び出します。  
`DeckEquipUIHandler`を実装したクラスを自動で見つけ、読み込みます。

```cs
class HandleDeck : DeckEquipUIHandler
{
    public override void OnInit()
    {
        UIEquipDeckCardList cardList = this.cardList;
    }

    public override void OnRefresh(UnitDataModel unit)
    {
    }

    public override void OnInsertCard(DiceCardItemModel card)
    {
    }

    public override void OnRemoveCard(DiceCardItemModel card)
    {
    }
}
```

## Specified usage

### `cardList`

有効な`UIEquipDeckCardList`のインスタンスです。

### `OnInit()`

```cs
public override void OnInit()
{
}
```

UIの初期化時に実行されます。

### `OnRefresh(UnitDataModel)`

```cs
public override void OnRefresh(UnitDataModel unit)
{
}
```

UIが更新されたときに実行されます。

- `unit`: 設定されたユニットです。

### `OnInsertCard(DiceCardItemModel)`

```cs
public override void OnInsertCard(DiceCardItemModel card)
{
}
```

ページをデッキに追加したときに実行されます。

- `card`: 対象のページです。

### `OnRemoveCard(DiceCardItemModel)`

```cs
public override void OnRemoveCard(DiceCardItemModel card)
{
}
```

ページをデッキから除去ときに実行されます。

- `card`: 対象のページです。
