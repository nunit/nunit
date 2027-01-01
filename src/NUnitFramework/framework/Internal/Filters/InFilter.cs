// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using NUnit.Framework.Interfaces;

namespace NUnit.Framework.Internal.Filters
{
    /// <summary>
    /// Optimized filter to check in condition using HashSet.
    /// </summary>
    internal sealed class InFilter : TestFilter
    {
        private readonly SingleValueFilter _filter;
        private readonly HashSet<string?> _values;

        /// <summary>
        /// Constructs new InFilter.
        /// </summary>
        /// <param name="filter">One of the filters to replace, which gives the value of a test to check.</param>
        /// <param name="values">Valid values for the filter.</param>
        private InFilter(SingleValueFilter filter, IEnumerable<string?> values)
        {
            _filter = filter;
            _values = new HashSet<string?>(values);
        }

        /// <summary>
        /// Optimizes an OrFilter so that its exact values are looked up in a HashSet instead of being compared one by one.
        /// Filters which cannot be looked up, such as regular expressions, are kept as they are.
        /// </summary>
        /// <param name="orFilter">The filter to optimize.</param>
        /// <returns>An equivalent filter, or <paramref name="orFilter"/> itself if there is nothing to optimize.</returns>
        public static TestFilter Optimize(OrFilter orFilter)
        {
            if (TryOptimize(orFilter, out InFilter? inFilter))
                return inFilter;

            var lookups = new Dictionary<Type, List<TestFilter>>();
            var others = new List<TestFilter>();

            foreach (var filter in orFilter.Filters)
            {
                if (filter is not SingleValueFilter { IsRegex: false })
                {
                    others.Add(filter);
                    continue;
                }

                if (!lookups.TryGetValue(filter.GetType(), out List<TestFilter>? sameKind))
                {
                    sameKind = new List<TestFilter>();
                    lookups.Add(filter.GetType(), sameKind);
                }

                sameKind.Add(filter);
            }

            // The lookups go first, they are cheaper than the other filters
            var filters = new List<TestFilter>();
            foreach (List<TestFilter> sameKind in lookups.Values)
            {
                if (sameKind.Count > 1 && TryOptimize(new OrFilter(sameKind.ToArray()), out inFilter))
                    filters.Add(inFilter);
                else
                    filters.AddRange(sameKind);
            }

            if (filters.Count + others.Count == orFilter.Filters.Length)
                return orFilter;

            filters.AddRange(others);
            return new OrFilter(filters.ToArray());
        }

        /// <summary>
        /// Tries to optimize OrFilter into InFilter if contained filters are all same and non-regex.
        /// </summary>
        public static bool TryOptimize(OrFilter orFilter, [NotNullWhen(true)] out InFilter? optimized)
        {
            optimized = null;

            TestFilter[] filters = orFilter.Filters;
            if (filters.Length == 0 || filters[0] is not SingleValueFilter first)
                return false;

            // eagerly build expected value collection
            var expectedValues = new List<string?>(filters.Length);

            // Use foreach-loop against array instead of LINQ for best performance
            foreach (TestFilter filter in filters)
            {
                if (filter is not SingleValueFilter { IsRegex: false } exact || exact.GetType() != first.GetType())
                    return false;

                expectedValues.Add(exact.ExpectedValue);
            }

            optimized = new InFilter(first, expectedValues);
            return true;
        }

        public override bool Match(ITest test)
        {
            return _values.Contains(_filter.GetValue(test));
        }

        public override TNode AddToXml(TNode parentNode, bool recursive)
        {
            // we transform OrFilter so that's our root
            TNode result = parentNode.AddElement(OrFilter.XmlElementName);

            foreach (var value in _values)
            {
                if (value is not null)
                {
                    result.AddElement(_filter.XmlName, value);
                }
            }

            return result;
        }
    }
}
