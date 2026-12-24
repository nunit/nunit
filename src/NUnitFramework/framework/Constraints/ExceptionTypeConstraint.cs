// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using NUnit.Framework.Internal;

namespace NUnit.Framework.Constraints
{
    /// <summary>
    /// ExceptionTypeConstraint is a special version of ExactTypeConstraint
    /// used to provided detailed info about the exception thrown in
    /// an error message.
    /// </summary>
    /// <typeparam name="TExpected">The expected Type used by the constraint</typeparam>
    public class ExceptionTypeConstraint<TExpected> : ExactTypeConstraint<TExpected>
        where TExpected : Exception
    {
        /// <summary>
        /// Constructs an ExceptionTypeConstraint
        /// </summary>
        public ExceptionTypeConstraint() : base()
        {
        }

        /// <inheritdoc/>
        public override ConstraintResult ApplyTo<TActual>(TActual actual)
        {
            ConstraintUtils.RequireActual<Exception>(actual, nameof(actual), allowNull: true);

            Type? actualType = actual?.GetType();

            return new ExceptionTypeConstraintResult(this, actual, actualType, Matches(actualType, actual));
        }
    }

    /// <summary>
    /// ExceptionTypeConstraint is a special version of ExactTypeConstraint
    /// used to provided detailed info about the exception thrown in
    /// an error message.
    /// </summary>
    public class ExceptionTypeConstraint : ExactTypeConstraint
    {
        /// <summary>
        /// Constructs an ExceptionTypeConstraint
        /// </summary>
        public ExceptionTypeConstraint(Type type) : base(type)
        {
        }

        /// <inheritdoc/>
        public override ConstraintResult ApplyTo<TActual>(TActual actual)
        {
            ConstraintUtils.RequireActual<Exception>(actual, nameof(actual), allowNull: true);

            actualType = actual?.GetType();

            return new ExceptionTypeConstraintResult(this, actual, actualType, Matches(actual));
        }
    }

    file class ExceptionTypeConstraintResult : ConstraintResult
    {
        private readonly object? _caughtException;

        public ExceptionTypeConstraintResult(Constraint constraint, object? caughtException, Type? type, bool matches)
            : base(constraint, type, matches)
        {
            _caughtException = caughtException;
        }

        public override void WriteActualValueTo(MessageWriter writer)
        {
            if (Status == ConstraintStatus.Failure)
            {
                if (_caughtException is Exception ex)
                {
                    writer.WriteActualValue(ex);
                }
                else
                {
                    writer.Write("no exception thrown");
                }
            }
        }
    }
}
