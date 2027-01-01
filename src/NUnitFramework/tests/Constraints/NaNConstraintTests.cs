// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

#if !NETFRAMEWORK
using System;
#endif
using System.Globalization;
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
                TestCaseData.Create<double>(double.NaN),
                TestCaseData.Create<double?>(double.NaN),
                TestCaseData.Create<float>(float.NaN),
                TestCaseData.Create<float?>(float.NaN),
    #if !NETFRAMEWORK
                TestCaseData.Create<Half>(Half.NaN),
                TestCaseData.Create<Half?>(Half.NaN),
    #endif
            ];

        private static readonly object[] FailureData =
            [
                new TestCaseData(1.0m, "Expected: NaN"),
                new TestCaseData(1.0d, "Expected: NaN"),
                new TestCaseData((double?)1.0d, "Expected: NaN") { TypeArgs = [typeof(double?)] },
                new TestCaseData((float?)1.0f, "Expected: NaN") { TypeArgs = [typeof(float?)] },
    #if !NETFRAMEWORK
                new TestCaseData((Half)1.0f, "Expected: NaN"),
                new TestCaseData((Half?)1.0f, "Expected: NaN") { TypeArgs = [typeof(Half?)] },
    #endif
                new TestCaseData(1, "Expected: NaN"),
                new TestCaseData("NaN", "Expected: NaN"),

                new TestCaseData((string?)null, "null") { TypeArgs = [typeof(string)] },
                new TestCaseData("hello", "\"hello\""),
                new TestCaseData(42, "42"),
                new TestCaseData(double.PositiveInfinity, double.PositiveInfinity.ToString(CultureInfo.InvariantCulture)),
                new TestCaseData(double.NegativeInfinity, double.NegativeInfinity.ToString(CultureInfo.InvariantCulture)),
                new TestCaseData(float.PositiveInfinity, double.PositiveInfinity.ToString(CultureInfo.InvariantCulture)),
                new TestCaseData(float.NegativeInfinity, double.NegativeInfinity.ToString(CultureInfo.InvariantCulture))
            ];
#pragma warning restore IDE0052 // Remove unread private members

        [Test, TestCaseSource(nameof(SuccessData))]
        public new void SucceedsWithGoodValues<TValue>(TValue value) => base.SucceedsWithGoodValues(value);

        [Test, TestCaseSource(nameof(FailureData))]
        public new void FailsWithBadValues<TValue>(TValue badValue, string message) => base.FailsWithBadValues(badValue, message);
    }
}
