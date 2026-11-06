using System;
using System.Collections.Generic;

namespace Beatitude.Core.Utilities
{
    /// <summary>
    /// Represents an optional value that may or may not be present.
    /// </summary>
    public readonly struct Option<T> : IEquatable<Option<T>>
    {
        private readonly T _value;

        /// <summary>
        /// Gets a value indicating whether this option contains a value.
        /// </summary>
        public bool IsSome { get; }

        /// <summary>
        /// Gets a value indicating whether this option is empty.
        /// </summary>
        public bool IsNone => !IsSome;

        private Option(T value, bool isSome)
        {
            _value = value;
            IsSome = isSome;
        }

        /// <summary>
        /// Creates an Option containing a value.
        /// </summary>
        public static Option<T> Some(T value) => new Option<T>(value, true);

        /// <summary>
        /// Creates an empty Option.
        /// </summary>
        public static Option<T> None => new Option<T>(default, false);

        /// <summary>
        /// Maps the contained value to a new value.
        /// </summary>
        public Option<TNew> Map<TNew>(Func<T, TNew> map)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            return IsSome ? Option<TNew>.Some(map(_value)) : Option<TNew>.None;
        }

        /// <summary>
        /// Binds the contained value to a new Option.
        /// </summary>
        public Option<TNew> Bind<TNew>(Func<T, Option<TNew>> bind)
        {
            if (bind == null) throw new ArgumentNullException(nameof(bind));
            return IsSome ? bind(_value) : Option<TNew>.None;
        }

        /// <summary>
        /// Matches the option and returns a computed value.
        /// </summary>
        public TResult Match<TResult>(Func<T, TResult> onSome, Func<TResult> onNone)
        {
            if (onSome == null) throw new ArgumentNullException(nameof(onSome));
            if (onNone == null) throw new ArgumentNullException(nameof(onNone));
            return IsSome ? onSome(_value) : onNone();
        }

        /// <summary>
        /// Gets the contained value or a default value if empty.
        /// </summary>
        public T GetOrElse(T defaultValue = default) => IsSome ? _value : defaultValue;

        public static implicit operator Option<T>(T value) => value != null ? Some(value) : None;

        public bool Equals(Option<T> other)
        {
            if (IsSome != other.IsSome) return false;
            return !IsSome || EqualityComparer<T>.Default.Equals(_value, other._value);
        }

        public override bool Equals(object obj) => obj is Option<T> other && Equals(other);

        public override int GetHashCode() => IsSome && _value != null ? _value.GetHashCode() : 0;

        public static bool operator ==(Option<T> left, Option<T> right) => left.Equals(right);
        public static bool operator !=(Option<T> left, Option<T> right) => !left.Equals(right);

        public override string ToString() => IsSome ? $"Some({_value})" : "None";
    }

    /// <summary>
    /// Extension methods for <see cref="Option{T}"/>.
    /// Placed on a static extension class so <c>option.GetOrElse(default)</c> resolves unambiguously to the value overload.
    /// </summary>
    public static class OptionExtensions
    {
        /// <summary>
        /// Gets the contained value or a computed default value if empty.
        /// </summary>
        public static T GetOrElse<T>(this Option<T> option, Func<T> factory)
        {
            if (factory == null) throw new ArgumentNullException(nameof(factory));
            return option.Match(v => v, factory);
        }
    }
}
