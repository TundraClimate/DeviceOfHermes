# `using DeviceOfHermes;`

名前空間`DeviceOfHermes`に存在するクラスです。  
この記事はこれを前提に書かれています。

# Prob

確率を分かりやすく表現します。

```cs
// 50%の確率でtrueを返します
if (Prob.Either)
{
}

// 40%の確率でtrueを返します
if (Prob.Success(40.0))
{
}
```
