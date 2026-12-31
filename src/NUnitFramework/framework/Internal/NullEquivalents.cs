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
        // Set when any test adds a predicate, and never reset. Until then, IsNullOrNullEquivalent skips reading the current context.
        private static volatile bool _anyAdded;

        private readonly ImmutableStack<Func<object?, bool>> _predicates;

        private NullEquivalents(ImmutableStack<Func<object?, bool>> predicates)
        {
            _predicates = predicates;
        }

        /// <summary>
        /// Returns a predicate that is true for a <typeparamref name="TSupported"/> for which
        /// <paramref name="isNullEquivalent"/> returns true, and false for any other value, including null.
        /// <see cref="Add"/> and the failure message formatter both use it, so they always agree.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="isNullEquivalent"/> is null.</exception>
        /// <exception cref="ArgumentException"><typeparamref name="TSupported"/> is a <see cref="Nullable{T}"/>.</exception>
        public static Func<object?, bool> CreatePredicate<TSupported>(Func<TSupported, bool> isNullEquivalent)
        {
            ArgumentNullException.ThrowIfNull(isNullEquivalent);

            if (Nullable.GetUnderlyingType(typeof(TSupported)) is Type underlyingType)
            {
                throw new ArgumentException(
                    $"A non-null {typeof(TSupported).GetDisplayName()} is boxed as {underlyingType.GetDisplayName()}, so the predicate would never be called. Add it for {underlyingType.GetDisplayName()} instead.");
            }

            return value => value is TSupported supported && isNullEquivalent(supported);
        }

        /// <summary>
        /// Returns a new instance with the predicates of <paramref name="existing"/> and <paramref name="predicate"/>,
        /// which comes from <see cref="CreatePredicate"/>.
        /// </summary>
        public static NullEquivalents Add(NullEquivalents? existing, Func<object?, bool> predicate)
        {
            ImmutableStack<Func<object?, bool>> predicates = existing?._predicates ?? ImmutableStack<Func<object?, bool>>.Empty;

            _anyAdded = true;
            return new NullEquivalents(predicates.Push(predicate));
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
            foreach (Func<object?, bool> predicate in _predicates)
            {
                if (predicate(value))
                    return true;
            }

            return false;
        }
    }
}
