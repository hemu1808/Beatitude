using System;
using System.Collections.Generic;

namespace Beatitude.Core.Utilities
{
    /// <summary>
    /// Represents the result of an operation that can succeed with a value or fail with an error.
    /// </summary>
    public readonly struct Result<TValue, TError> : IEquatable<Result<TValue, TError>>
    {
        private readonly TValue _value;
        private readonly TError _error;

        /// <summary>
        /// Gets a value indicating whether the result is a success.
        /// </summary>
        public bool IsSuccess { get; }

        /// <summary>
        /// Gets a value indicating whether the result is a failure.
        /// </summary>
        public bool IsFailure => !IsSuccess;

        /// <summary>
        /// Gets the value if successful, otherwise throws an InvalidOperationException.
        /// </summary>
        public TValue Value => IsSuccess ? _value : throw new InvalidOperationException("Cannot access Value of a failed result.");

        /// <summary>
        /// Gets the error if failed, otherwise throws an InvalidOperationException.
        /// </summary>
        public TError Error => IsFailure ? _error : throw new InvalidOperationException("Cannot access Error of a successful result.");

        private Result(TValue value, TError error, bool isSuccess)
        {
            _value = value;
            _error = error;
            IsSuccess = isSuccess;
        }

        /// <summary>
        /// Creates a successful result.
        /// </summary>
        public static Result<TValue, TError> Ok(TValue value) => new Result<TValue, TError>(value, default, true);

        /// <summary>
        /// Creates a failed result.
        /// </summary>
        public static Result<TValue, TError> Fail(TError error) => new Result<TValue, TError>(default, error, false);

        /// <summary>
        /// Maps the successful value to a new value.
        /// </summary>
        public Result<TNew, TError> Map<TNew>(Func<TValue, TNew> map)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            return IsSuccess ? Result<TNew, TError>.Ok(map(_value)) : Result<TNew, TError>.Fail(_error);
        }

        /// <summary>
        /// Binds the successful value to a new result.
        /// </summary>
        public Result<TNew, TError> Bind<TNew>(Func<TValue, Result<TNew, TError>> bind)
        {
            if (bind == null) throw new ArgumentNullException(nameof(bind));
            return IsSuccess ? bind(_value) : Result<TNew, TError>.Fail(_error);
        }

        /// <summary>
        /// Matches the result and returns a computed value based on whether it is a success or failure.
        /// </summary>
        public TResult Match<TResult>(Func<TValue, TResult> onSuccess, Func<TError, TResult> onFailure)
        {
            if (onSuccess == null) throw new ArgumentNullException(nameof(onSuccess));
            if (onFailure == null) throw new ArgumentNullException(nameof(onFailure));
            return IsSuccess ? onSuccess(_value) : onFailure(_error);
        }

        public static implicit operator Result<TValue, TError>(TValue value) => Ok(value);
        public static implicit operator Result<TValue, TError>(TError error) => Fail(error);

        public bool Equals(Result<TValue, TError> other)
        {
            if (IsSuccess != other.IsSuccess) return false;
            if (IsSuccess) return EqualityComparer<TValue>.Default.Equals(_value, other._value);
            return EqualityComparer<TError>.Default.Equals(_error, other._error);
        }

        public override bool Equals(object obj) => obj is Result<TValue, TError> other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                if (IsSuccess) return _value != null ? _value.GetHashCode() : 0;
                return _error != null ? _error.GetHashCode() : 0;
            }
        }

        public static bool operator ==(Result<TValue, TError> left, Result<TValue, TError> right) => left.Equals(right);
        public static bool operator !=(Result<TValue, TError> left, Result<TValue, TError> right) => !left.Equals(right);
    }

    /// <summary>
    /// Represents the result of an operation that can succeed without a value or fail with an error.
    /// </summary>
    public readonly struct Result<TError> : IEquatable<Result<TError>>
    {
        private readonly TError _error;

        /// <summary>
        /// Gets a value indicating whether the result is a success.
        /// </summary>
        public bool IsSuccess { get; }

        /// <summary>
        /// Gets a value indicating whether the result is a failure.
        /// </summary>
        public bool IsFailure => !IsSuccess;

        /// <summary>
        /// Gets the error if failed, otherwise throws an InvalidOperationException.
        /// </summary>
        public TError Error => IsFailure ? _error : throw new InvalidOperationException("Cannot access Error of a successful result.");

        private Result(TError error, bool isSuccess)
        {
            _error = error;
            IsSuccess = isSuccess;
        }

        /// <summary>
        /// Creates a successful result.
        /// </summary>
        public static Result<TError> Ok() => new Result<TError>(default, true);

        /// <summary>
        /// Creates a failed result.
        /// </summary>
        public static Result<TError> Fail(TError error) => new Result<TError>(error, false);

        public static implicit operator Result<TError>(TError error) => Fail(error);

        public bool Equals(Result<TError> other)
        {
            if (IsSuccess != other.IsSuccess) return false;
            if (IsSuccess) return true;
            return EqualityComparer<TError>.Default.Equals(_error, other._error);
        }

        public override bool Equals(object obj) => obj is Result<TError> other && Equals(other);

        public override int GetHashCode() => IsSuccess ? 1 : (_error != null ? _error.GetHashCode() : 0);

        public static bool operator ==(Result<TError> left, Result<TError> right) => left.Equals(right);
        public static bool operator !=(Result<TError> left, Result<TError> right) => !left.Equals(right);
    }
}
