using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace DeviceOfHermes;

/// <summary>Rust like option type</summary>
public readonly struct Option<T> : IEnumerable<T>
{
    internal Option(T? value)
    {
        _value = value;
    }

    readonly T? _value;

    /// <summary>Returns true if value is not null</summary>
    public bool IsSome() => _value is not null;

    /// <summary>Returns true if value is null</summary>
    public bool IsNone() => _value is null;

    /// <summary>Returns true if value is not null and pass predicate</summary>
    public bool IsSomeAnd(Predicate<T> predicate) => IsSome() && predicate(_value!);

    /// <summary>Returns true if value is null or pass predicate</summary>
    public bool IsNoneOr(Predicate<T> predicate) => IsNone() && predicate(_value!);

    /// <summary>Returns inner value if some but throw error if none</summary>
    public T Unwrap()
    {
        if (_value is null)
        {
            throw new NullReferenceException("Option inner value is null");
        }

        return _value;
    }


    /// <summary>Returns inner value if some or default value</summary>
    public T UnwrapOr(T def)
    {
        if (_value is null)
        {
            return def;
        }

        return _value;
    }

    /// <summary>Returns inner value if some or default value</summary>
    public T UnwrapOrElse(Func<T> def)
    {
        if (_value is null)
        {
            return def();
        }

        return _value;
    }

    /// <summary>Returns inner value if some but throw error with message if none</summary>
    public T Expect(string message)
    {
        if (_value is null)
        {
            throw new NullReferenceException($"None value unwrapped with '{message}'");
        }

        return _value;
    }

    /// <summary>Returns true if value is not null</summary>
    public bool Let([NotNullWhen(true)] out T? value)
    {
        if (_value is null)
        {
            value = default;

            return false;
        }

        value = _value;

        return true;
    }

    /// <summary>Impl Equals</summary>
    public bool Equals(Option<T> option)
    {
        if (_value is null && option._value is null)
        {
            return true;
        }

        if (_value is null || option._value is null)
        {
            return false;
        }

        return _value.Equals(option._value);
    }

    /// <summary>Impl Eq</summary>
    public static bool operator ==(Option<T> self, Option<T> other) => self.Equals(other);

    /// <summary>Impl Neq</summary>
    public static bool operator !=(Option<T> self, Option<T> other) => !self.Equals(other);

    /// <summary>Impl GetHashCode</summary>
    public override bool Equals(object obj) => obj is Option<T> opt && Equals(opt);

    /// <summary>Impl GetHashCode</summary>
    public override int GetHashCode() => _value?.GetHashCode() ?? 0;

    /// <summary>Impl GetEnumerator</summary>
    public IEnumerator<T> GetEnumerator() => new OptEnumerator<T>(_value);

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Impl Some</summary>
    public static implicit operator Option<T>(SomeValue<T> value) => new Option<T>(value.Value);

    /// <summary>Impl None</summary>
    public static implicit operator Option<T>(NoneValue value) => new Option<T>(default);
}

/// <summary>Option enumerator</summary>
public struct OptEnumerator<T>(T? value) : IEnumerator<T>
{
    /// <summary>Impl Current</summary>
    public T Current => _value!;

    /// <summary>Impl Current</summary>
    object IEnumerator.Current => Current!;

    /// <summary>Impl MoveNext</summary>
    public bool MoveNext()
    {
        _hasValue = !_hasValue;

        return _hasValue;
    }

    /// <summary>Impl Reset</summary>
    public void Reset()
    {
        _hasValue = _value is null;
    }

    /// <summary>Impl Dispose</summary>
    public void Dispose()
    {
    }

    bool _hasValue = value is null;

    T? _value = value;
}

/// <summary>Some value wrapper</summary>
public readonly struct SomeValue<V>
{
    /// <summary>Some value wrapper</summary>
    public SomeValue(V value)
    {
        if (value is null)
        {
            throw new InvalidOperationException($"A '{value}' is null");
        }

        Value = value;
    }

    /// <summary>Some value wrapper</summary>
    public void Deconstruct(out V value)
    {
        value = Value;
    }

    readonly internal V Value;
}

/// <summary>None value wrapper</summary>
public readonly struct NoneValue;
