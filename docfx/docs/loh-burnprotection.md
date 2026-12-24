# `using LimbufOfHermes;`

名前空間`LimbufOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# BurnProtection

リンバスっぽい"火傷保護"と同じような挙動をするバフです。

> 今回の幕の間、火傷によって受けるダメージが{0}減少

```cs
// 火傷保護1を得る
owner.bufListDetail.AddKeywordBufThisRoundByCard(LimKeywordBuf.BurnProtection, 1, owner);
```
