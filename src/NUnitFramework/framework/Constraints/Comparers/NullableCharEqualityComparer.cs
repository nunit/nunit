// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System.Collections.Generic;

namespace NUnit.Framework.Constraints.Comparers
{
    /// <summary>
    /// <see cref="IEqualityComparer{T}"/> for nullable <see cref="char"/>s.
    /// </summary>
    internal sealed class NullableCharEqualityComparer : IEqualityComparer<char?>
    {
        private readonly CharEqualityComparer _comparer;

        public NullableCharEqualityComparer(CharEqualityComparer comparer)
        {
            _comparer = comparer;
        }

        public bool Equals(char? x, char? y)
        {
            return x.HasValue && y.HasValue
                ? _comparer.Equals(x.Value, y.Value)
                : x.HasValue == y.HasValue;
        }

        public int GetHashCode(char? obj) => obj.HasValue ? _comparer.GetHashCode(obj.Value) : 0;
    }
}
