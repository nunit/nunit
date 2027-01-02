// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections.Generic;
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
        /// <param name="filters">The filters to replace, which are exact and all of the same kind.</param>
        private InFilter(List<SingleValueFilter> filters)
        {
            _filter = filters[0];
            _values = new HashSet<string?>();
            foreach (SingleValueFilter filter in filters)
                _values.Add(filter.ExpectedValue);
        }

        /// <summary>
        /// Optimizes an OrFilter so that its exact values are looked up in a HashSet instead of being compared one by one.
        /// Filters which cannot be looked up, such as regular expressions, are kept as they are.
        /// </summary>
        /// <param name="orFilter">The filter to optimize.</param>
        /// <returns>An equivalent filter, or <paramref name="orFilter"/> itself if there is nothing to optimize.</returns>
        public static TestFilter Optimize(OrFilter orFilter)
        {
            var lookups = new Dictionary<Type, List<SingleValueFilter>>();
            var others = new List<TestFilter>();

            foreach (TestFilter filter in orFilter.Filters)
            {
                if (filter is not SingleValueFilter { IsRegex: false } exact)
                {
                    others.Add(filter);
                    continue;
                }

                if (!lookups.TryGetValue(exact.GetType(), out List<SingleValueFilter>? sameKind))
                {
                    sameKind = new List<SingleValueFilter>();
                    lookups.Add(exact.GetType(), sameKind);
                }

                sameKind.Add(exact);
            }

            if (lookups.Count + others.Count == orFilter.Filters.Length)
                return orFilter;

            // The lookups go first, they are cheaper than the other filters
            var filters = new List<TestFilter>(lookups.Count + others.Count);
            foreach (List<SingleValueFilter> sameKind in lookups.Values)
                filters.Add(sameKind.Count > 1 ? new InFilter(sameKind) : sameKind[0]);

            filters.AddRange(others);
            return filters.Count == 1 ? filters[0] : new OrFilter(filters.ToArray());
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
