// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using NUnit.Framework.Internal;

namespace NUnit.Framework.Constraints
{
    /// <summary>
    /// NullConstraint tests that the actual value is null
    /// </summary>
    public class NullConstraint : Constraint
    {
        /// <inheritdoc/>
        public override string Description => "null";

        /// <summary>
        /// Applies the constraint to an actual value, returning a ConstraintResult.
        /// </summary>
        /// <param name="actual">The value to be tested</param>
        /// <returns>A ConstraintResult</returns>
        public override ConstraintResult ApplyTo<TActual>(TActual actual)
        {
            return new ConstraintResult(this, actual, IsNull(actual));
        }

        /// <summary>
        /// Returns true if <paramref name="actual"/> is null or null-equivalent, or is a union holding such a value.
        /// <c>Is.EqualTo(null)</c> uses it too, so both forms agree.
        /// </summary>
        internal static bool IsNull<TActual>(TActual actual)
        {
            return NullEquivalents.IsNullOrNullEquivalent(actual) ||
                   UnionHelper.TryGetUnionValue(actual, out var unionValue) && NullEquivalents.IsNullOrNullEquivalent(unionValue);
        }
    }
}
