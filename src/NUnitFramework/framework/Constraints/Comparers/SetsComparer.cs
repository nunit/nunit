// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections;
using System.Collections.Generic;

namespace NUnit.Framework.Constraints.Comparers
{
    /// <summary>
    /// Comparator for two sets, which are equal when they hold the same items in any order.
    /// </summary>
    internal static class SetsComparer
    {
        public static EqualMethodResult Equal(object x, object y, ref Tolerance tolerance, ComparisonState state, NUnitEqualityComparer equalityComparer)
        {
            if (x is not IEnumerable xEnumerable || y is not IEnumerable yEnumerable || !IsSet(x.GetType()) || !IsSet(y.GetType()))
                return EqualMethodResult.TypesNotSupported;

            var expected = new List<object?>();
            foreach (object? item in xEnumerable)
                expected.Add(item);

            var matched = new bool[expected.Count];
            int firstUnmatched = 0;
            int matchedCount = 0;

            ComparisonState comparisonState = state.PushComparison(x, y);
            IList<NUnitEqualityComparer.FailurePoint> failurePoints = equalityComparer.FailurePoints;
            int failurePointCount = failurePoints.Count;

            foreach (object? actualItem in yEnumerable)
            {
                // Scan from the first unmatched item, so sets that enumerate in the same order match in one pass.
                int match = -1;
                for (int i = firstUnmatched; i < expected.Count; i++)
                {
                    if (matched[i])
                        continue;

                    EqualMethodResult result = equalityComparer.AreEqual(expected[i], actualItem, ref tolerance, comparisonState);

                    // A failed probe isn't a failure of the sets, so drop the failure points it left behind.
                    while (failurePoints.Count > failurePointCount)
                        failurePoints.RemoveAt(0);

                    if (result == EqualMethodResult.ToleranceNotSupported)
                        return result;

                    if (result == EqualMethodResult.ComparedEqual)
                    {
                        match = i;
                        break;
                    }
                }

                if (match < 0)
                    return EqualMethodResult.ComparedNotEqual;

                matched[match] = true;
                matchedCount++;
                while (firstUnmatched < matched.Length && matched[firstUnmatched])
                    firstUnmatched++;
            }

            return matchedCount == expected.Count
                ? EqualMethodResult.ComparedEqual
                : EqualMethodResult.ComparedNotEqual;
        }

        private static bool IsSet(Type type)
        {
            foreach (Type i in type.GetInterfaces())
            {
                if (!i.IsGenericType)
                    continue;

                Type definition = i.GetGenericTypeDefinition();
                if (definition == typeof(ISet<>))
                    return true;
#if NET5_0_OR_GREATER
                if (definition == typeof(IReadOnlySet<>))
                    return true;
#endif
            }

            return false;
        }
    }
}
