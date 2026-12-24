# `using LimbufOfHermes;`

名前空間`LimbufOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# BurnVulnerable

リンバスっぽい"火傷脆弱"と同じような挙動をするバフです。

> 今回の幕の間、火傷によって受けるダメージが{0}増加

```cs
// 火傷脆弱1を得る
owner.bufListDetail.AddKeywordBufThisRoundByCard(LimKeywordBuf.BurnVulnerable, 1, owner);
```
