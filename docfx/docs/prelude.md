# Prelude

`DeviceOfHermes`の組み込みメソッドのセットです。

```cs
// Preludeを有効化
global using static DeviceOfHermes.Prelude;
```

```cs
// ログ関連

// UnityEngine.Debug.Logに対応
Log("Debug message");

// UnityEngine.Debug.LogWarningに対応
LogWarn("Warn message");

// UnityEngine.Debug.LogErrorに対応
LogErr("Err message");
```

# `Option<T>`

Rustの`Option`型を一部再現したものです。  
[Rustのドキュメント](https://doc.rust-lang.org/std/option/enum.Option.html)を参照してください。

```cs
Option<int> num = Some(1);

Option<string> maybe = None;

if (num.Let(out int n))
{
    // num: 1
    Log($"num: {n}");
}

Option<int> v = num.Map(n => n + 100);

// Noneの場合はぬるり
int val = v.Unwrap();

// val: 101
Log($"val: {val}")
```
