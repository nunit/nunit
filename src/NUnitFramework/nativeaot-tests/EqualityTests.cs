// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;

namespace NUnit.Framework.NativeAotTests
{
    [TestFixture]
    public sealed class EqualityTests
    {
        [Test]
        public void ExplicitIEquatableTakesPrecedenceOverObjectEquals()
        {
            Assert.That(new ExplicitEquatableValue(1), Is.EqualTo(new ExplicitEquatableValue(1)));
            Assert.That(new ExplicitEquatableValue(1), Is.Not.EqualTo(new ExplicitEquatableValue(2)));
        }
    }

    // Not nested in the fixture: the fixture's DynamicDependency would otherwise preserve this type's metadata too.
    internal readonly struct ExplicitEquatableValue : IEquatable<ExplicitEquatableValue>
    {
        private readonly int _value;

        public ExplicitEquatableValue(int value)
        {
            _value = value;
        }

        bool IEquatable<ExplicitEquatableValue>.Equals(ExplicitEquatableValue other) => _value == other._value;

        public override bool Equals(object? obj) => false;

        public override int GetHashCode() => _value;
    }
}
