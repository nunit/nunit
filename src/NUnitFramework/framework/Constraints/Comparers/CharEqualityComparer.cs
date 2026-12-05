// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System.Collections.Generic;
using System.Globalization;

namespace NUnit.Framework.Constraints.Comparers
{
    /// <summary>
    /// <see cref="IEqualityComparer{Char}"/> that can ignore case, white space and line ending format.
    /// </summary>
    internal sealed class CharEqualityComparer : IEqualityComparer<char>
    {
        private readonly bool _ignoreCase;
        private readonly bool _ignoreWhiteSpace;
        private readonly bool _ignoreLineEndingFormat;

        public CharEqualityComparer(bool ignoreCase, bool ignoreWhiteSpace, bool ignoreLineEndingFormat)
        {
            _ignoreCase = ignoreCase;
            _ignoreWhiteSpace = ignoreWhiteSpace;
            _ignoreLineEndingFormat = ignoreLineEndingFormat;
        }

        public bool Equals(char x, char y) => Normalize(x) == Normalize(y);

        public int GetHashCode(char obj) => Normalize(obj).GetHashCode();

        private char Normalize(char c)
        {
            // All white space characters are treated as the same character.
            if (_ignoreWhiteSpace && char.IsWhiteSpace(c))
                return ' ';

            if (_ignoreLineEndingFormat && c == '\r')
                return '\n';

            if (!_ignoreCase)
                return c;

            // Upper then lower also matches letters that have more than one form, such as the Greek sigmas.
            CultureInfo culture = CultureInfo.CurrentCulture;
            return char.ToLower(char.ToUpper(c, culture), culture);
        }
    }
}
