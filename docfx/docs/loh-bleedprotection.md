# `using LimbufOfHermes;`

名前空間`LimbufOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# BleedProtection

リンバスっぽい"出血保護"と同じような挙動をするバフです。

> 今回の幕の間、出血によって受けるダメージが{0}減少

```cs
// 出血保護1を得る
owner.bufListDetail.AddKeywordBufThisRoundByCard(LimKeywordBuf.BleedProtection, 1, owner);
```
