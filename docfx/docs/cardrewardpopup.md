# `using DeviceOfHermes.UI;`

名前空間`DeviceOfHermes.UI`に存在するクラスです。  
この記事はこれを前提に書かれています。

# CardRewardPopup

ページ獲得UIを表示します。  
ページは獲得しません。

```cs
// タイトルを指定する
CardRewardPopup.Open("ページ獲得", [
    // LorId:枚数
    (new("MyModId", 1), 99),
    (new("MyModId", 2), 99),
    (new("MyModId", 3), 99)
]);
```

ページの獲得処理などはcallbackを指定してください。

```cs
CardRewardPopup.Open("ページ獲得", [
    (new("MyModId", 1), 99),
    (new("MyModId", 2), 99),
    (new("MyModId", 3), 99)
], () => {
    // 実際にページも獲得する
    Inventory.AddCard(new("MyModId", 1), 99);
    Inventory.AddCard(new("MyModId", 2), 99);
    Inventory.AddCard(new("MyModId", 3), 99);

    GameSave.SaveManager.Instance.SavePlayData(1, false);
});
```
