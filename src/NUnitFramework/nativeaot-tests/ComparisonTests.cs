// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;

namespace NUnit.Framework.NativeAotTests
{
    [TestFixture]
    public sealed class ComparisonTests
    {
        [Test]
        public void IComparableOfTTakesPrecedenceOverIComparable()
        {
            Assert.That(new ComparableValue(2), Is.GreaterThan(new ComparableValue(1)));
            Assert.That(new ComparableValue(2), Is.InRange(new ComparableValue(1), new ComparableValue(3)));
            Assert.That(new[] { new ComparableValue(1), new ComparableValue(2) }, Is.Ordered);
        }

        [Test]
        public void ExplicitIComparableOfTTakesPrecedenceOverIComparable()
        {
            Assert.That(new ExplicitComparableValue(2), Is.GreaterThan(new ExplicitComparableValue(1)));
            Assert.That(new ExplicitComparableValue(1), Is.LessThan(new ExplicitComparableValue(2)));
        }
    }

    // Not nested in the fixture: the fixture's DynamicDependency would otherwise preserve these types' metadata too.
    // IComparable.CompareTo throws, so a fallback to it can't make the tests pass.
    internal readonly struct ComparableValue : IComparable<ComparableValue>, IComparable
    {
        private readonly int _value;

        public ComparableValue(int value)
        {
            _value = value;
        }

        public int CompareTo(ComparableValue other) => _value.CompareTo(other._value);

        int IComparable.CompareTo(object? obj) => throw new InvalidOperationException("IComparable<T>.CompareTo should be used");
    }

    internal readonly struct ExplicitComparableValue : IComparable<ExplicitComparableValue>, IComparable
    {
        private readonly int _value;

        public ExplicitComparableValue(int value)
        {
            _value = value;
        }

        int IComparable<ExplicitComparableValue>.CompareTo(ExplicitComparableValue other) => _value.CompareTo(other._value);

        public int CompareTo(object? obj) => throw new InvalidOperationException("IComparable<T>.CompareTo should be used");
    }
}
