# `using LimbufOfHermes;`

名前空間`LimbufOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# RuptureVulnerable

リンバスの"沈潜脆弱"と同じような挙動をするバフです。

> 今回の幕の間、沈潜の効果が{0}数値分だけ強化される

```cs
// 沈潜脆弱1を得る
owner.bufListDetail.AddKeywordBufThisRoundByCard(LimKeywordBuf.RuptureVulnerable, 1, owner);
```
