// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using NUnit.Framework.Interfaces;

namespace NUnit.Framework.Internal
{
    /// <summary>
    /// Extension point for a test host that builds tests with NUnit but runs some of them itself.
    /// </summary>
    public static class TestHost
    {
        /// <summary>
        /// Return types the host runs itself, or <see langword="null"/> (the default) if there is no such host.
        /// Set it before tests are loaded. NUnit consults it only for a test, setup or teardown method it
        /// would otherwise mark not runnable because of the return type.
        /// </summary>
        /// <remarks>
        /// NUnit accepts these methods but does not run them any differently, so the host must run them itself.
        /// If NUnit's own runner runs such a test (without an expected result), setup or teardown method,
        /// it calls the method and ignores the returned value. For an iterator method this means the body
        /// never runs and the test passes, so the host must make sure NUnit's runner doesn't run these methods.
        /// There is one value per process, owned by the test host; to combine several,
        /// register one implementation that asks each of them.
        /// </remarks>
        public static IHostRunReturnTypes? ReturnTypes { get; set; }

        internal static bool RunsReturnType(Type returnType) => ReturnTypes?.RunsReturnType(returnType) == true;
    }
}
