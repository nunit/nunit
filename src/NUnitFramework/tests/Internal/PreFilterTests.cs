// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Reflection;
using NUnit.Framework.Internal;
using NUnit.TestData.SetupFixture.Namespace1;

namespace NUnit.Framework.Tests.Internal
{
    public class PreFilterTests
    {
        private const string NS = "NUnit.Framework.Tests.Internal";
        private const string FIXTURE = NS + ".PreFilterTestFixture";

        private static readonly Type FixtureType = typeof(PreFilterTestFixture);
        private static readonly MethodInfo Method1 = FixtureType.GetMethod(nameof(PreFilterTestFixture.Method1))!;
        private static readonly MethodInfo Method2 = FixtureType.GetMethod(nameof(PreFilterTestFixture.Method2))!;

        [Test]
        public void EmptyFilterMatchesEverything()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(PreFilter.Empty.IsEmpty);
                Assert.That(PreFilter.Empty.IsMatch(FixtureType));
                Assert.That(PreFilter.Empty.IsMatch(FixtureType, Method1));
            }
        }

        // Namespace
        [TestCase("NUnit", ExpectedResult = true)]
        [TestCase(NS, ExpectedResult = true)]
        [TestCase("NUnit.Framework.Tests.Inter", ExpectedResult = false)]
        // Fixture
        [TestCase(FIXTURE, ExpectedResult = true)]
        [TestCase(FIXTURE + "(1)", ExpectedResult = true)]
        [TestCase(FIXTURE + "2", ExpectedResult = false)]
        // Method
        [TestCase(FIXTURE + ".Method1", ExpectedResult = true)]
        [TestCase(FIXTURE + ".Method1(\"a.b\")", ExpectedResult = true)]
        [TestCase(FIXTURE + ".Unknown", ExpectedResult = true)]
        [TestCase("Unknown.Fixture.Method1", FIXTURE + ".Method1", ExpectedResult = true)]
        [TestCase("Unknown", "", ExpectedResult = false)]
        public bool MatchType(params string[] filters)
        {
            return CreateFilter(filters).IsMatch(FixtureType);
        }

        [TestCase(NS + ".PreFilterGenericFixture", ExpectedResult = true)]
        [TestCase(NS + ".PreFilterGenericFixture<Int32>", ExpectedResult = true)]
        [TestCase(NS + ".PreFilterGenericFixture<Int32>.Method1", ExpectedResult = true)]
        [TestCase(NS + ".PreFilterGenericFixture.Method1", ExpectedResult = true)]
        [TestCase(NS + ".PreFilterGeneric", ExpectedResult = false)]
        public bool MatchGenericType(string filter)
        {
            return CreateFilter(filter).IsMatch(typeof(PreFilterGenericFixture<>));
        }

        [TestCase("NUnit.TestData.SetupFixture.Namespace1", ExpectedResult = true)]
        [TestCase("NUnit.TestData.SetupFixture.Namespace1.SomeFixture", ExpectedResult = true)]
        [TestCase("NUnit.TestData.SetupFixture.Namespace1.SomeFixture.Test", ExpectedResult = true)]
        [TestCase("NUnit.TestData.SetupFixture.Namespace1.Sub.SomeFixture.Test", ExpectedResult = true)]
        [TestCase("NUnit.TestData.SetupFixture.Namespace10.SomeFixture.Test", ExpectedResult = false)]
        [TestCase("NUnit.TestData.SetupFixture.SomeFixture", ExpectedResult = false)]
        public bool MatchSetUpFixture(string filter)
        {
            return CreateFilter(filter).IsMatch(typeof(NUnitNamespaceSetUpFixture1));
        }

        [TestCase(NS, true, true)]
        [TestCase(FIXTURE, true, true)]
        [TestCase(FIXTURE + ".Method1", true, false)]
        [TestCase(FIXTURE + ".Method1(1)", true, false)]
        [TestCase(FIXTURE + ".Unknown", false, false)]
        // The highest level is used, in any order
        [TestCase(FIXTURE + ".Method1;" + FIXTURE, true, true)]
        [TestCase(FIXTURE + ";" + FIXTURE + ".Method1", true, true)]
        [TestCase(FIXTURE + ".Method1;" + NS, true, true)]
        [TestCase(FIXTURE + "(1);" + FIXTURE + "(1).Method1", true, true)]
        // No filter for a method of this fixture
        [TestCase("Unknown.Fixture.Method1", true, true)]
        public void MatchMethod(string filters, bool matchesMethod1, bool matchesMethod2)
        {
            var filter = CreateFilter(filters.Split(';'));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(filter.IsMatch(FixtureType, Method1), Is.EqualTo(matchesMethod1), nameof(Method1));
                Assert.That(filter.IsMatch(FixtureType, Method2), Is.EqualTo(matchesMethod2), nameof(Method2));
            }
        }

        private static PreFilter CreateFilter(params string[] filters)
        {
            var filter = new PreFilter();
            foreach (string text in filters)
                filter.Add(text);
            return filter;
        }
    }

    internal class PreFilterTestFixture
    {
        public void Method1()
        {
        }

        public void Method2()
        {
        }
    }

    internal class PreFilterGenericFixture<T>
    {
    }
}
