# `using LimbufOfHermes;`

名前空間`LimbufOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# RuptureVulnerable

リンバスの"破裂脆弱"と同じような挙動をするバフです。

> 今回の幕の間、破裂によって受けるダメージが{0}増加

```cs
// 破裂脆弱1を得る
owner.bufListDetail.AddKeywordBufThisRoundByCard(LimKeywordBuf.RuptureVulnerable, 1, owner);
```
