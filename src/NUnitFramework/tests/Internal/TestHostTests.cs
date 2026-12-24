// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.TestData.HostRunReturnTypeFixture;

namespace NUnit.Framework.Tests.Internal
{
    [TestFixture]
    [NonParallelizable] // TestHost.ReturnTypes is process-wide
    public class TestHostTests
    {
        private sealed class CoroutineHost : IHostRunReturnTypes
        {
            public ConcurrentBag<Type> Asked { get; } = new();

            public bool RunsReturnType(Type returnType)
            {
                Asked.Add(returnType);
                return returnType == typeof(HostCoroutine);
            }
        }

        private IHostRunReturnTypes? _previous;

        [SetUp]
        public void SaveHost() => _previous = TestHost.ReturnTypes;

        [TearDown]
        public void RestoreHost() => TestHost.ReturnTypes = _previous;

        private static ITest Build()
        {
            var options = new Dictionary<string, object>
            {
                [FrameworkPackageSettings.LOAD] = new List<string> { typeof(CoroutineTests).Namespace! },
            };
            return new DefaultTestAssemblyBuilder().Build(Assembly.Load("nunit.testdata"), options);
        }

        private static IEnumerable<ITest> All(ITest test) => new[] { test }.Concat(test.Tests.SelectMany(All));

        private static IEnumerable<ITestResult> All(ITestResult result) => new[] { result }.Concat(result.Children.SelectMany(All));

        private static RunState RunStateOf(ITest root, string fullNameSuffix) => Find(All(root), t => t.FullName, fullNameSuffix).RunState;

        private static T Find<T>(IEnumerable<T> items, Func<T, string> fullName, string fullNameSuffix)
        {
            var matches = items.Where(t => fullName(t).EndsWith(fullNameSuffix, StringComparison.Ordinal)).ToList();
            Assert.That(matches, Has.Count.EqualTo(1), $"Tests whose full name ends with '{fullNameSuffix}'");
            return matches[0];
        }

        [Test]
        public void WithoutHost_MethodsReturningTheTypeAreNotRunnable()
        {
            TestHost.ReturnTypes = null;

            var root = Build();

            Assert.Multiple(() =>
            {
                Assert.That(RunStateOf(root, "CoroutineTests.PlainTest"), Is.EqualTo(RunState.NotRunnable));
                Assert.That(RunStateOf(root, "CoroutineTests.ParameterizedTest(1)"), Is.EqualTo(RunState.NotRunnable));
                Assert.That(RunStateOf(root, "CoroutineTests.SourceTest(1)"), Is.EqualTo(RunState.NotRunnable));
                Assert.That(RunStateOf(root, "CoroutineTests.CombinatorialTest(2)"), Is.EqualTo(RunState.NotRunnable));
                Assert.That(RunStateOf(root, "CoroutineTests.TheoryTest(3)"), Is.EqualTo(RunState.NotRunnable));
                Assert.That(RunStateOf(root, ".CoroutineSetUpFixture"), Is.EqualTo(RunState.NotRunnable));
                Assert.That(RunStateOf(root, ".CoroutineNamespaceSetUp"), Is.EqualTo(RunState.NotRunnable));
                Assert.That(RunStateOf(root, "CoroutineTests.VoidTest"), Is.EqualTo(RunState.Runnable));
                Assert.That(RunStateOf(root, "CoroutineTests.TaskTest"), Is.EqualTo(RunState.Runnable));
            });
        }

        [Test]
        public void WithHost_MethodsReturningTheTypeAreAccepted()
        {
            TestHost.ReturnTypes = new CoroutineHost();

            var root = Build();

            Assert.Multiple(() =>
            {
                Assert.That(RunStateOf(root, "CoroutineTests.PlainTest"), Is.EqualTo(RunState.Runnable));
                Assert.That(RunStateOf(root, "CoroutineTests.ParameterizedTest(1)"), Is.EqualTo(RunState.Runnable));
                Assert.That(RunStateOf(root, "CoroutineTests.ParameterizedTest(2)"), Is.EqualTo(RunState.Runnable));
                Assert.That(RunStateOf(root, "CoroutineTests.SourceTest(1)"), Is.EqualTo(RunState.Runnable));
                Assert.That(RunStateOf(root, "CoroutineTests.CombinatorialTest(2)"), Is.EqualTo(RunState.Runnable));
                Assert.That(RunStateOf(root, "CoroutineTests.TheoryTest(3)"), Is.EqualTo(RunState.Runnable));
                Assert.That(RunStateOf(root, "CoroutineTests.IgnoredTest"), Is.EqualTo(RunState.Ignored));
                Assert.That(RunStateOf(root, ".CoroutineSetUpFixture"), Is.EqualTo(RunState.Runnable));
                Assert.That(RunStateOf(root, ".CoroutineNamespaceSetUp"), Is.EqualTo(RunState.Runnable));
            });
        }

        [Test]
        public void WithHost_OtherReturnTypesAndChecksStillApply()
        {
            TestHost.ReturnTypes = new CoroutineHost();

            var root = Build();
            var tooManyArguments = Find(All(root), t => t.FullName, "CoroutineTests.TooManyArguments(1,2)");

            Assert.Multiple(() =>
            {
                Assert.That(RunStateOf(root, "CoroutineTests.ReturnsInt"), Is.EqualTo(RunState.NotRunnable));
                Assert.That(RunStateOf(root, ".IntSetUpFixture"), Is.EqualTo(RunState.NotRunnable));
                Assert.That(tooManyArguments.RunState, Is.EqualTo(RunState.NotRunnable));
                Assert.That(tooManyArguments.Properties.Get(PropertyNames.SkipReason), Does.StartWith("Too many arguments provided"));
            });
        }

        [Test]
        public void HostIsAskedOnlyAboutReturnTypesNUnitWouldReject()
        {
            var host = new CoroutineHost();
            TestHost.ReturnTypes = host;

            var root = Build();

            Assert.Multiple(() =>
            {
                Assert.That(RunStateOf(root, "CoroutineTests.VoidTest"), Is.EqualTo(RunState.Runnable));
                Assert.That(RunStateOf(root, "CoroutineTests.TaskTest"), Is.EqualTo(RunState.Runnable));
                Assert.That(RunStateOf(root, "CoroutineTests.TaskOfIntTest"), Is.EqualTo(RunState.NotRunnable));
                Assert.That(host.Asked, Does.Contain(typeof(HostCoroutine)));
                Assert.That(host.Asked, Does.Contain(typeof(int)));
                Assert.That(host.Asked, Does.Not.Contain(typeof(void)));
                Assert.That(host.Asked, Does.Not.Contain(typeof(Task)));
                Assert.That(host.Asked, Does.Not.Contain(typeof(Task<int>)));
            });
        }

        [Test]
        public void NUnitRunnerCallsAcceptedMethodsAndIgnoresTheReturnedValue()
        {
            // Documented on TestHost.ReturnTypes: running these methods is the host's job.
            TestHost.ReturnTypes = new CoroutineHost();
            HostCoroutine.Created = 0;

            var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
            runner.Load(Assembly.Load("nunit.testdata"), new Dictionary<string, object>
            {
                [FrameworkPackageSettings.LOAD] = new List<string> { typeof(CoroutineSetUpFixture).FullName! },
                [FrameworkPackageSettings.NumberOfTestWorkers] = 0,
            });
            var result = Find(All(runner.Run(TestListener.NULL, TestFilter.Empty)), r => r.FullName, "CoroutineSetUpFixture.VoidTest");
            var created = HostCoroutine.Created;

            runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
            runner.Load(Assembly.Load("nunit.testdata"), new Dictionary<string, object>
            {
                [FrameworkPackageSettings.LOAD] = new List<string> { typeof(CoroutineTests).FullName + ".PlainTest" },
                [FrameworkPackageSettings.NumberOfTestWorkers] = 0,
            });
            var plainTest = Find(All(runner.Run(TestListener.NULL, TestFilter.Empty)), r => r.FullName, "CoroutineTests.PlainTest");

            Assert.Multiple(() =>
            {
                Assert.That(plainTest.ResultState, Is.EqualTo(ResultState.Success));
                Assert.That(HostCoroutine.Created, Is.EqualTo(created + 1), "PlainTest called once");
                Assert.That(result.ResultState, Is.EqualTo(ResultState.Success));
                Assert.That(created, Is.EqualTo(4), "OneTimeSetUp, SetUp, TearDown and OneTimeTearDown each called once");
            });
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TestWithExpectedResultIsRunAndComparedAsBefore(bool withHost)
        {
            TestHost.ReturnTypes = withHost ? new CoroutineHost() : null;
            ExpectedResultTests.Invocations = 0;

            var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
            runner.Load(Assembly.Load("nunit.testdata"), new Dictionary<string, object>
            {
                [FrameworkPackageSettings.LOAD] = new List<string> { typeof(ExpectedResultTests).FullName! },
                [FrameworkPackageSettings.NumberOfTestWorkers] = 0,
            });
            var result = Find(All(runner.Run(TestListener.NULL, TestFilter.Empty)), r => r.FullName, "ExpectedResultTests.ReturnsNull()");

            Assert.Multiple(() =>
            {
                Assert.That(result.ResultState, Is.EqualTo(ResultState.Success));
                Assert.That(ExpectedResultTests.Invocations, Is.EqualTo(1));
            });
        }
    }
}
