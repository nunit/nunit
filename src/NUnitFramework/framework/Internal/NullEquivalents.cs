// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;

namespace NUnit.Framework.Internal
{
    /// <summary>
    /// The null-equivalent predicates added to a <see cref="TestExecutionContext"/>.
    /// Instances are immutable: adding a predicate creates a new instance, so a child context can share its parent's.
    /// </summary>
    internal sealed class NullEquivalents
    {
        // Until a test adds a predicate, IsNullOrNullEquivalent skips reading the current context.
        private static volatile bool _anyAdded;

        private readonly Func<object, bool>[] _predicates;

        private NullEquivalents(Func<object, bool>[] predicates)
        {
            _predicates = predicates;
        }

        /// <summary>
        /// Returns a new instance with the predicates of <paramref name="existing"/> and <paramref name="isNullEquivalent"/>.
        /// </summary>
        /// <exception cref="ArgumentException"><typeparamref name="TSupported"/> is a <see cref="Nullable{T}"/>.</exception>
        public static NullEquivalents Add<TSupported>(NullEquivalents? existing, Func<TSupported, bool> isNullEquivalent)
        {
            ArgumentNullException.ThrowIfNull(isNullEquivalent);

            if (Nullable.GetUnderlyingType(typeof(TSupported)) is Type underlyingType)
            {
                throw new ArgumentException(
                    $"A non-null {typeof(TSupported)} is boxed as {underlyingType}, so the predicate would never be called. Add it for {underlyingType} instead.",
                    nameof(TSupported));
            }

            Func<object, bool>[] previous = existing?._predicates ?? Array.Empty<Func<object, bool>>();
            var predicates = new Func<object, bool>[previous.Length + 1];
            Array.Copy(previous, predicates, previous.Length);
            predicates[previous.Length] = value => value is TSupported supported && isNullEquivalent(supported);

            _anyAdded = true;
            return new NullEquivalents(predicates);
        }

        /// <summary>
        /// Returns true if <paramref name="value"/> is null, or is equivalent to null
        /// according to the predicates added to the current context.
        /// </summary>
        public static bool IsNullOrNullEquivalent<T>(T value)
        {
            if (value is null)
                return true;

            return _anyAdded
                && TestExecutionContext.CurrentContext.CurrentNullEquivalents is { } nullEquivalents
                && nullEquivalents.IsNullEquivalent(value);
        }

        private bool IsNullEquivalent(object value)
        {
            foreach (Func<object, bool> predicate in _predicates)
            {
                if (predicate(value))
                    return true;
            }

            return false;
        }
    }
}
