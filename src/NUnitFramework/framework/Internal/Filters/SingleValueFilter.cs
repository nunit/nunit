// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using NUnit.Framework.Interfaces;

namespace NUnit.Framework.Internal.Filters
{
    /// <summary>
    /// A filter that matches a single value of a test, so that <see cref="InFilter"/> can look up
    /// many exact values of the same kind at once.
    /// </summary>
    internal abstract class SingleValueFilter : ValueMatchFilter
    {
        protected SingleValueFilter(string expectedValue, bool isRegex) : base(expectedValue, isRegex)
        {
        }

        /// <summary>
        /// Gets the value of the test that is compared with the expected value,
        /// or <see langword="null"/> if this kind of filter never matches the test.
        /// </summary>
        /// <param name="test">The test to get the value of.</param>
        public abstract string? GetValue(ITest test);

        /// <summary>
        /// Gets the name of the XML element of this kind of filter.
        /// </summary>
        public string XmlName => ElementName;

        /// <summary>
        /// Match a test against a single value.
        /// </summary>
        public override bool Match(ITest test)
        {
            return Match(GetValue(test));
        }
    }
}
