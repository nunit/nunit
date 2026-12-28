// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections;
#if !NETFRAMEWORK
using System.Diagnostics.CodeAnalysis;
#endif
using System.Reflection;

namespace NUnit.Framework.Constraints
{
    /// <summary>
    /// NUnitComparer encapsulates NUnit's default behavior
    /// in comparing two objects.
    /// </summary>
    public sealed class NUnitComparer : IComparer
    {
        /// <summary>
        /// Returns the default NUnitComparer.
        /// </summary>
        public static NUnitComparer Default => new();

        /// <summary>
        /// Compares two objects
        /// </summary>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <returns></returns>
        public int Compare(object? x, object? y)
        {
            if (x is null)
                return y is null ? 0 : -1;
            else if (y is null)
                return +1;

            if (Numerics.IsNumericType(x) && Numerics.IsNumericType(y))
                return Numerics.Compare(x, y);

            Type xType = x.GetType();
            Type yType = y.GetType();

            // If we use BindingFlags.ExactBinding it will prevent us finding CompareTo(object)
            // It however also prevents finding CompareTo(TBase) when called with TDerived
            // Nor will it find CompareTo(int) when called with a short.
            // We fallback to explicitly exclude CompareTo(object)
            static bool IsIComparable(MethodInfo method) => method.GetParameters()[0].ParameterType == typeof(object);

            MethodInfo? method = xType.GetMethod("CompareTo", new[] { yType });
            if (method is not null && !IsIComparable(method))
                return (int)method.Invoke(x, new[] { y })!;

            method = yType.GetMethod("CompareTo", new[] { xType });
            if (method is not null && !IsIComparable(method))
                return -(int)method.Invoke(y, new[] { x })!;

            method = FindGenericCompareTo(xType, yType);
            if (method is not null)
                return (int)method.Invoke(x, new[] { y })!;

            method = FindGenericCompareTo(yType, xType);
            if (method is not null)
                return -(int)method.Invoke(y, new[] { x })!;

            if (x is IComparable xComparable)
                return xComparable.CompareTo(y);

            if (y is IComparable yComparable)
                return -yComparable.CompareTo(x);

            throw new ArgumentException("Neither value implements IComparable or IComparable<T>");
        }

        /// <summary>
        /// Finds <see cref="IComparable{T}.CompareTo"/> on <paramref name="type"/> for the most derived
        /// <c>T</c> that <paramref name="argumentType"/> can be passed as, or null if there's no single most derived <c>T</c>.
        /// </summary>
        /// <remarks>
        /// <see cref="Type.GetMethod(string, Type[])"/> does not find explicit interface implementations,
        /// and returns null under NativeAOT when the type's method metadata is not kept.
        /// Calling the interface method dispatches to the type's implementation in both cases.
        /// </remarks>
#if !NETFRAMEWORK
        [DynamicDependency(nameof(IComparable<>.CompareTo), typeof(IComparable<>))]
#endif
        private static MethodInfo? FindGenericCompareTo(Type type, Type argumentType)
        {
            static bool IsIComparableOfT(Type t, object? _) => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IComparable<>);

            Type[] comparables = type.FindInterfaces(IsIComparableOfT, null);
            Type? best = null;
            foreach (Type comparable in comparables)
            {
                Type argument = comparable.GetGenericArguments()[0];
                if (argument.IsAssignableFrom(argumentType) && (best is null || best.GetGenericArguments()[0].IsAssignableFrom(argument)))
                    best = comparable;
            }

            if (best is null)
                return null;

            Type bestArgument = best.GetGenericArguments()[0];
            foreach (Type comparable in comparables)
            {
                Type argument = comparable.GetGenericArguments()[0];
                if (argument.IsAssignableFrom(argumentType) && !argument.IsAssignableFrom(bestArgument))
                    return null;
            }

            return best.GetMethod(nameof(IComparable<>.CompareTo));
        }
    }
}
