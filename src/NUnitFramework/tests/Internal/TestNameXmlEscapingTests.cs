// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Linq;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Builders;
using NUnit.TestData;

namespace NUnit.Framework.Tests.Internal
{
    /// <summary>
    /// Issue #4826: characters that are invalid in XML must be escaped in test names, and
    /// <see cref="ITest.Name"/> and <see cref="ITest.FullName"/> must match what the XML report contains.
    /// </summary>
    public class TestNameXmlEscapingTests
    {
        private const string Invalid = "bad\uFFFFname";
        private const string Escaped = "bad\\uffffname";

        // Nested types are displayed as "Outer+Inner".
        private const string FixtureDisplayName = nameof(TestNameXmlEscapingTests) + "+" + nameof(FixtureWithStringArg);

        [Test]
        public void TestCaseData_TestName_IsEscaped_Issue4826()
        {
            var data = new TestCaseData("x") { TestName = Invalid };

            AssertEscapedAndMatchesXml(BuildTestCase(data), Escaped);
        }

        [Test]
        public void TestCaseData_SetName_IsEscaped_Issue4826()
        {
            var data = new TestCaseData("x").SetName(Invalid);

            AssertEscapedAndMatchesXml(BuildTestCase(data), Escaped);
        }

        [Test]
        public void TestCaseData_SetNameWithPattern_IsEscaped_Issue4826()
        {
            var data = new TestCaseData("x").SetName("{m}_" + Invalid);

            TestMethod test = BuildTestCase(data);

            AssertEscapedAndMatchesXml(test, nameof(MethodWithStringArg) + "_" + Escaped);
        }

        [Test]
        public void TestCaseData_SetArgDisplayNames_IsEscaped_Issue4826()
        {
            var data = new TestCaseData("x").SetArgDisplayNames(Invalid);

            AssertEscapedAndMatchesXml(BuildTestCase(data), nameof(MethodWithStringArg) + "(" + Escaped + ")");
        }

        [Test]
        public void TestCaseData_StringArgument_IsEscaped_Issue4826()
        {
            var data = new TestCaseData(Invalid);

            AssertEscapedAndMatchesXml(BuildTestCase(data), nameof(MethodWithStringArg) + "(\"" + Escaped + "\")");
        }

        [Test]
        public void TestFixtureData_TestName_IsEscaped_Issue4826()
        {
            var data = new TestFixtureData { TestName = Invalid };

            AssertEscapedAndMatchesXml(BuildFixture(data), Escaped);
        }

        [Test]
        public void TestFixtureData_SetArgDisplayNames_IsEscaped_Issue4826()
        {
            var data = new TestFixtureData("x").SetArgDisplayNames(Invalid);

            AssertEscapedAndMatchesXml(BuildFixture(data), FixtureDisplayName + "(" + Escaped + ")");
        }

        [Test]
        public void TestFixtureData_StringArgument_IsEscaped_Issue4826()
        {
            var data = new TestFixtureData(Invalid);

            AssertEscapedAndMatchesXml(BuildFixture(data), FixtureDisplayName + "(\"" + Escaped + "\")");
        }

        [Test]
        public void TestCaseInParameterizedFixture_FullNameIsEscaped_Issue4826()
        {
            // With TestName set, the fixture argument is not used for the name, so it never reaches DisplayName.
            var data = new TestFixtureData("x") { TestName = "a\uFFFFb" };
            TestSuite fixture = new NUnitTestFixtureBuilder().BuildFrom(
                new TypeWrapper(typeof(InvalidXmlCharacterNameFixture)), PreFilter.Empty, data);

            AssertEscapedAndMatchesXml(fixture, "a\\uffffb");

            var testCase = (Test)fixture.Tests.OfType<ParameterizedMethodSuite>().Single().Tests.Single();
            AssertEscapedAndMatchesXml(testCase, nameof(InvalidXmlCharacterNameFixture.ParameterizedMethod) + "(\"a\\uffffb\")");
        }

        // Lone surrogates cannot be stored in attribute metadata, so the values come from a source.
        private static readonly string[] EscapingSamples =
        [
            "bad\uFFFFname",
            "del\u007Fchar",
            "soh\u0001char",
            "lone\uD800surrogate",
            "already\\uffffescaped",
            "plain ascii",
        ];

        [TestCaseSource(nameof(EscapingSamples))]
        public void EscapingTwice_DoesNotChangeTheResult_Issue4826(string value)
        {
            string once = XmlExtensions.EscapeInvalidXmlCharacters(value);
            string twice = XmlExtensions.EscapeInvalidXmlCharacters(once);

            Assert.That(twice, Is.EqualTo(once));
        }

        private static TestMethod BuildTestCase(TestCaseData data)
        {
            var method = new MethodWrapper(typeof(TestNameXmlEscapingTests), nameof(MethodWithStringArg));
            return new NUnitTestCaseBuilder().BuildTestMethod(method, null, new TestCaseParameters(data));
        }

        private static TestSuite BuildFixture(TestFixtureData data)
        {
            return new NUnitTestFixtureBuilder().BuildFrom(new TypeWrapper(typeof(FixtureWithStringArg)), PreFilter.Empty, data);
        }

        private static void AssertEscapedAndMatchesXml(Test test, string expectedName)
        {
            TNode xml = test.ToXml(false);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(test.Name, Is.EqualTo(expectedName));
                Assert.That(test.FullName, !Contains.Substring("\uFFFF").Using(StringComparison.Ordinal));
                Assert.That(test.FullName, Does.EndWith("." + expectedName).Using(StringComparison.Ordinal));
                Assert.That(xml.Attributes["name"], Is.EqualTo(test.Name));
                Assert.That(xml.Attributes["fullname"], Is.EqualTo(test.FullName));
            }
        }

        private static void MethodWithStringArg(string s)
        {
        }

        // No [Test] methods: only used as input for NUnitTestFixtureBuilder.
        public sealed class FixtureWithStringArg
        {
            public FixtureWithStringArg()
            {
            }

            public FixtureWithStringArg(string s)
            {
            }
        }
    }
}
