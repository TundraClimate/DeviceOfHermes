# `using LimbufOfHermes;`

名前空間`LimbufOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# BleedVulnerable

リンバスっぽい"出血脆弱"と同じような挙動をするバフです。

> 今回の幕の間、出血によって受けるダメージが{0}増加

```cs
// 出血脆弱1を得る
owner.bufListDetail.AddKeywordBufThisRoundByCard(LimKeywordBuf.BleedVulnerable, 1, owner);
```
