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

            // Same approach as the keys in DictionariesComparer.
            var tally = new CollectionTally<object>(xEnumerable, equalityComparer);
            tally.TryRemove(yEnumerable);
            return tally.Result.MissingItems.Count == 0 && tally.Result.ExtraItems.Count == 0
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
