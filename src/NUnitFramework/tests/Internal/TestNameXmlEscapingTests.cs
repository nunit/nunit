// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Linq;
using System.Xml;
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

        // The arguments are code points, so the names of these test cases contain no invalid characters themselves.
        [TestCase(0xFFFF, ExpectedResult = nameof(MethodWithStringArg) + @"(""a\uffffb"")")]
        [TestCase(0x7F, ExpectedResult = nameof(MethodWithStringArg) + @"(""a\u007fb"")")]
        [TestCase(0x01, ExpectedResult = nameof(MethodWithStringArg) + @"(""a\u0001b"")")]
        [TestCase(0xD800, ExpectedResult = nameof(MethodWithStringArg) + @"(""a\ud800b"")")]
        public string InvalidCharacterInStringArgument_IsEscaped_Issue4826(int codePoint)
        {
            TestMethod test = BuildTestCase(new TestCaseData($"a{(char)codePoint}b"));

            AssertEscapedAndMatchesXml(test, test.Name);
            return test.Name;
        }

        [TestCase(0xFFFF, ExpectedResult = nameof(MethodWithCharArg) + @"('\uffff')")]
        [TestCase(0x7F, ExpectedResult = nameof(MethodWithCharArg) + @"('\u007f')")]
        [TestCase(0x01, ExpectedResult = nameof(MethodWithCharArg) + @"('\u0001')")]
        [TestCase(0xD800, ExpectedResult = nameof(MethodWithCharArg) + @"('\ud800')")]
        public string InvalidCharArgument_IsEscaped_Issue4826(int codePoint)
        {
            TestMethod test = BuildTestCase(new TestCaseData((char)codePoint), nameof(MethodWithCharArg));

            AssertEscapedAndMatchesXml(test, test.Name);
            return test.Name;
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

        private static TestMethod BuildTestCase(TestCaseData data, string methodName = nameof(MethodWithStringArg))
        {
            var method = new MethodWrapper(typeof(TestNameXmlEscapingTests), methodName);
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
                Assert.That(IndexOfInvalidXmlCharacter(test.Name), Is.EqualTo(-1), "Name contains an invalid XML character");
                Assert.That(IndexOfInvalidXmlCharacter(test.FullName), Is.EqualTo(-1), "FullName contains an invalid XML character");
                Assert.That(test.FullName, Does.EndWith("." + expectedName).Using(StringComparison.Ordinal));
                Assert.That(xml.Attributes["name"], Is.EqualTo(test.Name));
                Assert.That(xml.Attributes["fullname"], Is.EqualTo(test.FullName));
            }
        }

        // Characters outside the XML 1.0 Char production (https://www.w3.org/TR/xml/#charsets), plus
        // U+007F-U+0084 and U+0086-U+009F, which the XML report escapes as well. Returns -1 if there are none.
        private static int IndexOfInvalidXmlCharacter(string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];

                if (i + 1 < value.Length && XmlConvert.IsXmlSurrogatePair(value[i + 1], c))
                {
                    i++;
                    continue;
                }

                if (!XmlConvert.IsXmlChar(c) || (c >= 0x7F && c <= 0x84) || (c >= 0x86 && c <= 0x9F))
                    return i;
            }

            return -1;
        }

        private static void MethodWithStringArg(string s)
        {
        }

        private static void MethodWithCharArg(char c)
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
