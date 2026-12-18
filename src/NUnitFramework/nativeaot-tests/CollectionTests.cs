// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using NUnit.Framework.Constraints;
using NUnit.Framework.Internal;

namespace NUnit.Framework.NativeAotTests
{
    // These constraints create generic code for the collection's item type at runtime,
    // which NativeAOT can't do for value types.
    [TestFixture]
    public sealed class CollectionTests
    {
        [Test]
        public void ItemConstraintsOnValueTypeCollections()
        {
            var ints = new List<int> { 1, 2 };
            Assert.That(ints, Has.All.GreaterThan(0));
            Assert.That(ints, Has.Some.EqualTo(2));
            Assert.That(ints, Has.None.EqualTo(3));
            Assert.That(ints, Has.Exactly(1).EqualTo(2));

            var items = new[] { new CollectionItem(1), new CollectionItem(2) };
            Assert.That(items, Has.Exactly(1).EqualTo(new CollectionItem(2)));

            // A value-type collection of reference-type items.
            Assert.That(ImmutableArray.Create("a", "b"), Has.All.Not.Empty);
        }

        [Test]
        public void ItemConstraintFailureOnValueTypeCollection()
        {
            Assert.That(GetFailureMessage(Has.All.GreaterThan(1), new List<int> { 1, 2 }), Is.EqualTo(
                "  Expected: all items greater than 1" + NewLine +
                "  But was:  < 1, 2 >" + NewLine +
                "  First non-matching item at index [0]:  1" + NewLine));
        }

        [Test]
        public void EquivalentValueTypeCollections()
        {
            var items = new[] { new CollectionItem(1), new CollectionItem(2) };
            Assert.That(items, Is.EquivalentTo(new[] { new CollectionItem(2), new CollectionItem(1) }));
            Assert.That(items, Is.Not.EquivalentTo(new[] { new CollectionItem(2), new CollectionItem(3) }));
            Assert.That(items, Is.SubsetOf(new[] { new CollectionItem(3), new CollectionItem(2), new CollectionItem(1) }));
            Assert.That(new[] { new ExplicitEquatableValue(1) }, Is.EquivalentTo(new[] { new ExplicitEquatableValue(1) }));
        }

        [Test]
        [DefaultFloatingPointTolerance(0.1)]
        public void EquivalentFloatCollectionsIgnoreDefaultTolerance()
        {
            Assert.That(new[] { 1f }, Is.Not.EquivalentTo(new[] { 1.05f }));
            Assert.That(new[] { (Half)1 }, Is.Not.EquivalentTo(new[] { (Half)1.05 }));
        }

        [Test]
        public void EquivalentValueTypeCollectionsFailure()
        {
            var items = new[] { new CollectionItem(1), new CollectionItem(2) };
            Assert.That(GetFailureMessage(Is.EquivalentTo(new[] { new CollectionItem(2), new CollectionItem(3) }), items), Is.EqualTo(
                "  Expected: equivalent to < 2, 3 >" + NewLine +
                "  But was:  < 1, 2 >" + NewLine +
                "  Missing (1): < 3 >" + NewLine +
                "  Extra (1): < 1 >" + NewLine));
        }

        [Test]
        public void UniqueValueTypeCollections()
        {
            Assert.That(new[] { 1, 2, 3 }, Is.Unique);
            Assert.That(new[] { new CollectionItem(1), new CollectionItem(2) }, Is.Unique);
            Assert.That(new ArrayList { new CollectionItem(1), new CollectionItem(2) }, Is.Unique);
            Assert.That(new ArrayList { 'a', 'A' }, Is.Not.Unique.IgnoreCase);
            Assert.That(new ArrayList { ' ', null, '\t' }, Is.Not.Unique.IgnoreWhiteSpace);

            // object.Equals always returns false for this type, so this checks that IEquatable<T>.Equals is used.
            Assert.That(new[] { new ExplicitEquatableValue(1), new ExplicitEquatableValue(1) }, Is.Not.Unique);
            Assert.That(new ArrayList { new ExplicitEquatableValue(1), new ExplicitEquatableValue(1) }, Is.Not.Unique);
        }

        [Test]
        public void UniqueValueTypeCollectionsFailure()
        {
            Assert.That(GetFailureMessage(Is.Unique, new[] { new CollectionItem(1), new CollectionItem(2), new CollectionItem(1) }), Is.EqualTo(
                "  Expected: all items unique" + NewLine +
                "  But was:  < 1, 2, 1 >" + NewLine +
                "  Not unique items: < 1 >" + NewLine));
        }

        private static string NewLine => System.Environment.NewLine;

        private static string GetFailureMessage<TActual>(IResolveConstraint constraint, TActual actual)
        {
            var result = constraint.Resolve().ApplyTo(actual);
            Assert.That(result.IsSuccess, Is.False);

            var writer = new TextMessageWriter();
            result.WriteMessageTo(writer);
            return writer.ToString();
        }
    }

    // Not nested in the fixture: the fixture's DynamicDependency would otherwise preserve this type's metadata too.
    internal readonly struct CollectionItem
    {
        private readonly int _value;

        public CollectionItem(int value)
        {
            _value = value;
        }

        public override string ToString() => _value.ToString();
    }
}
