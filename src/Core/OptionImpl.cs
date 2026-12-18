using static DeviceOfHermes.Prelude;

namespace DeviceOfHermes;

/// <summary>Rust like option type ext</summary>
public static class OptionExt
{
    extension<T>(Option<T> option)
    {
        /// <summary>Returns Some if predicate returns true</summary>
        public Option<T> Filter(Predicate<T> predicate)
        {
            if (option.Let(out var value) && predicate(value))
            {
                return Some(value);
            }

            return None;
        }

        /// <summary>Runs function if some</summary>
        public Option<T> Inspect(Action<T> f)
        {
            if (option.Let(out var value))
            {
                f(value);
            }

            return option;
        }

        /// <summary>Maps A to B</summary>
        public Option<R> Map<R>(Func<T, R> selector)
        {
            if (option.Let(out var value))
            {
                var r = selector(value);

                if (r is not null)
                {
                    return Some(r);
                }
            }

            return None;
        }

        /// <summary>Maps A to B but use default if none</summary>
        public R MapOr<R>(R def, Func<T, R> selector)
        {
            if (option.Let(out var value))
            {
                var r = selector(value);

                if (r is not null)
                {
                    return r;
                }
            }

            return def;
        }

        /// <summary>Maps A to B but use default if none</summary>
        public R MapOrElse<R>(Func<R> def, Func<T, R> selector)
        {
            if (option.Let(out var value))
            {
                var r = selector(value);

                if (r is not null)
                {
                    return r;
                }
            }

            return def();
        }

        /// <summary>Option or other</summary>
        public Option<T> Or(Option<T> other)
        {
            if (option.IsSome())
            {
                return option;
            }
            else
            {
                return other;
            }
        }

        /// <summary>Option or other</summary>
        public Option<T> OrElse(Func<Option<T>> other)
        {
            if (option.IsSome())
            {
                return option;
            }
            else
            {
                return other();
            }
        }

        /// <summary>Option xor other</summary>
        public Option<T> Xor(Option<T> other)
        {
            if (option.Let(out _) && other.Let(out _))
            {
                return None;
            }
            else if (option.Let(out var a))
            {
                return Some(a);
            }
            else if (other.Let(out var b))
            {
                return Some(b);
            }
            else
            {
                return None;
            }
        }
    }

    extension<T>(Option<Option<T>> option)
    {
        /// <summary>Returns flatten option</summary>
        public Option<T> Flatten()
        {
            if (option.Let(out var value))
            {
                return value;
            }
            else
            {
                return None;
            }
        }
    }

    extension<T>(ref Option<T> option)
    {
        /// <summary>Replace new value and returns old value</summary>
        public Option<T> Replace(Option<T> value)
        {
            ref var r = ref value;

            (option, r) = (r, option);

            return r;
        }

        /// <summary>Takes old value and replace with None</summary>
        public Option<T> Take()
        {
            Option<T> res = None;

            ref var r = ref res;

            (option, r) = (r, option);

            return r;
        }

        /// <summary>Takes old value and replace with None if predicate passed</summary>
        public Option<T> TakeIf(Predicate<T> predicate)
        {
            Option<T> res = None;

            ref var r = ref res;

            if (option.Let(out var o) && predicate(o))
            {
                (option, r) = (r, option);
            }

            return r;
        }
    }

    extension<T, U>(Option<(T a, U b)> zip)
    {
        /// <summary>Unzips one option to opt tuple</summary>
        public (Option<T>, Option<U>) Unzip()
        {
            if (zip.Let(out var zipped))
            {
                return (Some(zipped.a), Some(zipped.b));
            }
            else
            {
                return (None, None);
            }
        }
    }

    extension<T, U>((Option<T> a, Option<U> b) unzip)
    {
        /// <summary>Zips one option from tuple</summary>
        public Option<(T, U)> Zip()
        {
            if (unzip.a.Let(out var ar) && unzip.b.Let(out var br))
            {
                return Some((ar, br));
            }
            else
            {
                return None;
            }
        }
    }
}
