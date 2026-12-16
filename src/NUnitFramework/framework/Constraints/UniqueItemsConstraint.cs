// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework.Constraints.Comparers;
using NUnit.Framework.Internal;

namespace NUnit.Framework.Constraints
{
    /// <summary>
    /// UniqueItemsConstraint tests whether all the items in a
    /// collection are unique.
    /// </summary>
    public class UniqueItemsConstraint : CollectionItemsEqualConstraint
    {
        /// <summary>
        /// The Description of what this constraint tests, for
        /// use in messages and in the ConstraintResult.
        /// </summary>
        public override string Description => "all items unique";

        /// <summary>
        /// Check that all items are unique.
        /// </summary>
        /// <param name="actual"></param>
        /// <returns></returns>
        protected override bool Matches(IEnumerable actual)
        {
            var nonUniqueItems = GetNonUniqueItems(actual);
            return nonUniqueItems.Count == 0;
        }

        /// <inheritdoc />
        public override ConstraintResult ApplyTo<TActual>(TActual actual)
        {
            IEnumerable enumerable = ConstraintUtils.RequireActual<IEnumerable>(actual, nameof(actual));

            var nonUniqueItems = GetNonUniqueItems(enumerable);

            return new UniqueItemsConstraintResult(this, actual, nonUniqueItems);
        }

        private ICollection OriginalAlgorithm(IEnumerable actual)
        {
            var nonUniques = new List<object>();
            var processedItems = new List<object>();

            foreach (var o1 in actual)
            {
                var isUnique = true;
                var unknownNonUnique = false;

                foreach (var o2 in processedItems)
                {
                    if (ItemsEqual(o1, o2))
                    {
                        isUnique = false;
                        unknownNonUnique = !nonUniques.Any(o2 => ItemsEqual(o1, o2));
                        break;
                    }
                }

                if (isUnique)
                {
                    processedItems.Add(o1);
                }
                else if (unknownNonUnique)
                {
                    nonUniques.Add(o1);
                    if (nonUniques.Count == MsgUtils.DefaultMaxItems)
                        break;
                }
            }

            return nonUniques;
        }

        private ICollection TryInferFastPath(IEnumerable actual)
        {
            var allTypes = new List<Type>();
            var allItems = new List<object>();
            foreach (var item in actual)
            {
                allItems.Add(item);
                if (item is not null)
                    allTypes.Add(item.GetType());
            }

            // Partly optimization, partly makes any subsequent all()/any() calls reliable
            if (allTypes.Count == 0)
                return Array.Empty<object>();

            var distinctTypes = allTypes.Distinct().ToList();
            if (distinctTypes.Count == 1)
            {
                var itemsType = distinctTypes[0];

                // Nulls are not part of allTypes, so a collection of chars with nulls must be handled as char?
                if (itemsType == typeof(char) && allTypes.Count != allItems.Count)
                    itemsType = typeof(char?);

                if (IsTypeSafeForFastPath(itemsType))
                {
                    if (!Reflect.CanMakeGenericCodeFor(itemsType))
                        return TryStringsOrCharsUniqueUsingModifiers(itemsType, allItems) ?? OriginalAlgorithm(allItems);

                    var itemsOfT = ItemsCastMethod.MakeGenericMethod(itemsType).Invoke(null, new[] { actual })!;

                    return TryStringsOrCharsUniqueUsingModifiers(itemsType, (IEnumerable)itemsOfT)
                        ?? (ICollection)ItemsUniqueMethod.MakeGenericMethod(itemsType).Invoke(null, new[] { itemsOfT })!;
                }
            }
            else
            {
                if (distinctTypes.All(o => IsTypeSafeForFastPath(o) && !IsSpecialComparisonType(o)))
                {
                    return (ICollection)ItemsUnique(allItems);
                }
            }

            // actual may only be readable once, so use the items already read.
            return OriginalAlgorithm(allItems);
        }

        private static bool IsSpecialComparisonType(Type type)
        {
            if (type.IsGenericType)
            {
                // Parts of different types can still be equal, like (1, "a") and (1L, "a").
                return type.IsValueTuple() || type.IsKeyValuePair();
            }
            else if (Numerics.IsNumericType(type))
            {
                return true;
            }
            else
            {
                return
                    type == typeof(string)
                    || type == typeof(char)
                    || type == typeof(DateTimeOffset)
                    || type == typeof(DictionaryEntry);
            }
        }

        private ICollection GetNonUniqueItems(IEnumerable actual)
        {
            // If the user specified any external comparer with Using, exit
            if (UsingExternalComparer)
                return OriginalAlgorithm(actual);

            // If IEnumerable<T> is not implemented exit,
            // Otherwise return value is the Type of T
            Type? memberType = GetGenericTypeArgument(actual);
            if (memberType is null)
                return TryInferFastPath(actual);
            else if (!IsTypeSafeForFastPath(memberType))
                return OriginalAlgorithm(actual);

            var nonUniques = TryStringsOrCharsUniqueUsingModifiers(memberType, actual);
            if (nonUniques is not null)
                return nonUniques;

            // NativeAOT may not have ItemsUnique<T> for a value type. Hashing boxed items would use object.Equals
            // instead of IEquatable<T>.Equals, so use NUnit's comparer instead.
            if (!Reflect.CanMakeGenericCodeFor(memberType))
                return OriginalAlgorithm(actual);

            return (ICollection)ItemsUniqueMethod.MakeGenericMethod(memberType).Invoke(null, new object[] { actual })!;
        }

        // The fast path finds duplicates by hashing with EqualityComparer<T>.Default. A type is safe for it when its
        // own Equals and GetHashCode give the same answer as NUnitEqualityComparer under the current modifiers.
        private bool IsTypeSafeForFastPath(Type? type)
        {
            if (type is null || !type.IsSealed || IsHandledSpeciallyByNUnit(type))
                return false;

            type = Nullable.GetUnderlyingType(type) ?? type;

            if (IsAffectedByDefaultFloatingPointTolerance(type))
                return false;

            if (type == typeof(DictionaryEntry))
                return false; // Key and Value are object, so they could be anything

            // NUnit compares value tuples and key/value pairs part by part, so their own Equals only agrees when every part is safe.
            if (type.IsValueTuple() || type.IsKeyValuePair())
                return type.GetGenericArguments().All(IsPartSafeForFastPath);

            // For example a sealed class derived from Tuple<>, which NUnit compares through IStructuralEquatable.
            return !typeof(IStructuralEquatable).IsAssignableFrom(type);
        }

        private bool IsPartSafeForFastPath(Type part)
        {
            return (!part.IsStringOrChar() || !(IgnoringCase || IgnoringWhiteSpace || IgnoringLineEndingFormat)) && IsTypeSafeForFastPath(part);
        }

        private static bool IsAffectedByDefaultFloatingPointTolerance(Type type)
        {
            return Numerics.IsBinaryFloatingPoint(type)
                && TestExecutionContext.CurrentContext.DefaultFloatingPointTolerance is { IsUnsetOrDefault: false };
        }

        private static readonly MethodInfo ItemsUniqueMethod =
            typeof(UniqueItemsConstraint).GetMethod(nameof(ItemsUnique), BindingFlags.Static | BindingFlags.NonPublic)!;

        private static readonly MethodInfo ItemsCastMethod =
            typeof(Enumerable).GetMethod(nameof(Enumerable.Cast), BindingFlags.Static | BindingFlags.Public)!;

        private static ICollection<T> ItemsUnique<T>(IEnumerable<T> actual)
            => NonUniqueItemsInternal(actual, EqualityComparer<T>.Default);

        // Special handling for ignore case/white-space/line ending format with strings and chars.
        // Returns null when no such handling applies.
        private ICollection? TryStringsOrCharsUniqueUsingModifiers(Type itemType, IEnumerable items)
        {
            if (!IgnoringCase && !IgnoringWhiteSpace && !IgnoringLineEndingFormat)
                return null;

            if (itemType == typeof(string))
                return (ICollection)StringsUniqueIgnoringCaseOrWhiteSpaceOrLineEndingFormat((IEnumerable<string>)items);
            if (itemType == typeof(char))
                return (ICollection)CharsUniqueUsingModifiers(items.Cast<char>());
            if (itemType == typeof(char?))
                return (ICollection)NullableCharsUniqueUsingModifiers(items.Cast<char?>());

            return null;
        }

        private ICollection<string> StringsUniqueIgnoringCaseOrWhiteSpaceOrLineEndingFormat(IEnumerable<string> actual)
            => NonUniqueItemsInternal(actual, new NUnitStringEqualityComparer(IgnoringCase, IgnoringWhiteSpace, IgnoringLineEndingFormat));

        private ICollection<char> CharsUniqueUsingModifiers(IEnumerable<char> actual)
            => NonUniqueItemsInternal(actual, CreateCharComparer());

        private ICollection<char?> NullableCharsUniqueUsingModifiers(IEnumerable<char?> actual)
            => NonUniqueItemsInternal(actual, new NullableCharEqualityComparer(CreateCharComparer()));

        private CharEqualityComparer CreateCharComparer()
            => new(IgnoringCase, IgnoringWhiteSpace, IgnoringLineEndingFormat);

        private static ICollection<T> NonUniqueItemsInternal<T>(IEnumerable<T> actual, IEqualityComparer<T> comparer)
        {
            var processedItems = new HashSet<T>(comparer);
            var knownNonUniques = new HashSet<T>(comparer);
            var nonUniques = new List<T>();

            foreach (T item in actual)
            {
                // Check if 'item' is a duplicate of a previously-processed item
                if (!processedItems.Add(item))
                {
                    // Check if 'item' has previously been flagged as a duplicate
                    if (knownNonUniques.Add(item))
                    {
                        nonUniques.Add(item);

                        if (nonUniques.Count == MsgUtils.DefaultMaxItems)
                            break;
                    }
                }
            }

            return nonUniques;
        }

        // Return true if NUnitEqualityHandler has special logic for Type
        private static bool IsHandledSpeciallyByNUnit(Type type)
        {
            if (type == typeof(string))
                return false; // even though it's IEnumerable

            return type.IsArray
                || typeof(IEnumerable).IsAssignableFrom(type) // Covers lists, collections, dictionaries as well
                || typeof(System.IO.Stream).IsAssignableFrom(type) // Covers all streams
                || typeof(System.IO.DirectoryInfo).IsAssignableFrom(type); // Unlikely to be derived, but just in case
        }

        private static Type? GetGenericTypeArgument(IEnumerable actual)
        {
            foreach (var type in actual.GetType().GetInterfaces())
            {
                if (type.FullName().StartsWith("System.Collections.Generic.IEnumerable`1", StringComparison.Ordinal))
                {
                    return type.GenericTypeArguments[0];
                }
            }

            return null;
        }

        private sealed class NUnitStringEqualityComparer : IEqualityComparer<string>
        {
            private static readonly Regex WhiteSpace = new(@"\s+", RegexOptions.Compiled);

            private readonly bool _ignoreCase;
            private readonly bool _ignoreWhiteSpace;
            private readonly bool _ignoreLineEndingFormat;

            public NUnitStringEqualityComparer(bool ignoreCase, bool ignoreWhiteSpace, bool ignoreLineEndingFormat)
            {
                _ignoreCase = ignoreCase;
                _ignoreWhiteSpace = ignoreWhiteSpace;
                _ignoreLineEndingFormat = ignoreLineEndingFormat;
            }

            public bool Equals(string? x, string? y)
            {
                return x is not null && y is not null
                    ? StringsComparer.Equals(x, y, _ignoreCase, _ignoreWhiteSpace, _ignoreLineEndingFormat)
                    : ReferenceEquals(x, y);
            }

            public int GetHashCode(string obj)
            {
                if (obj is not string s)
                {
                    return 0;
                }

                if (_ignoreWhiteSpace)
                {
                    s = WhiteSpace.Replace(s, string.Empty);
                }

                IEqualityComparer<string> comparer = (_ignoreCase, _ignoreLineEndingFormat) switch
                {
                    (true, true) => IgnoreLineEndingFormatStringComparer.CurrentCultureIgnoreCase,
                    (true, false) => StringComparer.CurrentCultureIgnoreCase,
                    (false, true) => IgnoreLineEndingFormatStringComparer.Ordinal,
                    (false, false) => StringComparer.Ordinal,
                };
                return comparer.GetHashCode(s);
            }
        }

        internal sealed class UniqueItemsConstraintResult : ConstraintResult
        {
            internal ICollection NonUniqueItems { get; }

            public UniqueItemsConstraintResult(IConstraint constraint, object? actualValue, ICollection nonUniqueItems)
                : base(constraint, actualValue, nonUniqueItems.Count == 0)
            {
                NonUniqueItems = nonUniqueItems;
            }

            public override void WriteAdditionalLinesTo(MessageWriter writer)
            {
                if (Status == ConstraintStatus.Failure)
                {
                    writer.Write("  Not unique items: ");
                    var output = MsgUtils.FormatCollection(NonUniqueItems, 0, MsgUtils.DefaultMaxItems);
                    writer.WriteLine(output);
                }
            }
        }
    }
}
