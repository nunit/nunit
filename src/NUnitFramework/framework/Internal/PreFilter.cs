// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework.Interfaces;

namespace NUnit.Framework.Internal
{
    /// <summary>
    /// Implements a simplified filter for use in deciding which
    /// Types and Methods should be used to generate tests. It is constructed with a
    /// list of strings, each of which may be the full name of a namespace, a fixture or a method.
    /// </summary>
    internal class PreFilter : IPreFilter
    {
        private static readonly char[] ARG_START = new char[] { '(', '<' };

        /// <summary>
        /// The names to select, without arguments.
        /// </summary>
        private readonly HashSet<string> _names = new();

        /// <summary>
        /// The same names read as methods: the method names by the full name of their class.
        /// </summary>
        private readonly Dictionary<string, HashSet<string>> _methodsByClass = new();

        /// <summary>
        /// The keys of <see cref="_methodsByClass"/> and all namespaces that contain them.
        /// </summary>
        private readonly HashSet<string> _namespaces = new();

        /// <summary>
        /// Return a new PreFilter, without elements, which is considered
        /// empty and always matches.
        /// </summary>
        public static PreFilter Empty => new();

        /// <summary>
        /// Return true if the filter is empty, in which case it
        /// always succeeds. Technically, this is just a filter and
        /// you can add elements but it's best to use Empty when
        /// you need an empty filter and new when you plan to add.
        /// </summary>
        public bool IsEmpty => _names.Count == 0;

        /// <summary>
        /// Add a new filter element to the filter
        /// </summary>
        /// <param name="filterText">The full name of a namespace, a fixture or a method. Arguments are ignored.</param>
        public void Add(string filterText)
        {
            int argStart = filterText.IndexOfAny(ARG_START);
            string name = argStart > 0
                ? filterText.Substring(0, argStart)
                : filterText;

            if (!_names.Add(name))
                return;

            int lastDot = name.LastIndexOf('.');
            if (lastDot <= 0)
                return;

            string className = name.Substring(0, lastDot);
            if (!_methodsByClass.TryGetValue(className, out HashSet<string>? methods))
            {
                methods = new HashSet<string>();
                _methodsByClass.Add(className, methods);

                for (string? ns = className; ns is not null && _namespaces.Add(ns);)
                    ns = GetParentName(ns);
            }

            methods.Add(name.Substring(lastDot + 1));
        }

        /// <summary>
        /// Use the filter on a Type, returning true if the type matches the filter
        /// and should therefore be included in the discovery process.
        /// </summary>
        public bool IsMatch(Type type)
        {
            if (IsEmpty)
                return true;

            string typeName = TypeFullNameWithoutGenericArgs(type);

            return _methodsByClass.ContainsKey(typeName) ||
                   IsSelected(typeName) ||
                   MatchSetUpFixture(type);
        }

        /// <summary>
        /// Use the filter on a method of a Type, returning true if the method matches the filter
        /// and should therefore be included in the discovery process.
        /// </summary>
        public bool IsMatch(Type type, MethodInfo method)
        {
            // We succeed if there are no method filters for this fixture
            string? typeName = type.FullName;
            if (typeName is null || !_methodsByClass.TryGetValue(typeName, out HashSet<string>? methods))
                return true;

            return methods.Contains(method.Name) || IsSelected(typeName);
        }

        /// <summary>
        /// Return true if the type itself or a namespace that contains it is one of the names to select.
        /// </summary>
        private bool IsSelected(string typeName)
        {
            for (string? name = typeName; name is not null; name = GetParentName(name))
            {
                if (_names.Contains(name))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// A SetUpFixture is needed by the selected tests in and below its namespace.
        /// </summary>
        private bool MatchSetUpFixture(Type type)
        {
            // checking length instead of for example LINQ .Any(), which would need to box array into IEnumerable
            return (string.IsNullOrEmpty(type.Namespace) || _namespaces.Contains(type.Namespace)) &&
                   type.GetCustomAttributes(typeof(SetUpFixtureAttribute), true).Length > 0;
        }

        private static string? GetParentName(string name)
        {
            int lastDot = name.LastIndexOf('.');
            return lastDot > 0 ? name.Substring(0, lastDot) : null;
        }

        private static string TypeFullNameWithoutGenericArgs(Type type)
        {
            string fullName = type.FullName ?? string.Empty;
            int genericMarker = fullName.IndexOf('`');
            return genericMarker > 0
                ? fullName.Substring(0, genericMarker)
                : fullName;
        }
    }
}
