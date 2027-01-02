// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using NUnit.Framework.Interfaces;

namespace NUnit.Framework.Internal.Filters
{
    /// <summary>
    /// ClassName filter selects tests based on the class FullName
    /// </summary>
    internal sealed class NamespaceFilter : SingleValueFilter
    {
        internal const string XmlElementName = "namespace";

        /// <summary>
        /// Construct a NamespaceFilter for a single namespace
        /// </summary>
        /// <param name="expectedValue">The namespace the filter will recognize.</param>
        /// <param name="isRegex">Indicated that the value in <paramref name="expectedValue"/> is a regular expression.</param>
        public NamespaceFilter(string expectedValue, bool isRegex = false) : base(expectedValue, isRegex)
        {
        }

        /// <inheritdoc/>
        public override string? GetValue(ITest test)
        {
            return test.TypeInfo?.Namespace;
        }

        /// <summary>
        /// Gets the element name
        /// </summary>
        /// <value>Element name</value>
        protected override string ElementName => XmlElementName;
    }
}
