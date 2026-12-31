// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

// These tests call Is.EqualTo(null) on purpose: null binds to the EqualTo(string?) overload.
#pragma warning disable NUnit4002 // Use Specific constraint

using System;
using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework.Constraints;
using NUnit.Framework.Internal;
using NUnit.TestData;

namespace NUnit.Framework.Tests.Constraints
{
    [TestFixture]
    public class NullEquivalentTests
    {
        private static readonly Handle Valid = new(1);

        [Test]
        public void WithoutPredicate_SentinelIsNotNull()
        {
            Assert.That(Handle.Invalid, Is.Not.Null);
            Assert.That(Handle.Invalid, Is.Not.EqualTo(null));
        }

        [Test]
        public void NullConstraint_UsesPredicate()
        {
            TestContext.AddNullEquivalent<Handle>(h => h.Id == 0);

            Assert.That(Handle.Invalid, Is.Null);
            Assert.That(Valid, Is.Not.Null);
            Assert.That(new[] { Valid }, Is.All.Not.Null);
            Assert.That(new[] { Handle.Invalid }, Has.None.Not.Null);
        }

        [Test]
        public void NotNull_FailsForNullEquivalent()
        {
            TestContext.AddNullEquivalent<Handle>(h => h.Id == 0);

            Assert.Throws<AssertionException>(() => Assert.That(Handle.Invalid, Is.Not.Null));
            Assert.Throws<AssertionException>(() => Assert.That(Valid, Is.Null));
        }

        [Test]
        public void EqualToNull_UsesPredicate()
        {
            TestContext.AddNullEquivalent<Handle>(h => h.Id == 0);

            Assert.That(Handle.Invalid, Is.EqualTo(null));
            Assert.That(Valid, Is.Not.EqualTo(null));
            Assert.Throws<AssertionException>(() => Assert.That(Handle.Invalid, Is.Not.EqualTo(null)));
        }

        [Test]
        public void EqualTo_UsesPredicateOnlyForNull()
        {
            TestContext.AddNullEquivalent<Name>(n => n.Value.Length == 0);

            Assert.That(Name.Empty, Is.EqualTo(null));
            Assert.That(Name.Empty, Is.EqualTo(string.Empty));
            Assert.That(Name.Empty, Is.Not.EqualTo("text"));
        }

        [Test]
        public void EqualToNull_StringOverloadUsesPredicate()
        {
            TestContext.AddNullEquivalent<object>(o => o is string { Length: 0 });

            var constraint = new EqualStringConstraint(null);
            Assert.That(constraint.ApplyTo(string.Empty).IsSuccess, Is.True);
            Assert.That(constraint.ApplyTo("text").IsSuccess, Is.False);
        }

        [Test]
        public void EqualToNull_AgreesWithIsNullForStrings()
        {
            TestContext.AddNullEquivalent<object>(o => o is string { Length: 0 });

            Assert.That(string.Empty, Is.Null);
            Assert.That(string.Empty, Is.EqualTo(null));
            Assert.That("text", Is.Not.EqualTo(null));
            Assert.That(string.Empty, Is.EqualTo(string.Empty));
        }

        [Test]
        public void PredicateAppliesToDerivedTypes()
        {
            TestContext.AddNullEquivalent<Handle>(h => h.Id == 0);

            Assert.That(new DerivedHandle(0), Is.Null);
            Assert.That(new DerivedHandle(1), Is.Not.Null);
        }

        [Test]
        public void PredicateCanBeAddedForInterfacesAndObject()
        {
            TestContext.AddNullEquivalent<IClosable>(c => c.IsClosed);
            TestContext.AddNullEquivalent<object>(o => o is string { Length: 0 });

            Assert.That(new Closable { IsClosed = true }, Is.Null);
            Assert.That(new Closable(), Is.Not.Null);
            Assert.That(string.Empty, Is.Null);
            Assert.That("text", Is.Not.Null);
        }

        [Test]
        public void UnionHoldingNullEquivalent_IsNull()
        {
            // The analyzer doesn't know that a union holding null, or a null-equivalent, is null.
#pragma warning disable NUnit2023 // Invalid NullConstraint usage
            Assert.That(default(GeneratedUnionType), Is.Null);
            Assert.That(default(GeneratedUnionType), Is.EqualTo(null));
            Assert.That(new GeneratedUnionType(new UnionMember()), Is.Not.Null);
            Assert.That(new GeneratedUnionType(new UnionMember()), Is.Not.EqualTo(null));

            TestContext.AddNullEquivalent<UnionMember>(_ => true);

            Assert.That(new GeneratedUnionType(new UnionMember()), Is.Null);
            Assert.That(new GeneratedUnionType(new UnionMember()), Is.EqualTo(null));
            Assert.That(new GeneratedUnionType(42), Is.Not.Null);
            Assert.That(new GeneratedUnionType(42), Is.Not.EqualTo(null));
#pragma warning restore NUnit2023 // Invalid NullConstraint usage
        }

        [Test]
        public void FailureMessage_DoesNotEnumerateNullEquivalent()
        {
            TestContext.AddNullEquivalent<DetachedRange>(r => ReferenceEquals(r, DetachedRange.Detached));

            var ex = Assert.Throws<AssertionException>(() => Assert.That(DetachedRange.Detached, Is.Not.Null));
            Assert.That(ex.Message, Does.Contain("Expected: not null").And.Contain("But was:  null NullEquivalentTests+DetachedRange"));

            ex = Assert.Throws<AssertionException>(() => Assert.That(DetachedRange.Detached, Is.Not.EqualTo(null)));
            Assert.That(ex.Message, Does.Contain("Expected: not equal to null").And.Contain("But was:  null NullEquivalentTests+DetachedRange"));
        }

        [Test]
        public void FailureMessage_UsesFormattedValue()
        {
            TestContext.AddNullEquivalent<Handle>(h => h.Id == 0, "<released handle>");

            var ex = Assert.Throws<AssertionException>(() => Assert.That(Handle.Invalid, Is.Not.Null));
            Assert.That(ex.Message, Does.Contain("But was:  <released handle>"));

            ex = Assert.Throws<AssertionException>(() => Assert.That(Valid, Is.Null));
            Assert.That(ex.Message, Does.Contain("But was:  <Handle(1)>"));
        }

        [Test]
        public void FailureMessage_UsesFormattedValueOfLastMatchingPredicate()
        {
            TestContext.AddNullEquivalent<Handle>(h => h.Id <= 0, "<invalid handle>");
            TestContext.AddNullEquivalent<Handle>(h => h.Id == 0, "<released handle>");

            var ex = Assert.Throws<AssertionException>(() => Assert.That(Handle.Invalid, Is.Not.Null));
            Assert.That(ex.Message, Does.Contain("But was:  <released handle>"));

            ex = Assert.Throws<AssertionException>(() => Assert.That(new Handle(-1), Is.Not.Null));
            Assert.That(ex.Message, Does.Contain("But was:  <invalid handle>"));
        }

        [Test]
        public void FailureMessage_ShowsUnionHoldingNullEquivalentAsTheUnion()
        {
            // "But was:" shows the actual value, which is the union. A union holding null prints as the union, not as null,
            // so a union holding a null-equivalent prints as the union too, not as the formatted value.
#pragma warning disable NUnit2023 // Invalid NullConstraint usage
            var ex = Assert.Throws<AssertionException>(() => Assert.That(default(GeneratedUnionType), Is.Not.Null));
            Assert.That(ex.Message, Does.Contain("But was:  GeneratedUnionType()"));

            TestContext.AddNullEquivalent<UnionMember>(_ => true, "<missing>");

            ex = Assert.Throws<AssertionException>(() => Assert.That(new GeneratedUnionType(new UnionMember()), Is.Not.Null));
#pragma warning restore NUnit2023 // Invalid NullConstraint usage
            Assert.That(ex.Message, Does.Contain("But was:  GeneratedUnionType(UnionMember { })").And.Not.Contain("<missing>"));
        }

        [Test]
        public void FailureMessage_UsesFormattedValueInOtherConstraints()
        {
            // The formatted value applies to every failure message, so two different null-equivalents print the same text.
            TestContext.AddNullEquivalent<Handle>(h => h.Id <= 0, "<released handle>");

            var ex = Assert.Throws<AssertionException>(() => Assert.That(new Handle(-1), Is.EqualTo(Handle.Invalid)));
            Assert.That(ex.Message, Does.Contain("Expected: <released handle>").And.Contain("But was:  <released handle>"));
        }

        [Test]
        public void PredicatesCombine()
        {
            TestContext.AddNullEquivalent<Handle>(h => h.Id == 0);
            TestContext.AddNullEquivalent<Handle>(h => h.Id < 0);

            Assert.That(Handle.Invalid, Is.Null);
            Assert.That(new Handle(-1), Is.Null);
            Assert.That(Valid, Is.Not.Null);
        }

        [Test]
        public void Assume_TreatsNullEquivalentAsNull()
        {
            TestContext.AddNullEquivalent<Handle>(h => h.Id == 0);

            // A failed assumption makes the test Inconclusive instead of Failed, so check that none throws.
            Assert.DoesNotThrow(() => Assume.That(Handle.Invalid, Is.Null));
            Assert.DoesNotThrow(() => Assume.That(Handle.Invalid, Is.EqualTo(null)));
        }

        [Test]
        public void NullableTypes_CanNotBeRegistered()
        {
            Assert.Throws<ArgumentException>(() => TestContext.AddNullEquivalent<Slot?>(s => s?.Index < 0));
        }

        [Test]
        public void NullPredicate_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => TestContext.AddNullEquivalent<Handle>(null!));
        }

        [Test]
        public void ValueTypes_CanBeNullEquivalent()
        {
            TestContext.AddNullEquivalent<Slot>(s => s.Index < 0);

            // The analyzer doesn't know about null-equivalent value types.
#pragma warning disable NUnit2023 // Invalid NullConstraint usage
            Assert.That(new Slot { Index = -1 }, Is.Null);
            Assert.That(new Slot { Index = -1 }, Is.EqualTo(null));
            Assert.That(new Slot { Index = 1 }, Is.Not.Null);
            Assert.That(new Slot { Index = 1 }, Is.Not.EqualTo(null));
#pragma warning restore NUnit2023 // Invalid NullConstraint usage
        }

        [Test]
        public void PredicateIsInheritedByChildContextsAndNotLeakedToParent()
        {
            using (new TestExecutionContext.IsolatedContext())
            {
                TestContext.AddNullEquivalent<Handle>(h => h.Id == 0);

                using (new TestExecutionContext.IsolatedContext())
                {
                    Assert.That(Handle.Invalid, Is.Null, "child context");
                }

                Assert.That(Handle.Invalid, Is.Null, "context that added the predicate");
            }

            Assert.That(Handle.Invalid, Is.Not.Null, "parent context");
        }

        [Test]
        public async Task PredicateFlowsToTasks()
        {
            TestContext.AddNullEquivalent<Handle>(h => h.Id == 0);

            await Task.Run(() => Assert.That(Handle.Invalid, Is.Null));
        }

        [Test]
        public void PredicateIsNotCalledForOtherTypesOrNull()
        {
            int calls = 0;
            TestContext.AddNullEquivalent<Handle>(h =>
            {
                calls++;
                return false;
            });

            Assert.That((object?)null, Is.Null);
            Assert.That("text", Is.Not.Null);
            Assert.That((object)0, Is.Not.Null);
            Assert.That(calls, Is.Zero);
        }

        // A type that represents "no value" with a sentinel instance, like a released handle.
        private class Handle
        {
            public static readonly Handle Invalid = new(0);

            public Handle(int id) => Id = id;

            public int Id { get; }

            public override string ToString() => $"Handle({Id})";
        }

        private sealed class DerivedHandle : Handle
        {
            public DerivedHandle(int id)
                : base(id)
            {
            }
        }

        private interface IClosable
        {
            bool IsClosed { get; }
        }

        private sealed class Closable : IClosable
        {
            public bool IsClosed { get; set; }
        }

        // A sentinel that is also a collection and can't be enumerated, like a destroyed native object.
        private sealed class DetachedRange : IEnumerable
        {
            public static readonly DetachedRange Detached = new();

            public IEnumerator GetEnumerator() => throw new InvalidOperationException("The range is detached.");
        }

        private sealed class Name : IEquatable<string>
        {
            public static readonly Name Empty = new(string.Empty);

            public Name(string value) => Value = value;

            public string Value { get; }

            public bool Equals(string? other) => Value == other;
        }

        private struct Slot
        {
            public int Index;
        }
    }

    [TestFixture]
    public class NullEquivalentOneTimeSetUpTests
    {
        [OneTimeSetUp]
        public void AddPredicate()
        {
            TestContext.AddNullEquivalent<Handle>(h => ReferenceEquals(h, Handle.Invalid));
        }

        [Test]
        public void PredicateAddedInOneTimeSetUp_AppliesToTests()
        {
            Assert.That(Handle.Invalid, Is.Null);
            Assert.That(Handle.Invalid, Is.EqualTo(null));
        }

        private sealed class Handle
        {
            public static readonly Handle Invalid = new();
        }
    }
}
