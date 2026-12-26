# `using DeviceOfHermes;`

名前空間`DeviceOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# StartUpQueue

"続きから"を押してロビー画面に入ってから順次実行されるタスクを追加することが出来ます。

```cs
StartUpQueue.Enqueue(callback =>
{
    // 例:
    // DeviceOfHermes.UI.CardRewardPopup
    CardRewardPopup.Open("ページ獲得", [(new(packageId, 1), 3)], () =>
    {
        // なんらかの処理

        // 終了通知
        callback();
    });
});
```
