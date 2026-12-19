// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
#if !NETFRAMEWORK
using System.Runtime.CompilerServices;
#endif
using NUnit.Framework.Constraints;
using NUnit.Framework.Internal.Extensions;

namespace NUnit.Framework.Internal
{
    /// <summary>
    /// Helper methods for inspecting a type by reflection.
    ///
    /// Many of these methods take ICustomAttributeProvider as an
    /// argument to avoid duplication, even though certain attributes can
    /// only appear on specific types of members, like MethodInfo or Type.
    ///
    /// In the case where a type is being examined for the presence of
    /// an attribute, interface or named member, the Reflect methods
    /// operate with the full name of the member being sought. This
    /// removes the necessity of the caller having a reference to the
    /// assembly that defines the item being sought and allows the
    /// NUnit core to inspect assemblies that reference an older
    /// version of the NUnit framework.
    /// </summary>
    public static class Reflect
    {
        private static readonly ConcurrentDictionary<Type, Func<IConstraint, object?, ConstraintResult>> InvokeApplyToLookup = [];

        private static readonly ConcurrentDictionary<(Type, Type), Func<IEnumerableConstraint, object, ConstraintResult>> InvokeApplyToCollectionLookup = [];

        internal static readonly BindingFlags AllMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        #region Get Methods of a type

        /// <summary>
        /// Examine a fixture type and return true if it has a method with
        /// a particular attribute.
        /// </summary>
        /// <param name="fixtureType">The type to examine</param>
        /// <param name="attributeType">The attribute Type to look for</param>
        /// <returns>True if found, otherwise false</returns>
        public static bool HasMethodWithAttribute(Type fixtureType, Type attributeType)
        {
            foreach (MethodInfo method in fixtureType.GetMethods(AllMembers | BindingFlags.FlattenHierarchy))
            {
                if (method.IsDefined(attributeType, false))
                    return true;
            }
            return false;
        }

        #endregion

        #region Invoke Constructors

        /// <summary>
        /// Invoke the default constructor on a Type
        /// </summary>
        /// <param name="type">The Type to be constructed</param>
        /// <returns>An instance of the Type</returns>
        public static object Construct(Type type)
        {
            ConstructorInfo? ctor = type.GetConstructor(Array.Empty<Type>());
            if (ctor is null)
                throw new InvalidTestFixtureException(type.FullName + " does not have a default constructor");

            return ctor.Invoke(null);
        }

        /// <summary>
        /// Invoke a constructor on a Type with arguments
        /// </summary>
        /// <param name="type">The Type to be constructed</param>
        /// <param name="arguments">Arguments to the constructor</param>
        /// <returns>An instance of the Type</returns>
        public static object Construct(Type type, object?[]? arguments)
        {
            if (arguments is null)
                return Construct(type);

            Type?[] argTypes = GetTypeArray(arguments);
            ConstructorInfo? ctor = GetConstructors(type, argTypes).FirstOrDefault();
            if (ctor is null)
                throw new InvalidTestFixtureException(type.FullName + " does not have a suitable constructor");
            ParameterInfo[] parameterInfos = ctor.GetParameters();

            if (parameterInfos.Length > 0)
            {
                arguments = PopulateOptionalArgsAndParamsArray(ctor, null, arguments, parameterInfos);
            }

            return ctor.Invoke(arguments);
        }

        internal static object?[] PopulateOptionalArgsAndParamsArray(MethodBase method, Type[]? typeArgs, object?[] arguments, ParameterInfo[] parameterInfos)
        {
            ParameterInfo lastParameter = parameterInfos.Last();
            var hasParamsArray = lastParameter.ParameterIsParamsArray();

            if (arguments.Length < parameterInfos.Length)
            {
                // Add the optional args at the call-side where we haven't passed enough explicitly
                // Also ignore if a cancellation token is implicitly expected
                var endIdx = parameterInfos.Length;
                if (hasParamsArray)
                {
                    endIdx--;
                }
                else if (parameterInfos.LastParameterAcceptsCancellationToken() && !arguments.LastArgumentIsCancellationToken())
                {
                    endIdx--;
                }

                // We can only supply missing optional arguments if the missing arguments are all optional,
                // so check that first before copying the array and adding the missing arguments.
                // Optional parameters cannot be followed by non-optional parameters,
                // so if we find a non-optional parameter, we know we can't supply any of the missing arguments.
                for (var i = arguments.Length; i < endIdx; i++)
                {
                    if (!parameterInfos[i].IsOptional)
                    {
                        return arguments;
                    }
                }

                var newArgs = new object?[endIdx];
                Array.Copy(arguments, newArgs, arguments.Length);

                for (var i = arguments.Length; i < endIdx; i++)
                {
                    if (parameterInfos[i].IsOptional)
                    {
                        newArgs[i] = Type.Missing;
                    }
                }

                arguments = newArgs;
            }

            if (hasParamsArray)
            {
                int paramsOffset = parameterInfos.Length - 1;
                if (arguments.Length == parameterInfos.Length)
                {
                    object? lastArgument = arguments[paramsOffset];
                    if (lastArgument is null)
                    {
                        return arguments;
                    }

                    Type lastArgumentType = lastArgument.GetType();
                    if (lastArgumentType.IsArray)
                    {
                        Type parameterType = parameterInfos[paramsOffset].ParameterType;
                        if (lastArgument.GetType() == parameterType ||
                            parameterType.GetElementType()!.IsGenericParameter)
                        {
                            // Don't convert argument if there was already an array with the correct type we could use.
                            // Or if it is a generic parameter.
                            return arguments;
                        }
                    }
                }

                var elementType = DetermineParamsElementType(method, typeArgs, arguments, parameterInfos.Length, lastParameter.ParameterType.GetElementType()!);
                var paramArray = Array.CreateInstance(elementType, arguments.Length - parameterInfos.Length + 1);

                for (int i = 0; i < paramArray.Length; i++)
                {
                    var arg = arguments[i + paramsOffset];
                    var argType = arg?.GetType();

                    // Only assign if we can convert the value to the element type
                    if (!argType.CanImplicitlyConvertTo(elementType))
                    {
                        var sourceType = argType is null ? "null" : argType.FullName;
                        throw new InvalidCastException($"Cannot convert {sourceType} to '{elementType}'");
                    }

                    // Do we have to the the conversion explicitly?
                    paramArray.SetValue(arg, i);
                }

                arguments = arguments.Take(paramsOffset).Concat([paramArray]).ToArray();
            }

            return arguments;
        }

        private static Type DetermineParamsElementType(MethodBase method, Type[]? typeArgs, object?[] arguments, int argsNeeded, Type elementType)
        {
            if (elementType.ContainsGenericParameters)
            {
                // Is the type specified?
                if (typeArgs is not null)
                {
                    Type[] genericParameters = method.GetGenericArguments();
                    for (int i = 0; i < genericParameters.Length; i++)
                    {
                        if (genericParameters[i] == elementType)
                        {
                            elementType = typeArgs[i];
                            break;
                        }
                    }
                }
                else
                {
                    // Try to infer the type from the provided arguments
                    elementType = DetermineBestElementType(arguments, argsNeeded - 1);
                }
            }

            return elementType;
        }

        private static Type DetermineBestElementType(object?[] arguments, int index)
        {
            if (arguments.Length <= index)
                return typeof(object);
            Type bestType = arguments[index]?.GetType() ?? typeof(object);

            for (int i = index + 1; i < arguments.Length; i++)
            {
                Type currentType = arguments[i]?.GetType() ?? typeof(object);
                if (!TypeHelper.TryGetBestCommonType(bestType, currentType, out bestType))
                {
                    throw new InvalidOperationException("Cannot determine a common type for params array");
                }
            }

            return bestType;
        }

        /// <summary>
        /// Returns an array of types from an array of objects.
        /// Differs from <see cref="M:System.Type.GetTypeArray(System.Object[])"/> by returning <see langword="null"/>
        /// for null elements rather than throwing <see cref="ArgumentNullException"/>.
        /// </summary>
        internal static Type?[] GetTypeArray(object?[] objects)
        {
            Type?[] types = new Type?[objects.Length];
            int index = 0;
            foreach (object? o in objects)
            {
                types[index++] = o?.GetType();
            }
            return types;
        }

        /// <summary>
        /// Gets the constructors to which the specified argument types can be coerced.
        /// </summary>
        internal static IEnumerable<ConstructorInfo> GetConstructors(Type type, Type?[] matchingTypes)
        {
            return type
                .GetConstructors()
                .Where(c => c.GetParameters().ParametersMatch(matchingTypes));
        }

        /// <summary>
        /// Determines if the given types can be coerced to match the given parameters.
        /// </summary>
        internal static bool ParametersMatch(this ParameterInfo[] pinfos, Type?[] ptypes)
        {
            bool hasParamsArgument = pinfos.Length > 0 && pinfos[pinfos.Length - 1].ParameterIsParamsArray();
            var requiredParamsCount = pinfos.Count(o => !o.IsOptional);

            if (hasParamsArgument)
            {
                requiredParamsCount--;
            }

            if (ptypes.Length < requiredParamsCount || (!hasParamsArgument && ptypes.Length > pinfos.Length))
                return false;

            for (int i = 0; i < pinfos.Length; i++)
            {
                if (hasParamsArgument && i == pinfos.Length - 1)
                {
                    var elementType = pinfos[i].ParameterType.GetElementType();
                    if (elementType is not null)
                    {
                        bool allParamArgsMatched = true;
                        for (int j = i; j < ptypes.Length && allParamArgsMatched; j++)
                        {
                            if (!ptypes[j].CanImplicitlyConvertTo(elementType))
                            {
                                allParamArgsMatched = false;
                                break;
                            }
                        }
                        if (allParamArgsMatched)
                        {
                            continue;
                        }
                    }
                }

                if (ptypes.Length > i && !ptypes[i].CanImplicitlyConvertTo(pinfos[i].ParameterType))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Implicit numeric conversions
        /// https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/numeric-conversions#implicit-numeric-conversions
        /// </summary>
        private static readonly Dictionary<Type, HashSet<Type>> BuiltInNumericalConversions = new()
        {
            [typeof(sbyte)] = [typeof(short), typeof(int), typeof(long), typeof(float), typeof(double), typeof(decimal), typeof(nint)],
            [typeof(byte)] = [typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(nint), typeof(nuint)],
            [typeof(short)] = [typeof(int), typeof(long), typeof(float), typeof(double), typeof(decimal), typeof(nint)],
            [typeof(ushort)] = [typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(nint), typeof(nuint)],
            [typeof(int)] = [typeof(long), typeof(float), typeof(double), typeof(decimal), typeof(nint)],
            [typeof(uint)] = [typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal), typeof(nuint)],
            [typeof(nint)] = [typeof(long), typeof(float), typeof(double), typeof(decimal)],
            [typeof(nuint)] = [typeof(ulong), typeof(float), typeof(double), typeof(decimal)],
            [typeof(long)] = [typeof(float), typeof(double), typeof(decimal)],
            [typeof(ulong)] = [typeof(float), typeof(double), typeof(decimal)],
            [typeof(float)] = [typeof(double)],
        };

        /// <summary>
        /// Implicit numeric conversions for conversion from int literal
        /// https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/numeric-conversions#implicit-numeric-conversions
        /// </summary>
        private static readonly HashSet<Type> ImplicitConversionFromIntLiteral =
            [typeof(sbyte), typeof(byte), typeof(short), typeof(ushort), typeof(uint), typeof(ulong), typeof(nuint)];

        /// <summary>
        /// The compiler allows implicit assigning an integer literal to a smaller type,
        /// but it doesn't allow assigning a variable of type integer to a smaller type without an explicit cast.
        /// </summary>
        internal static bool HasImplicitConversionFromIntLiteral(Type fromType, Type toType)
        {
            return fromType == typeof(int) && ImplicitConversionFromIntLiteral.Contains(toType);
        }

        /// <summary>
        /// Conversion allowed by NUnit
        /// </summary>
        private static readonly Dictionary<Type, HashSet<Type>> NUnitConversions = new()
        {
            [typeof(int)] = [typeof(sbyte), typeof(byte), typeof(short), typeof(long), typeof(double), typeof(decimal), typeof(uint), typeof(ushort), typeof(ulong), typeof(nuint)],
            [typeof(string)] = [typeof(decimal), typeof(DateTime)],
            [typeof(double)] = [typeof(decimal)],
        };

        internal static bool HasNUnitConversion(Type fromType, Type toType)
        {
            return NUnitConversions.TryGetValue(fromType, out var convertibleTypes) && convertibleTypes.Contains(toType);
        }

        /// <summary>
        /// Determines whether the current type can be implicitly converted to the specified type.
        /// </summary>
        internal static bool CanImplicitlyConvertTo(this Type? from, Type to)
        {
            if (to.IsAssignableFrom(from))
                return true;

            // Look for the marker that indicates from was null
            if (from is null)
            {
                // Look for the marker that indicates from was null
                return to.IsClass || to.FullName().StartsWith("System.Nullable", StringComparison.Ordinal);
            }

            // Allow assigning instances of T to Nullable<T>
            to = Nullable.GetUnderlyingType(to) ?? to;

            if (BuiltInNumericalConversions.TryGetValue(from, out var types) && types.Contains(to))
                return true;

            if (UnionHelper.TryGetUnionMemberTypes(to, out var memberTypes) && memberTypes.Any(t => from.CanImplicitlyConvertTo(t)))
                return true;

            return from
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Any(m => m.ReturnType == to && m.Name == "op_Implicit");
        }

        #endregion

        #region Invoke Methods

        /// <summary>
        /// Invoke a parameterless method returning void on an object.
        /// </summary>
        /// <param name="method">A MethodInfo for the method to be invoked</param>
        /// <param name="fixture">The object on which to invoke the method</param>
        public static object? InvokeMethod(MethodInfo method, object? fixture)
        {
            return InvokeMethod(method, fixture, null);
        }

        /// <summary>
        /// Invoke a method, converting any TargetInvocationException to an NUnitException.
        /// </summary>
        /// <param name="method">A MethodInfo for the method to be invoked</param>
        /// <param name="fixture">The object on which to invoke the method</param>
        /// <param name="args">The argument list for the method</param>
        /// <returns>The return value from the invoked method</returns>
#if NETFRAMEWORK
        [System.Runtime.ExceptionServices.HandleProcessCorruptedStateExceptions] //put here to handle C++ exceptions.
#endif
        public static object? InvokeMethod(MethodInfo method, object? fixture, params object?[]? args)
        {
            try
            {
                return method.Invoke(fixture, args);
            }
            catch (TargetInvocationException e)
            {
                // The TargetInvocationException comes from method.Invoke above, so exactly one level is ours to remove.
                throw new NUnitException("Rethrown", e.InnerException ?? e);
            }
            catch (Exception e)
#if THREAD_ABORT
                // If ThreadAbortException is caught, it must be rethrown or else Mono 5.18.1
                // will not rethrow at the end of the catch block. Instead, it will resurrect
                // the ThreadAbortException at the end of the next unrelated catch block that
                // executes on the same thread after handling an unrelated exception.
                // The end result is that an unrelated test will error with the message "Test
                // cancelled by user."

                // This is just cleaner than catching and rethrowing:
                when (e is not System.Threading.ThreadAbortException)
#endif
            {
                throw new NUnitException("Rethrown", e);
            }
        }

        /// <summary>
        /// Invokes <see cref="IConstraint.ApplyTo{TActual}(TActual)"/> using the given <paramref name="constraint"/> as the instance
        /// with <paramref name="actualType"/> as its generic type argument.
        /// </summary>
        /// <param name="constraint">The <see cref="IConstraint"/>.</param>
        /// <param name="actualType">The generic type argument to pass to <see cref="IConstraint.ApplyTo{TActual}(TActual)"/>.</param>
        /// <param name="actual">The actual value.</param>
        /// <returns>A <see cref="ConstraintResult"/>.</returns>
        public static ConstraintResult InvokeApplyTo(IConstraint constraint, Type actualType, object? actual)
        {
            ArgumentNullException.ThrowIfNull(constraint);

            Guard.ArgumentValid(actual is null
                ? IsAssignableFromNull(actualType)
                : actualType.IsAssignableFrom(actual.GetType()),
                "The actual value must be assignable to the provided actual type.",
                nameof(actual));

            static ConstraintResult DelegateTemplate<T>(IConstraint constraint, object? actual)
                => constraint.ApplyTo((T?)actual);

            static Func<IConstraint, object?, ConstraintResult> BuildDelegate(Type type)
                => ((Delegate)DelegateTemplate<object>).Method
                .GetGenericMethodDefinition()
                .MakeGenericMethod(type)
                .CreateDelegate<Func<IConstraint, object?, ConstraintResult>>();

            return InvokeApplyToLookup.GetOrAdd(actualType, BuildDelegate).Invoke(constraint, actual);
        }

        /// <summary>
        /// Invokes <see cref="IEnumerableConstraint.ApplyToEnumerable{TActual, TItem}(TActual, IEnumerable{TItem})"/>
        /// using the given <paramref name="constraint"/> as the instance with <paramref name="actual"/>.GetType() and
        /// <paramref name="itemType"/> as its generic type arguments.
        /// </summary>
        /// <param name="constraint">The <see cref="IConstraint"/>.</param>
        /// <param name="itemType">The item type argument to pass to <see cref="IEnumerableConstraint.ApplyToEnumerable{TActual, TItem}(TActual, IEnumerable{TItem})"/>.</param>
        /// <param name="actual">The actual value.</param>
        /// <returns>A <see cref="ConstraintResult"/>.</returns>
        public static ConstraintResult InvokeApplyToEnumerable(IEnumerableConstraint constraint, object actual, Type itemType)
        {
            ArgumentNullException.ThrowIfNull(constraint);
            ArgumentNullException.ThrowIfNull(actual);

            Type actualType = actual.GetType();

            Guard.ArgumentValid(typeof(IEnumerable<>).MakeGenericType(itemType).IsAssignableFrom(actualType),
                "The collection must be assignable to an `IEnumerable<T>` where T is the provided item type.",
                nameof(actual));

            if (!CanMakeGenericCodeFor(actualType) || !CanMakeGenericCodeFor(itemType))
                return constraint.ApplyToEnumerable(actual, ((IEnumerable)actual).Cast<object>());

            static ConstraintResult DelegateTemplate<TActual, TItem>(IEnumerableConstraint constraint, object actual)
                => constraint.ApplyToEnumerable((TActual)actual, (IEnumerable<TItem>)actual);

            static Func<IEnumerableConstraint, object, ConstraintResult> BuildDelegate((Type ActualType, Type ItemType) pair)
                => ((Delegate)DelegateTemplate<object, object>).Method
                .GetGenericMethodDefinition()
                .MakeGenericMethod(pair.ActualType, pair.ItemType)
                .CreateDelegate<Func<IEnumerableConstraint, object, ConstraintResult>>();

            return InvokeApplyToCollectionLookup.GetOrAdd((actualType, itemType), BuildDelegate).Invoke(constraint, actual);
        }

        /// <summary>
        /// Returns whether generic code with <paramref name="type"/> as a type argument can be created at runtime,
        /// for instance with <see cref="MethodInfo.MakeGenericMethod(Type[])"/>.
        /// </summary>
        /// <remarks>
        /// NativeAOT can't generate code at runtime. Reference types share one copy of the code, but each value type
        /// needs its own, which only exists if the compiler happened to create it ahead of time.
        /// </remarks>
        internal static bool CanMakeGenericCodeFor(Type type)
        {
#if NETFRAMEWORK
            return true;
#else
            return RuntimeFeature.IsDynamicCodeSupported || !type.IsValueType;
#endif
        }

        #endregion

        /// <summary>
        /// <para>
        /// Selects the ultimate shadowing property just like <c>dynamic</c> would,
        /// rather than throwing <see cref="AmbiguousMatchException"/>
        /// for properties that shadow properties of a different property type
        /// which is what <see cref="Type.GetProperty(string, BindingFlags)"/> does.
        /// </para>
        /// <para>
        /// If you request both public and nonpublic properties, every public property is preferred
        /// over every nonpublic property. It would violate the principle of least surprise for a
        /// derived class’s implementation detail to be chosen over the public API for a type.
        /// </para>
        /// </summary>
        /// <param name="type">See <see cref="Type.GetProperty(string, BindingFlags)"/>.</param>
        /// <param name="name">See <see cref="Type.GetProperty(string, BindingFlags)"/>.</param>
        /// <param name="bindingFlags">See <see cref="Type.GetProperty(string, BindingFlags)"/>.</param>
        public static PropertyInfo? GetUltimateShadowingProperty(Type type, string name, BindingFlags bindingFlags)
        {
            ArgumentNullException.ThrowIfNull(type);
            ArgumentNullException.ThrowIfNull(name);

            if ((bindingFlags & BindingFlags.DeclaredOnly) != 0)
            {
                // If you're asking us to search a hierarchy but only want properties declared in the given type,
                // you're in the wrong place but okay:
                return type.GetProperty(name, bindingFlags);
            }

            if ((bindingFlags & (BindingFlags.Public | BindingFlags.NonPublic)) == (BindingFlags.Public | BindingFlags.NonPublic))
            {
                // If we're searching for both public and nonpublic properties, search for only public first
                // because chances are if there is a public property, it would be very surprising to detect the private shadowing property.

                for (var publicSearchType = type; publicSearchType is not null; publicSearchType = publicSearchType.BaseType)
                {
                    var property = publicSearchType.GetProperty(name, (bindingFlags | BindingFlags.DeclaredOnly) & ~BindingFlags.NonPublic);
                    if (property is not null)
                        return property;
                }

                // There is no public property, so may as well not ask to include them during the second search.
                bindingFlags &= ~BindingFlags.Public;
            }

            for (var searchType = type; searchType is not null; searchType = searchType.BaseType)
            {
                var property = searchType.GetProperty(name, bindingFlags | BindingFlags.DeclaredOnly);
                if (property is not null)
                    return property;
            }

            return null;
        }

        internal static bool IsAssignableFromNull(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);
            return !type.IsValueType || IsNullable(type);
        }

        internal static bool IsNullable(Type type)
        {
            // Compare with https://github.com/dotnet/coreclr/blob/bb01fb0d954c957a36f3f8c7aad19657afc2ceda/src/mscorlib/src/System/Nullable.cs#L152-L157
            return type.IsGenericType
                && !type.IsGenericTypeDefinition
                && ReferenceEquals(type.GetGenericTypeDefinition(), typeof(Nullable<>));
        }

        internal static IEnumerable<Type> TypeAndBaseTypes(this Type? type)
        {
            for (; type is not null; type = type.BaseType)
            {
                yield return type;
            }
        }

        /// <summary>
        /// Same as <c>GetMethod(<paramref name="name"/>, <see cref="BindingFlags.Public"/> |
        /// <see cref="BindingFlags.Instance"/>, <see langword="null"/>, <paramref name="parameterTypes"/>,
        /// <see langword="null"/>)</c> except that it also chooses only non-generic methods.
        /// Useful for avoiding the <see cref="AmbiguousMatchException"/> you can have with <c>GetMethod</c>.
        /// </summary>
        internal static MethodInfo? GetNonGenericPublicInstanceMethod(this Type type, string name, Type[] parameterTypes)
        {
            foreach (var currentType in type.TypeAndBaseTypes())
            {
                var method = currentType
                   .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                   .SingleOrDefault(candidate =>
                   {
                       if (candidate.Name != name || candidate.IsGenericMethod)
                            return false;

                       var parameters = candidate.GetParameters();
                       if (parameters.Length != parameterTypes.Length)
                            return false;

                       for (var i = 0; i < parameterTypes.Length; i++)
                       {
                           if (parameters[i].ParameterType != parameterTypes[i])
                               return false;
                       }

                       return true;
                   });

                if (method is not null)
                    return method;
            }

            return null;
        }

        internal static PropertyInfo? GetPublicInstanceProperty(this Type type, string name, Type[] indexParameterTypes)
        {
            for (var currentType = type; currentType is not null; currentType = currentType.BaseType)
            {
                var property = currentType
                     .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                     .SingleOrDefault(candidate =>
                     {
                         if (candidate.Name != name)
                             return false;

                         var indexParameters = candidate.GetIndexParameters();
                         if (indexParameters.Length != indexParameterTypes.Length)
                            return false;

                         for (var i = 0; i < indexParameterTypes.Length; i++)
                         {
                             if (indexParameters[i].ParameterType != indexParameterTypes[i])
                                return false;
                         }

                         return true;
                     });

                if (property is not null)
                    return property;
            }

            return null;
        }

        internal static object? InvokeWithTransparentExceptions(this MethodBase methodBase, object? instance)
        {
            // If we ever target .NET Core 2.1, we can keep from mucking with the exception stack trace
            // using BindingFlags.DoNotWrapExceptions rather than try…catch.

            try
            {
                return methodBase.Invoke(instance, null);
            }
            catch (TargetInvocationException ex)
            {
                ExceptionHelper.Rethrow(ex.InnerException!);

                // If this line is reached, ExceptionHelper.Rethrow is very broken.
                throw new InvalidOperationException("ExceptionHelper.Rethrow failed to throw an exception.");
            }
        }

        internal static object? DynamicInvokeWithTransparentExceptions(this Delegate @delegate)
        {
            try
            {
                return @delegate.DynamicInvoke();
            }
            catch (TargetInvocationException ex)
            {
                ExceptionHelper.Rethrow(ex.InnerException!);

                // If this line is reached, ExceptionHelper.Rethrow is very broken.
                throw new InvalidOperationException("ExceptionHelper.Rethrow failed to throw an exception.");
            }
        }

        internal static bool IsFSharpOption(this Type type, [NotNullWhen(true)] out Type? someType)
        {
            ArgumentNullException.ThrowIfNull(type);

            if (type.IsGenericType
                && type.GetGenericTypeDefinition().FullName == "Microsoft.FSharp.Core.FSharpOption`1")
            {
                someType = type.GetGenericArguments()[0];
                return true;
            }

            someType = null;
            return false;
        }

        internal static bool IsVoidOrUnit(Type type)
        {
            ArgumentNullException.ThrowIfNull(type);

            return type == typeof(void) || type.FullName == "Microsoft.FSharp.Core.Unit";
        }

        /// <summary>
        /// Returns the get accessor for the indexer.
        /// </summary>
        /// <param name="type">Type to reflect on for the indexer.</param>
        /// <param name="indexerTypes">List of indexer types that matches the indexer type order.</param>
        /// <returns>The Get accessor</returns>
        public static MethodInfo? GetDefaultIndexer(Type type, Type[] indexerTypes)
        {
            const BindingFlags bindingFlags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

            var indexerName = GetIndexerName(type);
            var indexer = type.GetProperty(indexerName, bindingFlags, null, null, indexerTypes, null);

            return indexer?.GetGetMethod(true);
        }

        private static string GetIndexerName(Type type)
        {
            const string defaultFrameworkIndexerName = "Item";
            var defaultMemberAttribute = type.GetAttributes<DefaultMemberAttribute>(true).FirstOrDefault();

            return defaultMemberAttribute?.MemberName ?? defaultFrameworkIndexerName;
        }

        /// <summary>
        /// Searches for the specified members, using the specified binding constraints.
        /// </summary>
        /// <remarks>
        /// Similar to <see cref="Type.GetMember(string, BindingFlags)"/> but also finds private static members from the base class.
        /// </remarks>
        /// <param name="type">The type to find the members from.</param>
        /// <param name="name">The string containing the name of the members to get.</param>
        /// <param name="flags">A bitwise combination of the enumeration values that specify how the search is conducted.</param>
        /// <returns></returns>
        public static MemberInfo[] GetMemberIncludingFromBase(this Type type, string name, BindingFlags flags)
        {
            Type? currentType = type;
            MemberInfo[] members;
            do
            {
                members = currentType.GetMember(name, flags);
            }
            while (members.Length == 0 &&
#pragma warning disable CSIsNull002 // Use `is not null` for non-null checks
                  // https://github.com/dotnet/roslyn/issues/59152
                  (currentType = currentType.BaseType) != null);
#pragma warning restore CSIsNull002 // Use `is not null` for non-null checks
            return members;
        }
    }
}
