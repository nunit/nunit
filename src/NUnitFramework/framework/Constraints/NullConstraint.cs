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
            bool isNull = NullEquivalents.IsNullOrNullEquivalent(actual) ||
                          UnionHelper.TryGetUnionValue(actual, out var unionValue) && NullEquivalents.IsNullOrNullEquivalent(unionValue);
            return new ConstraintResult(this, actual, isNull);
        }
    }
}
