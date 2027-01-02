// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System.Collections.Generic;
using NUnit.Framework.Constraints;

namespace NUnit.Framework.Tests.Constraints
{
    // https://github.com/nunit/nunit/issues/3441
    [TestFixture]
    public class SetEqualityTests
    {
        private static HashSet<string> Abc() => new() { "A", "B", "C" };

        private static HashSet<string> Cba() => new() { "C", "B", "A" };

        [Test]
        public void HashSetsWithSameItemsInDifferentOrder_AreEqual()
        {
            Assert.That(Cba(), Is.EqualTo(Abc()));
        }

        [Test]
        public void HashSetsWithDifferentItems_AreNotEqual()
        {
            Assert.That(new HashSet<string> { "A", "B", "D" }, Is.Not.EqualTo(Abc()));
            Assert.That(new HashSet<string> { "A", "B" }, Is.Not.EqualTo(Abc()));
        }

        [Test]
        public void DifferentSetTypesWithSameItems_AreEqual()
        {
            Assert.That(new SortedSet<int> { 1, 2, 3 }, Is.EqualTo(new HashSet<int> { 3, 2, 1 }));
        }

        [Test]
        public void SortedSetsWithDifferentComparers_AreEqual()
        {
            var descending = new SortedSet<int>(Comparer<int>.Create((a, b) => b.CompareTo(a))) { 1, 2, 3 };

            Assert.That(descending, Is.EqualTo(new SortedSet<int> { 1, 2, 3 }));
            Assert.That(descending, Is.EquivalentTo(new SortedSet<int> { 1, 2, 3 }));
        }

        [Test]
        public void SortedSetsWithDifferentItems_AreNotEqual()
        {
            Assert.That(new SortedSet<int> { 1, 2, 4 }, Is.Not.EqualTo(new SortedSet<int> { 1, 2, 3 }));
        }

        [Test]
        public void SetItemsUseTheConstraintModifiers()
        {
            Assert.That(new HashSet<string> { "b", "a" }, Is.EqualTo(new HashSet<string> { "A", "B" }).IgnoreCase);
        }

        [Test]
        public void SetsInsideAList_AreEquivalent()
        {
            Assert.That(new List<HashSet<string>> { Cba() }, Is.EquivalentTo(new List<HashSet<string>> { Abc() }));
        }

        [Test]
        public void SetsAsDictionaryValues_AreEqual()
        {
            var expected = new Dictionary<string, HashSet<string>> { ["k"] = Abc() };
            var actual = new Dictionary<string, HashSet<string>> { ["k"] = Cba() };

            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(actual, Is.EquivalentTo(expected));
        }

        [Test]
        public void SetItemsUseTheTolerance()
        {
            Assert.That(new HashSet<double> { 1.05 }, Is.EqualTo(new HashSet<double> { 1.0 }).Within(0.1));
            Assert.That(new HashSet<double> { 1.2 }, Is.Not.EqualTo(new HashSet<double> { 1.0 }).Within(0.1));
        }

        [Test]
        public void NestedSetItemsUseTheTolerance()
        {
            var expected = new List<HashSet<double>> { new() { 1.0, 2.0 } };
            var actual = new List<HashSet<double>> { new() { 2.05, 1.05 } };

            Assert.That(actual, Is.EqualTo(expected).Within(0.1));
        }

        [Test]
        public void SelfContainingSets_DoNotRecurseForever()
        {
            var x = new HashSet<object>();
            x.Add(x);
            var y = new HashSet<object>();
            y.Add(y);

            var comparer = new NUnitEqualityComparer();
            comparer.ExternalComparers.Add(new DetectRecursionComparer(30));
            var tolerance = Tolerance.Default;

            bool equal = true;
            Assert.DoesNotThrow(() => equal = comparer.AreEqual(x, y, ref tolerance));
            Assert.That(equal, Is.False);
        }

        [Test]
        public void MatchingSetItems_LeavesNoFailurePoints()
        {
            var comparer = new NUnitEqualityComparer();
            var tolerance = Tolerance.Default;
            var expected = new List<HashSet<int[]>> { new() { new[] { 1, 2 } } };
            var actual = new List<HashSet<int[]>> { new() { new[] { 1, 3 } } };

            Assert.That(comparer.AreEqual(expected, actual, ref tolerance), Is.False);

            // Only the list's own failure point, nothing from inside the set.
            Assert.That(comparer.FailurePoints, Has.Count.EqualTo(1));
            Assert.That(comparer.FailurePoints[0].Position, Is.EqualTo(0));
        }

        [Test]
        public void SetComparedWithAList_IsStillOrdered()
        {
            Assert.That(new List<int> { 2, 1 }, Is.Not.EqualTo(new HashSet<int> { 1, 2 }));
        }
    }
}
