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

        [Test]
        public void DefaultArraySegments()
        {
            Assert.That(default(ArraySegment<int>), Is.EqualTo(default(ArraySegment<int>)));
            Assert.That(default(ArraySegment<int>), Is.EqualTo(Array.Empty<int>()));
            Assert.That(new[] { 1, 2 }, Is.Not.EqualTo(default(ArraySegment<int>)));
        }

        [Test]
        public void ArraySegments()
        {
            int[] array = { 1, 2, 3, 4 };
            Assert.That(new ArraySegment<int>(array, 1, 2), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(new[] { 2, 3 }, Is.Not.EqualTo(new ArraySegment<int>(array, 0, 2)));
        }

        [Test(Description = "https://github.com/nunit/nunit/issues/3970")]
        public void EqualityTest()
        {
            var a = new ContainerClass("objA", 1);
            Assert.That(a, Is.Not.EqualTo(a.Value));
            Assert.That(a, Is.EqualTo(a));
            Assert.That(a.Value, Is.EqualTo(a.Value));
        }
    }

    internal class ContainerClass
    {
        private readonly string _info = "test";
        private readonly int _value = 0;
        public string Info => _info;
        public int Value => _value;

        public ContainerClass(string info, int value)
        {
            _info = info;
            _value = value;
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
