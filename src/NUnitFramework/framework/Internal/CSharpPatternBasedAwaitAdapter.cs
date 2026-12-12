// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections.Concurrent;

namespace NUnit.Framework.Internal
{
    internal static partial class CSharpPatternBasedAwaitAdapter
    {
        private static readonly ConcurrentDictionary<Type, AwaitShapeInfo?> ShapeInfoByType = new();

        public static AwaitAdapter? TryCreate(object? awaitable)
        {
            if (awaitable is null)
                return null;

            return TryCreate(awaitable, awaitable.GetType());
        }

        public static AwaitAdapter? TryCreate(object awaitable, Type awaitableType)
        {
            return GetShapeInfo(awaitableType)?.CreateAwaitAdapter(awaitable);
        }

        public static AwaitAdapter Create(object awaitable, Type awaitableType)
        {
            return TryCreate(awaitable, awaitableType)
                ?? throw new NotSupportedException($"Cannot await an object of type {awaitableType}.");
        }

        public static bool IsAwaitable(Type awaitableType)
        {
            return GetShapeInfo(awaitableType) is not null;
        }

        public static Type? GetResultType(Type awaitableType)
        {
            return GetShapeInfo(awaitableType)?.ResultType;
        }

        private static AwaitShapeInfo? GetShapeInfo(Type type)
        {
            return ShapeInfoByType.GetOrAdd(type, AwaitShapeInfo.TryCreate);
        }
    }
}
