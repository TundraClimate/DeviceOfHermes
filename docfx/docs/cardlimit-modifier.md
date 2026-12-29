# `using DeviceOfHermes;`

名前空間`DeviceOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# CardLimitModifier

ページ枚数の制限を変更します。

```cs
// 自MODのID=1のページを同じく自MODID=10000001のコアページでのみ制限を9枚にする
CardLimitModifier.SetCardLimitInDeck(new LorId("MyModID", 1), 9, unit => unit.bookItem.BookId == new LorId(packageId, 10000001));

// 自MODのID=1のページを同じく自MODID=1のパッシブを保有している場合のみ制限を9枚にする
CardLimitModifier.SetCardLimitInDeck(new LorId("MyModID", 1), 9, unit => unit.bookItem.GetPassiveInfoList().Exists(p => p.passive.id == new LorId("MyModID", 1)));
```

## Specified usage

### `SetCardLimitInDeck(LorId, int, Predicate<UnitDataModel>)`

```cs
CardLimitModifier.SetCardLimitInDeck(lid, num, predicate);
```

ページ枚数制限の変更を行います。  
条件式は省略可能です。

- `lid`: 変更対象のページIDです。
- `num`: 変更する枚数制限です。
- `predicate`: 変更する条件です。
