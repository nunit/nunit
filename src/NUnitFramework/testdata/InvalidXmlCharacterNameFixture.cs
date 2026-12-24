// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using NUnit.Framework;

namespace NUnit.TestData
{
    /// <summary>
    /// Parameterized fixture used by the Issue #4826 tests. Its parameterized method
    /// gets an argument that contains U+FFFF from a TestCaseSource.
    /// </summary>
    public class InvalidXmlCharacterNameFixture
    {
        private static readonly string[] MethodSource = ["a\uFFFFb"];

        public InvalidXmlCharacterNameFixture(string value)
        {
        }

        [TestCaseSource(nameof(MethodSource))]
        public void ParameterizedMethod(string value)
        {
        }
    }
}
