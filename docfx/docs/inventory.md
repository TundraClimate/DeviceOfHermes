# `using DeviceOfHermes;`

名前空間`DeviceOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# Inventory

ページやコアページの数値に直接干渉します。

```cs
// 自身のID1番のコアページを1枚獲得
Inventory.AddBook(new LorId("MyModID", 1));

// 自身のID1番のドロ本を1枚獲得
Inventory.AddDropBook(new LorId("MyModID", 1));

// 自身のID1番のページを1枚獲得
Inventory.AddCard(new LorId("MyModID", 1));
```

## Specified usage

### `AddBook(LorId, int, int)`

```cs
Inventory.AddBook(lid, num, max);
```

コアページを獲得します。

- `lid`: コアページのIDです。
- `num`: 獲得する枚数です。
- `max`: 獲得できる最大値です。

### `AddDropBook(LorId, int, int)`

```cs
Inventory.AddDropBook(lid, num, max);
```

本を獲得します。

- `lid`: 本のIDです。
- `num`: 獲得する冊数です。
- `max`: 獲得できる最大値です。

### `AddCard(LorId, int, int)`

```cs
Inventory.AddCard(lid, num, max);
```

バトルページを獲得します。

- `lid`: バトルページのIDです。
- `num`: 獲得する枚数です。
- `max`: 獲得できる最大値です。
