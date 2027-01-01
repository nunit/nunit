// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Filters;
using NUnit.Framework.Tests.Attributes;

namespace NUnit.Framework.Tests.Internal.Filters
{
    public class InFilterTests : TestFilterTests
    {
        private const string NESTED_CLASS = "NUnit.TestData.Filters.NestingFixture+NestedFixture";

        [Test]
        public void OptimizeSameKind()
        {
            var filter = new OrFilter(new IdFilter("Id-1"), new IdFilter("Id-2"));

            Assert.That(InFilter.TryOptimize(filter, out var optimized), Is.True);

            Assert.That(optimized, Is.Not.Null);
            Assert.That(optimized.IsEmpty, Is.False);

            Assert.That(optimized.Match(new TestDummy { Id = "Id-1" }), Is.True);
            Assert.That(optimized.Match(new TestDummy { Id = "Id-2" }), Is.True);

            Assert.That(optimized.Match(new TestDummy { Id = "id-1" }), Is.False);
            Assert.That(optimized.Match(new TestDummy { Id = "Id-" }), Is.False);
            Assert.That(optimized.Match(new TestDummy { Id = string.Empty }), Is.False);
        }

        [Test]
        public void OptimizeMixed()
        {
            var filter = new OrFilter(new CategoryFilter("Dummy"), new FullNameFilter(ANOTHER_CLASS));

            Assert.That(filter.Match(DummyFixtureSuite));
            Assert.That(filter.Match(AnotherFixtureSuite));

            Assert.That(InFilter.TryOptimize(filter, out _), Is.False);
        }

        [Test]
        public void OptimizeEmpty()
        {
            var filter = new OrFilter(new TestFilter[] { });

            Assert.That(InFilter.TryOptimize(filter, out _), Is.False);
        }

        [Test]
        public void OptimizeAllRegex()
        {
            var filter = new OrFilter(new FullNameFilter(DUMMY_CLASS_REGEX, true), new FullNameFilter(ANOTHER_CLASS_REGEX, true));

            Assert.That(InFilter.TryOptimize(filter, out _), Is.False);
        }

        [Test]
        public void OptimizeSomeRegex()
        {
            var filter = new OrFilter(new FullNameFilter(DUMMY_CLASS_REGEX, true), new FullNameFilter("Dummy", false));

            Assert.That(InFilter.TryOptimize(filter, out _), Is.False);
        }

        [Test]
        public void BuildFromXmlFullName()
        {
            TestFilter filter = TestFilter.FromXml(
                $"<filter><or><test>{DUMMY_CLASS}</test><test>{ANOTHER_CLASS}</test></or></filter>");

            Assert.That(filter, Is.TypeOf<InFilter>());
            Assert.That(filter.Match(DummyFixtureSuite));
            Assert.That(filter.Match(AnotherFixtureSuite));
        }

        [Test]
        public void BuildFromXmlFullNamesAndRegex()
        {
            // The NUnit3TestAdapter selects tests by full name, and uses a regex for the names with characters
            // that are invalid in XML. One such name must not turn off the lookup of all the others.
            TestFilter filter = TestFilter.FromXml(
                $"<filter><or><test>{DUMMY_CLASS}</test><test re='1'>{ANOTHER_CLASS_REGEX}</test><test>Unknown</test></or></filter>");

            Assert.That(filter, Is.TypeOf<OrFilter>());
            TestFilter[] filters = ((OrFilter)filter).Filters;
            Assert.That(filters, Has.Length.EqualTo(2));
            Assert.That(filters[0], Is.TypeOf<InFilter>());
            Assert.That(filters[1], Is.TypeOf<FullNameFilter>());
        }

        [Test]
        public void OptimizeGroupsFiltersOfSameKind()
        {
            var category = new CategoryFilter("Dummy");
            var id = new IdFilter("Id-1");
            var filter = new OrFilter(
                new FullNameFilter("A"), category, new TestNameFilter("B"), id, new FullNameFilter("C"), new TestNameFilter("D"));

            TestFilter optimized = InFilter.Optimize(filter);

            Assert.That(optimized, Is.TypeOf<OrFilter>());
            TestFilter[] filters = ((OrFilter)optimized).Filters;
            Assert.That(filters, Has.Length.EqualTo(4));
            Assert.That(filters, Has.Exactly(2).TypeOf<InFilter>());
            Assert.That(filters, Does.Contain(category));
            Assert.That(filters, Does.Contain(id));
        }

        [Test]
        public void OptimizeKeepsFilterWithoutFiltersToGroup()
        {
            var filter = new OrFilter(new FullNameFilter("A"), new TestNameFilter("B"), new CategoryFilter("C"), new CategoryFilter("D"));

            Assert.That(InFilter.Optimize(filter), Is.SameAs(filter));
        }

        private static readonly TestFilter[][] FiltersOfEachKind =
        {
            new TestFilter[] { new ClassNameFilter(DUMMY_CLASS), new ClassNameFilter(NESTED_CLASS) },
            new TestFilter[] { new FullNameFilter(DUMMY_CLASS), new FullNameFilter(NESTED_CLASS) },
            new TestFilter[] { new MethodNameFilter("Test"), new MethodNameFilter("Test1") },
            new TestFilter[] { new NamespaceFilter("NUnit.TestData.Filters"), new NamespaceFilter("Unknown") },
            new TestFilter[] { new TestNameFilter("Test"), new TestNameFilter("DummyFixture") },
        };

        [Test]
        public void OptimizedFilterSelectsSameTests(
            [ValueSource(nameof(FiltersOfEachKind))] TestFilter[] filters,
            [Values] bool mixed)
        {
            // A test method has a class name, but a class filter does not match it explicitly.
            // If it did, a class filter would run the explicit tests of the class.
            var filter = new OrFilter(mixed
                ? [.. filters, new FullNameFilter(ANOTHER_CLASS_REGEX, isRegex: true)]
                : filters);
            TestFilter optimized = InFilter.Optimize(filter);
            Assert.That(optimized, Is.Not.SameAs(filter));

            using (Assert.EnterMultipleScope())
            {
                AssertSameSelection(TopLevelSuite);
            }

            void AssertSameSelection(ITest test)
            {
                Assert.That(optimized.Match(test), Is.EqualTo(filter.Match(test)), $"Match {test.FullName}");
                Assert.That(optimized.Pass(test), Is.EqualTo(filter.Pass(test)), $"Pass {test.FullName}");
                Assert.That(optimized.Pass(test, negated: true), Is.EqualTo(filter.Pass(test, negated: true)), $"Negated pass {test.FullName}");
                Assert.That(optimized.IsExplicitMatch(test), Is.EqualTo(filter.IsExplicitMatch(test)), $"IsExplicitMatch {test.FullName}");

                foreach (ITest child in test.Tests)
                    AssertSameSelection(child);
            }
        }

        [Test]
        public void WriteToXml()
        {
            var orFilters = new[]
            {
                new OrFilter(new ClassNameFilter("Id-1"), new ClassNameFilter("Id-2")),
                new OrFilter(new FullNameFilter("Id-1"), new FullNameFilter("Id-2")),
                new OrFilter(new IdFilter("Id-1"), new IdFilter("Id-2")),
                new OrFilter(new MethodNameFilter("Id-1"), new MethodNameFilter("Id-2")),
                new OrFilter(new NamespaceFilter("Id-1"), new NamespaceFilter("Id-2")),
                new OrFilter(new TestNameFilter("Id-1"), new TestNameFilter("Id-2")),
            };

            foreach (var orFilter in orFilters)
            {
                InFilter.TryOptimize(orFilter, out var inFilter);
                Assert.That(inFilter, Is.Not.Null);

                var orFilterXml = orFilter.ToXml(true).OuterXml;
                var inFilterXml = inFilter.ToXml(true).OuterXml;

                Assert.That(inFilterXml, Is.EqualTo(orFilterXml));
            }
        }
    }
}
