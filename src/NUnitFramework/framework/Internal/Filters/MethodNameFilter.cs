// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using NUnit.Framework.Interfaces;

namespace NUnit.Framework.Internal.Filters
{
    /// <summary>
    /// FullName filter selects tests based on their FullName
    /// </summary>
    internal sealed class MethodNameFilter : SingleValueFilter
    {
        internal const string XmlElementName = "method";

        /// <summary>
        /// Construct a MethodNameFilter for a single name
        /// </summary>
        /// <param name="expectedValue">The name the filter will recognize.</param>
        /// <param name="isRegex">Indicated that the value in <paramref name="expectedValue"/> is a regular expression.</param>
        public MethodNameFilter(string expectedValue, bool isRegex = false) : base(expectedValue, isRegex)
        {
        }

        /// <inheritdoc/>
        public override string? GetValue(ITest test)
        {
            return test.MethodName;
        }

        /// <summary>
        /// Gets the element name
        /// </summary>
        /// <value>Element name</value>
        protected override string ElementName => XmlElementName;
    }
}
