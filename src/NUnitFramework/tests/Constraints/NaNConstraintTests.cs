// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

#if !NETFRAMEWORK
using System;
#endif
using NUnit.Framework.Constraints;

namespace NUnit.Framework.Tests.Constraints
{
    [TestFixture]
    internal class NaNConstraintTests : ConstraintTestBase
    {
        protected override Constraint TheConstraint { get; } = new NaNConstraint();

        [SetUp]
        public void SetUp()
        {
            ExpectedDescription = "NaN";
            StringRepresentation = "<nan>";
        }

#pragma warning disable IDE0052 // Remove unread private members
        private static readonly object[] SuccessData =
            [
                double.NaN,
                float.NaN,
    #if !NETFRAMEWORK
                Half.NaN,
    #endif
            ];

        private static readonly object[] FailureData =
            [
                new TestCaseData(1.0m, "Expected: NaN"),
                new TestCaseData(1.0d, "Expected: NaN"),
                new TestCaseData(1.0f, "Expected: NaN"),
    #if !NETFRAMEWORK
                new TestCaseData((Half)1.0f, "Expected: NaN"),
    #endif
                new TestCaseData(1, "Expected: NaN"),
                new TestCaseData("NaN", "Expected: NaN"),
                new TestCaseData(null, "Expected: NaN"),
            ];
#pragma warning restore IDE0052 // Remove unread private members
    }
}
