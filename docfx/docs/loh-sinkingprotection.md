# `using LimbufOfHermes;`

名前空間`LimbufOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# SinkingProtection

リンバスっぽい"沈潜保護"と同じような挙動をするバフです。

> 今回の幕の間、沈潜の効果が{0}数値分だけ相殺される

```cs
// 沈潜保護1を得る
owner.bufListDetail.AddKeywordBufThisRoundByCard(LimKeywordBuf.SinkingProtection, 1, owner);
```
