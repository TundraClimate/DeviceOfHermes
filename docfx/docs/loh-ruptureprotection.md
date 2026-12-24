# `using LimbufOfHermes;`

名前空間`LimbufOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# RuptureProtection

リンバスっぽい"破裂保護"と同じような挙動をするバフです。

> 今回の幕の間、破裂によって受けるダメージが{0}減少

```cs
// 破裂保護1を得る
owner.bufListDetail.AddKeywordBufThisRoundByCard(LimKeywordBuf.RuptureProtection, 1, owner);
```
