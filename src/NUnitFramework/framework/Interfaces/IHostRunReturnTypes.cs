// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;

namespace NUnit.Framework.Interfaces
{
    /// <summary>
    /// Implemented by a test host that runs test, setup and teardown methods with some return types itself,
    /// for example a game engine that runs <see cref="System.Collections.IEnumerator"/> methods as coroutines.
    /// Register an implementation with <see cref="Internal.TestHost.ReturnTypes"/>.
    /// </summary>
    public interface IHostRunReturnTypes
    {
        /// <summary>
        /// Returns <see langword="true"/> if the host runs methods with this return type itself.
        /// NUnit then accepts such methods instead of marking them not runnable; its other checks still apply.
        /// </summary>
        /// <remarks>
        /// Not called for void or awaitable return types, which NUnit runs itself, or for tests with an expected result.
        /// Called while tests are being built, possibly from several threads, so it should be fast and thread-safe.
        /// </remarks>
        /// <param name="returnType">The return type of a method that NUnit would otherwise reject.</param>
        bool RunsReturnType(Type returnType);
    }
}
