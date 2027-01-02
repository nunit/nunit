// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;
using NUnit.Framework.Api;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Filters;
using NUnit.Framework.Tests.TestUtilities;
using NUnit.Tests;
using NUnit.Tests.Assemblies;

namespace NUnit.Framework.Tests.Api
{
    // Functional tests of the TestAssemblyRunner and all subordinate classes
    [NonParallelizable]
    public class TestAssemblyRunnerTests : ITestListener
    {
        private const string MockAssemblyFile = "mock-assembly.dll";
        private const string CouldNotLoadMsg = "Could not load";
        private const string BadFile = "mock-assembly.pdb";
        private const string SlowTestsFile = "slow-nunit-tests.dll";
        private const string MissingFile = "junk.dll";

        private const string InvalidFilterElementMessage = "Invalid filter element: {0}";
        private const int StopRunCompletionTimeout = 30_000;

        private static readonly IDictionary<string, object> EmptySettings = new Dictionary<string, object>();
        private static readonly IDictionary<string, object> ParsableSettings = new Dictionary<string, object>
            {
                { FrameworkPackageSettings.NumberOfTestWorkers, "2" },
                { FrameworkPackageSettings.DefaultTimeout, "0" },
                { FrameworkPackageSettings.DebugTests, "false" },
                { FrameworkPackageSettings.PauseBeforeRun, "false" },
                { FrameworkPackageSettings.InternalTraceLevel, "Off" },
                { FrameworkPackageSettings.StopOnError, "false" },
                { FrameworkPackageSettings.ThrowOnEachFailureUnderDebugger, "false" },
                { FrameworkPackageSettings.SynchronousEvents, "true" },
                { FrameworkPackageSettings.RandomSeed, "12345" },
                { FrameworkPackageSettings.RunOnMainThread, "false" },
                { FrameworkPackageSettings.DefaultCulture, "en-US" },
                { FrameworkPackageSettings.DefaultUICulture, "en-US" }
            };

        private ITestAssemblyRunner _runner;

        private int _suiteStartedCount;
        private int _suiteFinishedCount;
        private int _testStartedCount;
        private int _testFinishedCount;
        private int _testOutputCount;
        private int _successCount;
        private int _failCount;
        private int _skipCount;
        private int _inconclusiveCount;
        private HashSet<int> _observedPartitionNumbers;

        private Dictionary<string, bool> _activeTests;

        [SetUp]
        public void CreateRunner()
        {
            _runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());

            _suiteStartedCount = 0;
            _suiteFinishedCount = 0;
            _testStartedCount = 0;
            _testFinishedCount = 0;
            _testOutputCount = 0;
            _successCount = 0;
            _failCount = 0;
            _skipCount = 0;
            _inconclusiveCount = 0;
            _observedPartitionNumbers = [];

            _activeTests = [];
        }

        [TearDown]
        public void StopUnfinishedRun()
        {
            // A run that is still going sends its events to this fixture, which would count them in the next test.
            // Also wait when the top-level item is already complete: the event pump may still be sending events.
            if (_runner.IsTestRunning || _runner.IsTestComplete)
            {
                _runner.StopRun();
                _runner.WaitForCompletion(StopRunCompletionTimeout);
            }
        }

        #region Load

        [Test]
        public void Load_GoodFile_ReturnsRunnableSuite()
        {
            var result = LoadMockAssembly();

            Assert.Multiple(() =>
            {
                Assert.That(result.IsSuite);
                Assert.That(result, Is.TypeOf<TestAssembly>());
                Assert.That(result.Name, Is.EqualTo(MockAssemblyFile));
                Assert.That(result.RunState, Is.EqualTo(Framework.Interfaces.RunState.Runnable));
                Assert.That(result.TestCaseCount, Is.EqualTo(MockAssembly.Tests));
            });
        }

        [Test]
        public void Load_ParseableSettings_ReturnsRunnableSuite()
        {
            ITest[] suites = [
                _runner.Load(GetMockAssembly(), ParsableSettings),
                LoadMockAssembly(ParsableSettings)
            ];

            foreach (var result in suites)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(result.IsSuite);
                    Assert.That(result, Is.TypeOf<TestAssembly>());

                    // The name may have an uppercase file extension when loaded from an assembly instance on net462
                    Assert.That(result.Name, Is.EqualTo(MockAssemblyFile).Using(StringComparer.OrdinalIgnoreCase));

                    Assert.That(result.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(result.TestCaseCount, Is.EqualTo(MockAssembly.Tests));
                });
            }
        }

        [TestCase(FrameworkPackageSettings.NumberOfTestWorkers)]
        [TestCase(FrameworkPackageSettings.DebugTests)]
#if NETFRAMEWORK
        [TestCase(FrameworkPackageSettings.DefaultTimeout)]
        [TestCase(FrameworkPackageSettings.PauseBeforeRun)]
#endif
        [TestCase(FrameworkPackageSettings.StopOnError)]
        [TestCase(FrameworkPackageSettings.ThrowOnEachFailureUnderDebugger)]
        [TestCase(FrameworkPackageSettings.SynchronousEvents)]
        [TestCase(FrameworkPackageSettings.RandomSeed)]
        [TestCase(FrameworkPackageSettings.RunOnMainThread)]
        public void Load_UnparseableSettings_ThrowsException(string parameter)
        {
            var settings = new Dictionary<string, object>
            {
                [parameter] = "x",
            };

            Assert.That(() =>
            {
                _runner.Load(GetMockAssembly(), settings);
                _runner.Run(TestListener.NULL, TestFilter.Empty);
            }, Throws.Exception.TypeOf<FormatException>());
        }

        [TestCase(FrameworkPackageSettings.NumberOfTestWorkers)]
        [TestCase(FrameworkPackageSettings.DebugTests)]
#if NETFRAMEWORK
        [TestCase(FrameworkPackageSettings.DefaultTimeout)]
        [TestCase(FrameworkPackageSettings.PauseBeforeRun)]
#endif
        [TestCase(FrameworkPackageSettings.StopOnError)]
        [TestCase(FrameworkPackageSettings.ThrowOnEachFailureUnderDebugger)]
        [TestCase(FrameworkPackageSettings.SynchronousEvents)]
        [TestCase(FrameworkPackageSettings.RandomSeed)]
        [TestCase(FrameworkPackageSettings.RunOnMainThread)]
        [TestCase(FrameworkPackageSettings.DefaultCulture)]
        [TestCase(FrameworkPackageSettings.DefaultUICulture)]
        public void Load_InvalidTypeSettings_ThrowsException(string parameter)
        {
            var settings = new Dictionary<string, object>
            {
                [parameter] = new object(),
            };

            Assert.That(() =>
            {
                _runner.Load(GetMockAssembly(), settings);
                _runner.Run(TestListener.NULL, TestFilter.Empty);
            }, Throws.Exception.TypeOf<ArgumentException>());
        }

        [Test, SetUICulture("en-US")]
        public void Load_FileNotFound_ReturnsNonRunnableSuite()
        {
            var result = _runner.Load(MissingFile, EmptySettings);

            Assert.Multiple(() =>
            {
                Assert.That(result.IsSuite);
                Assert.That(result, Is.TypeOf<TestAssembly>());
                Assert.That(result.Name, Is.EqualTo(MissingFile));
                Assert.That(result.RunState, Is.EqualTo(Framework.Interfaces.RunState.NotRunnable));
                Assert.That(result.TestCaseCount, Is.Zero);
                Assert.That(result.Properties.Get(PropertyNames.SkipReason),
                    Does.StartWith(CouldNotLoadMsg));
            });
        }

        [Test, SetUICulture("en-US")]
        public void Load_BadFile_ReturnsNonRunnableSuite()
        {
            var result = _runner.Load(BadFile, EmptySettings);

            Assert.Multiple(() =>
            {
                Assert.That(result.IsSuite);
                Assert.That(result, Is.TypeOf<TestAssembly>());
                Assert.That(result.Name, Is.EqualTo(BadFile));
                Assert.That(result.RunState, Is.EqualTo(Framework.Interfaces.RunState.NotRunnable));
                Assert.That(result.TestCaseCount, Is.Zero);
                Assert.That(result.Properties.Get(PropertyNames.SkipReason),
                    Does.StartWith(CouldNotLoadMsg).And.Contains(BadFile));
            });
        }

        #endregion

        #region CountTestCases

        [Test]
        public void CountTestCases_AfterLoad_ReturnsCorrectCount()
        {
            LoadMockAssembly();
            Assert.That(_runner.CountTestCases(TestFilter.Empty), Is.EqualTo(MockAssembly.Tests));
        }

        [Test]
        public void CountTestCases_FullNameRegexFilterForFixture_AfterLoad_ReturnsCorrectCount()
        {
            LoadMockAssembly();
            Assert.That(_runner.CountTestCases(new FullNameFilter(".*BadFixture.*", isRegex: true)),
                Is.EqualTo(BadFixture.Tests));
        }

        [Test]
        public void CountTestCases_FullNameRegexFilterForAssembly_AfterLoad_ReturnsCorrectCount()
        {
            LoadMockAssembly();
            Assert.That(_runner.CountTestCases(new FullNameFilter(".*mock-assembly.dll", isRegex: true)),
                Is.EqualTo(MockAssembly.Tests));
        }

        [Test]
        public void CountTestCases_FullNameRegexFilterForTest_AfterLoad_ReturnsCorrectCount()
        {
            LoadMockAssembly();
            Assert.That(_runner.CountTestCases(new OrFilter(
                new FullNameFilter("NUnit.Tests.ExplicitFixture.Test1"),
                new FullNameFilter("NUnit.Tests.ExplicitFixture.Test2"))),
                Is.EqualTo(2));
        }

        [Test]
        public void CountTestCases_CategoryFilter_AfterLoad_ReturnsCorrectCount()
        {
            LoadMockAssembly();
            Assert.That(_runner.CountTestCases(new CategoryFilter("FixtureCategory")), Is.EqualTo(MockTestFixture.Tests));
        }

        [Test]
        public void CountTestCases_WithoutLoad_ThrowsInvalidOperation()
        {
            var ex = Assert.Throws<InvalidOperationException>(
                    () => _runner.CountTestCases(TestFilter.Empty));
            Assert.That(ex?.Message, Is.EqualTo("Tests must be loaded before counting test cases."));
        }

        [Test]
        public void CountTestCases_FileNotFound_ReturnsZero()
        {
            _runner.Load(MissingFile, EmptySettings);
            Assert.That(_runner.CountTestCases(TestFilter.Empty), Is.Zero);
        }

        [Test]
        public void CountTestCases_BadFile_ReturnsZero()
        {
            _runner.Load(BadFile, EmptySettings);
            Assert.That(_runner.CountTestCases(TestFilter.Empty), Is.Zero);
        }

        #endregion

        #region ExploreTests
        [Test]
        public void ExploreTests_WithoutLoad_ThrowsInvalidOperation()
        {
            var ex = Assert.Throws<InvalidOperationException>(
                    () => _runner.ExploreTests(TestFilter.Empty));
            Assert.That(ex?.Message, Is.EqualTo("Tests must be loaded before exploring them."));
        }

        [Test]
        public void ExploreTests_FileNotFound_ReturnsZeroTests()
        {
            _runner.Load(MissingFile, EmptySettings);
            var explorer = _runner.ExploreTests(TestFilter.Empty);
            Assert.That(explorer.TestCaseCount, Is.Zero);
        }

        [Test]
        public void ExploreTests_BadFile_ReturnsZeroTests()
        {
            _runner.Load(BadFile, EmptySettings);
            var explorer = _runner.ExploreTests(TestFilter.Empty);
            Assert.That(explorer.TestCaseCount, Is.Zero);
        }

        [Test]
        public void ExploreTests_AfterLoad_ReturnsCorrectCount()
        {
            LoadMockAssembly();
            var explorer = _runner.ExploreTests(TestFilter.Empty);
            Assert.That(explorer.TestCaseCount, Is.EqualTo(MockAssembly.Tests));
        }

        [Test]
        public void ExploreTest_AfterLoad_ReturnsSameTestCount()
        {
            LoadMockAssembly();
            var explorer = _runner.ExploreTests(TestFilter.Empty);
            Assert.That(explorer.TestCaseCount, Is.EqualTo(_runner.CountTestCases(TestFilter.Empty)));
        }

        [Test]
        public void ExploreTest_AfterLoad_AllIdsAreUnique()
        {
            LoadMockAssembly();
            var explorer = _runner.ExploreTests(TestFilter.Empty);

            var dict = new Dictionary<string, bool>();
            CheckForDuplicates(explorer, dict);
        }

        private void CheckForDuplicates(ITest test, Dictionary<string, bool> dict)
        {
            Assert.That(dict.ContainsKey(test.Id), Is.False, $"Duplicate key: {test.Id}");
            dict.Add(test.Id, true);

            foreach (var child in test.Tests)
                CheckForDuplicates(child, dict);
        }

        [Test]
        public void ExploreTests_AfterLoad_WithFilter_FixturesKeepClassName()
        {
            LoadMockAssembly();
            ITestFilter filter = new CategoryFilter("FixtureCategory");

            var fixtures = new List<ITest>();
            CollectFixtures(_runner.ExploreTests(filter), fixtures);

            Assert.That(fixtures, Is.Not.Empty);
            foreach (var fixture in fixtures)
            {
                Assert.That(fixture.ClassName, Is.Not.Null, fixture.FullName);
                Assert.That(fixture.ToXml(false).Attributes["classname"], Is.EqualTo(fixture.ClassName), fixture.FullName);
            }
        }

        private static void CollectFixtures(ITest test, List<ITest> fixtures)
        {
            if (test.TestType == nameof(TestFixture))
                fixtures.Add(test);

            foreach (var child in test.Tests)
                CollectFixtures(child, fixtures);
        }

        [Test]
        public void ExploreTests_AfterLoad_WithFilter_ReturnCorrectCount()
        {
            LoadMockAssembly();
            ITestFilter filter = new CategoryFilter("FixtureCategory");

            var explorer = _runner.ExploreTests(filter);
            Assert.That(explorer.TestCaseCount, Is.EqualTo(MockTestFixture.Tests));
        }

        [Test]
        public void ExploreTests_AfterLoad_WithFilter_ReturnSameTestCount()
        {
            LoadMockAssembly();
            ITestFilter filter = new CategoryFilter("FixtureCategory");

            var explorer = _runner.ExploreTests(filter);
            Assert.That(explorer.TestCaseCount, Is.EqualTo(_runner.CountTestCases(filter)));
        }

        [Test]
        public void ExploreTests_AfterLoad_WithFilter_TestSuitesRetainProperties()
        {
            LoadMockAssembly();
            ITestFilter filter = new CategoryFilter("FixtureCategory");

            var explorer = _runner.ExploreTests(filter);

            Assert.That(_runner.LoadedTest, Is.Not.Null);
            var runnerFixture = _runner.LoadedTest.Tests[0].Tests[0].Tests[0].Tests[0];
            var explorerFixture = explorer.Tests[0].Tests[0].Tests[0].Tests[0];

            Assert.Multiple(() =>
            {
                Assert.That(explorerFixture.Properties.Keys, Has.Count.EqualTo(runnerFixture.Properties.Keys.Count));
                Assert.That(explorerFixture.Properties.Get(PropertyNames.Category),
                    Is.EqualTo(runnerFixture.Properties.Get(PropertyNames.Category)));
                Assert.That(explorerFixture.Properties.Get(PropertyNames.Description),
                    Is.EqualTo(runnerFixture.Properties.Get(PropertyNames.Description)));
            });
        }
        #endregion

        #region Run

        [TestCase("<filter></filter>", 0)]
        [TestCase("<filter><partition>1/2</partition></filter>", 1)]
        [TestCase("<filter><partition>1/2:fixture</partition></filter>", 1)]
        [TestCase("<filter><and><namespace>NUnit.Tests.Assemblies</namespace><partition>2/3</partition></and></filter>", 2)]
        public void Run_AfterLoad_PartitionFilterComputesPartitionNumberCorrectly(string xml, int expectedPartitionNumber)
        {
            LoadMockAssembly();
            var filter = TestFilter.FromXml(xml);
            _runner.Run(this, filter);
            Assert.That(_observedPartitionNumbers, Has.Count.EqualTo(1).And.Contains(expectedPartitionNumber));
        }

        [Test]
        public void Run_AfterLoad_ReturnsRunnableSuite()
        {
            LoadMockAssembly();
            var result = _runner.Run(TestListener.NULL, TestFilter.Empty);
            AssertValidSuiteRun(result);
        }

        [Test]
        public void Run_AfterLoad_ParsableSettings_ReturnsRunnableSuite()
        {
            LoadMockAssembly(ParsableSettings);
            var result = _runner.Run(TestListener.NULL, TestFilter.Empty);
            AssertValidSuiteRun(result);
        }

        [Test]
        public void Run_AfterLoad_SendsExpectedEvents()
        {
            LoadMockAssembly();
            _runner.Run(this, TestFilter.Empty);

            Assert.Multiple(() =>
            {
                Assert.That(_suiteStartedCount, Is.EqualTo(MockAssembly.Suites));
                Assert.That(_suiteFinishedCount, Is.EqualTo(MockAssembly.Suites));
                Assert.That(_testStartedCount, Is.EqualTo(MockAssembly.TestStartedEvents));
                Assert.That(_testFinishedCount, Is.EqualTo(MockAssembly.TestFinishedEvents));
                Assert.That(_testOutputCount, Is.EqualTo(MockAssembly.TestOutputEvents));

                Assert.That(_successCount, Is.EqualTo(MockAssembly.Passed));
                Assert.That(_failCount, Is.EqualTo(MockAssembly.Failed));
                Assert.That(_skipCount, Is.EqualTo(MockAssembly.Skipped));
                Assert.That(_inconclusiveCount, Is.EqualTo(MockAssembly.Inconclusive));
            });
        }

        [Test]
        public void Run_WithoutLoad_ReturnsError()
        {
            var ex = Assert.Throws<InvalidOperationException>(
                    () => _runner.Run(TestListener.NULL, TestFilter.Empty));
            Assert.That(ex?.Message, Is.EqualTo("Tests must be loaded before running them."));
        }

        [Test, SetUICulture("en-US")]
        public void Run_FileNotFound_ReturnsNonRunnableSuite()
        {
            _runner.Load(MissingFile, EmptySettings);
            var result = _runner.Run(TestListener.NULL, TestFilter.Empty);

            Assert.Multiple(() =>
            {
                Assert.That(result.Test.IsSuite);
                Assert.That(result.Test, Is.TypeOf<TestAssembly>());
                Assert.That(result.Test.RunState, Is.EqualTo(RunState.NotRunnable));
                Assert.That(result.Test.TestCaseCount, Is.Zero);
                Assert.That(result.ResultState, Is.EqualTo(ResultState.NotRunnable.WithSite(FailureSite.SetUp)));
                Assert.That(result.Message, Does.StartWith(CouldNotLoadMsg));
            });
        }

        [Test]
        public void RunTestsAction_WithInvalidFilterElement_ThrowsArgumentException()
        {
            LoadMockAssembly();

            var ex = Assert.Throws<ArgumentException>(() =>
                TestFilter.FromXml("<filter><invalidElement>foo</invalidElement></filter>"));

            Assert.That(ex.ParamName, Is.EqualTo("xmlNode"));
            Assert.That(ex?.Message, Does.StartWith(string.Format(InvalidFilterElementMessage, "invalidElement")));
        }

        [Test]
        public void Run_WithParameters()
        {
            var dict = new Dictionary<string, string>
            {
                { "X", "5" },
                { "Y", "7" }
            };

            var settings = new Dictionary<string, object> { { "TestParametersDictionary", dict } };
            LoadMockAssembly(settings);
            var result = _runner.Run(TestListener.NULL, TestFilter.Empty);
            CheckParameterOutput(result);
        }

        [Test]
        public void Run_WithLegacyParameters()
        {
            var settings = new Dictionary<string, object> { { "TestParameters", "X=5;Y=7" } };
            LoadMockAssembly(settings);
            var result = _runner.Run(TestListener.NULL, TestFilter.Empty);
            CheckParameterOutput(result);
        }

        [Test, SetUICulture("en-US")]
        public void Run_BadFile_ReturnsNonRunnableSuite()
        {
            _runner.Load(BadFile, EmptySettings);
            var result = _runner.Run(TestListener.NULL, TestFilter.Empty);

            Assert.Multiple(() =>
            {
                Assert.That(result.Test.IsSuite);
                Assert.That(result.Test, Is.TypeOf<TestAssembly>());
                Assert.That(result.Test.RunState, Is.EqualTo(RunState.NotRunnable));
                Assert.That(result.Test.TestCaseCount, Is.Zero);
                Assert.That(result.ResultState, Is.EqualTo(ResultState.NotRunnable.WithSite(FailureSite.SetUp)));
                Assert.That(result.Message, Does.StartWith(CouldNotLoadMsg));
            });
        }

        #endregion

        #region RunAsync

        [Test]
        public void RunAsync_AfterLoad_ReturnsRunnableSuite()
        {
            LoadMockAssembly();
            _runner.RunAsync(TestListener.NULL, TestFilter.Empty);
            _runner.WaitForCompletion(Timeout.Infinite);

            AssertValidSuiteRun(_runner.Result);
        }

        [Test]
        public void RunAsync_AfterLoad_ParsableSettings_ReturnsRunnableSuite()
        {
            LoadMockAssembly(ParsableSettings);
            _runner.RunAsync(TestListener.NULL, TestFilter.Empty);
            _runner.WaitForCompletion(Timeout.Infinite);

            AssertValidSuiteRun(_runner.Result);
        }

        [Test]
        public void RunAsync_AfterLoad_SendsExpectedEvents()
        {
            LoadMockAssembly();
            _runner.RunAsync(this, TestFilter.Empty);
            _runner.WaitForCompletion(Timeout.Infinite);

            Assert.Multiple(() =>
            {
                Assert.That(_testStartedCount, Is.EqualTo(MockAssembly.Tests - IgnoredFixture.Tests - BadFixture.Tests - ExplicitFixture.Tests));
                Assert.That(_testFinishedCount, Is.EqualTo(MockAssembly.Tests));

                Assert.That(_successCount, Is.EqualTo(MockAssembly.Passed));
                Assert.That(_failCount, Is.EqualTo(MockAssembly.Failed));
                Assert.That(_skipCount, Is.EqualTo(MockAssembly.Skipped));
                Assert.That(_inconclusiveCount, Is.EqualTo(MockAssembly.Inconclusive));
            });
        }

        [Test]
        public void RunAsync_WithoutLoad_ReturnsError()
        {
            var ex = Assert.Throws<InvalidOperationException>(
                    () => _runner.RunAsync(TestListener.NULL, TestFilter.Empty));
            Assert.That(ex?.Message, Is.EqualTo("Tests must be loaded before running them."));
        }

        [Test, SetUICulture("en-US")]
        public void RunAsync_FileNotFound_ReturnsNonRunnableSuite()
        {
            _runner.Load(MissingFile, EmptySettings);
            _runner.RunAsync(TestListener.NULL, TestFilter.Empty);
            _runner.WaitForCompletion(Timeout.Infinite);

            Assert.That(_runner.Result, Is.Not.Null, "No result returned");
            Assert.Multiple(() =>
            {
                Assert.That(_runner.Result.Test.IsSuite);
                Assert.That(_runner.Result.Test, Is.TypeOf<TestAssembly>());
                Assert.That(_runner.Result.Test.RunState, Is.EqualTo(RunState.NotRunnable));
                Assert.That(_runner.Result.Test.TestCaseCount, Is.Zero);
                Assert.That(_runner.Result.ResultState, Is.EqualTo(ResultState.NotRunnable.WithSite(FailureSite.SetUp)));
                Assert.That(_runner.Result.Message, Does.StartWith(CouldNotLoadMsg));
            });
        }

        [Test, SetUICulture("en-US")]
        public void RunAsync_BadFile_ReturnsNonRunnableSuite()
        {
            _runner.Load(BadFile, EmptySettings);
            _runner.RunAsync(TestListener.NULL, TestFilter.Empty);
            _runner.WaitForCompletion(Timeout.Infinite);

            Assert.That(_runner.Result, Is.Not.Null, "No result returned");
            Assert.Multiple(() =>
            {
                Assert.That(_runner.Result.Test.IsSuite);
                Assert.That(_runner.Result.Test, Is.TypeOf<TestAssembly>());
                Assert.That(_runner.Result.Test.RunState, Is.EqualTo(RunState.NotRunnable));
                Assert.That(_runner.Result.Test.TestCaseCount, Is.Zero);
                Assert.That(_runner.Result.ResultState, Is.EqualTo(ResultState.NotRunnable.WithSite(FailureSite.SetUp)));
                Assert.That(_runner.Result.Message, Does.StartWith(CouldNotLoadMsg));
            });
        }

        #endregion

        #region StopRun

        [Test]
        public void StopRun_WhenNoTestIsRunning_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => _runner.StopRun());
        }

        private static readonly TestCaseData[] StopRunCases =
        [
            new TestCaseData(0, false, nameof(SlowTests.NonCancelableTests)).SetName("{m}(Simple dispatcher, non-cooperative tests)"),
            new TestCaseData(2, false, nameof(SlowTests.NonCancelableTests)).SetName("{m}(Parallel dispatcher, non-cooperative tests)"),
            new TestCaseData(0, true, nameof(SlowTests.GlobalCancelableTests)).SetName("{m}(Simple dispatcher, cancelable tests)"),
            new TestCaseData(2, true, nameof(SlowTests.GlobalCancelableTests)).SetName("{m}(Parallel dispatcher, cancelable tests)"),
            new TestCaseData(0, true, nameof(SlowTests.CancelAfterTests)).SetName("{m}(Simple dispatcher, cancelable after tests)"),
            new TestCaseData(2, true, nameof(SlowTests.CancelAfterTests)).SetName("{m}(Parallel dispatcher, cancelable after tests)"),
        ];

        [TestCaseSource(nameof(StopRunCases))]
        public void StopRun_WhenTestIsRunning_StopsTest(int workers, bool cooperative, string className)
        {
            LoadSlowTests(workers);
            var stopType = "cooperative stop";

            string? slowTests = typeof(SlowTests).FullName;
            ITestFilter filter = new ClassNameFilter($"{slowTests}+{className}");
            var count = _runner.CountTestCases(filter);
            _runner.RunAsync(this, filter);

            // Ensure that at least one test started, otherwise we aren't testing anything!
            SpinWait.SpinUntil(() => _testStartedCount > 0, SlowTests.SINGLE_TEST_DELAY);

            // The ITestListener.TestStarted event that increments _testStartedCount is fired before the test actually starts running,
            // This means that the above SpinWait may return true before the test has actually started running.
            // Calling StopRun immediately after the SpinWait may result in the test never starting at all,
            // due to the check on StopRequested in WorkItem before calling PerformWork.

            // We need to wait for a test to be active before stopping the run so the test fails and
            // we can test the StopOnFailure functionality.
            // If we stop the run before a test is active, the test may never start and we won't be testing what we intend to.
            Thread.Sleep(SlowTests.SINGLE_TEST_DELAY / 2);

            _runner.StopRun();

            // Don't test how fast the run stops: a busy CI machine can stall the run for seconds (see #5648).
            // That the stop worked shows in the results below: not all selected tests started, and a cooperative test was cancelled.
            var completionWasSignaled = _runner.WaitForCompletion(StopRunCompletionTimeout);

            // Write out status for debugging
            TestContext.Out.WriteLine($"No of started suites  {_suiteStartedCount}:");
            TestContext.Out.WriteLine($"No of finished suites {_suiteFinishedCount}:");
            TestContext.Out.WriteLine($"No of started tests   {_testStartedCount}:");
            TestContext.Out.WriteLine($"No of finished tests  {_testFinishedCount}:");

            // Use Assert.Multiple so we can see everything that went wrong at one time
            using (Assert.EnterMultipleScope())
            {
                Assert.That(completionWasSignaled, Is.True, "Runner never signaled completion");
                Assert.That(_runner.IsTestComplete, Is.True, "Test is not recorded as complete");

                if (_activeTests.Count > 0)
                {
                    var sb = new System.Text.StringBuilder("The following tests never terminated:" + Environment.NewLine);
                    foreach (var name in _activeTests.Keys)
                        sb.AppendLine($" * {name}");
                    Assert.Fail(sb.ToString());
                }

                Assert.That(_suiteStartedCount, Is.GreaterThan(0), "No suites started");
                Assert.That(_testStartedCount, Is.GreaterThan(0), "No test cases started");
                Assert.That(_testStartedCount, Is.LessThan(count), $"All test cases started in spite of {stopType}");
                Assert.That(_suiteFinishedCount, Is.EqualTo(_suiteStartedCount), $"Not all suites terminated after {stopType}");
                Assert.That(_testFinishedCount, Is.EqualTo(_testStartedCount), $"Not all test cases terminated after {stopType}");
            }

            Assert.That(_runner.Result, Is.Not.Null, "No result returned.");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(_runner.Result.ResultState, Is.EqualTo(ResultState.Cancelled), $"Invalid ResultState after {stopType}");
                Assert.That(_runner.Result.PassCount, Is.LessThan(count), $"All tests passed in spite of {stopType}");
            }

            // Now find the first test's result.
            ITestResult testResult = _runner.Result;
            while (testResult.HasChildren)
                testResult = testResult.Children.First();

            ResultState expectedResult = cooperative ? ResultState.Cancelled : ResultState.Success;
            Assert.That(testResult.ResultState, Is.EqualTo(expectedResult), $"First test did not have {expectedResult} after {stopType}");
        }

        #endregion

        #region ConvertSetting

        [Test]
        public void CanConvertBool()
        {
            Assert.Multiple(() =>
            {
                Assert.That(NUnitTestAssemblyRunner.ConvertSetting<bool>("true"), Is.True);
                Assert.That(NUnitTestAssemblyRunner.ConvertSetting<bool>("False"), Is.False);
                Assert.That(NUnitTestAssemblyRunner.ConvertSetting<bool>(true), Is.True);
                Assert.That(NUnitTestAssemblyRunner.ConvertSetting<bool>(false), Is.False);
            });
        }

        [Test]
        public void CanConvertInt()
        {
            Assert.Multiple(() =>
            {
                Assert.That(NUnitTestAssemblyRunner.ConvertSetting<int>("42"), Is.EqualTo(42));
                Assert.That(NUnitTestAssemblyRunner.ConvertSetting<int>(42), Is.EqualTo(42));
            });
        }

        [Test]
        public void PassesThroughString()
        {
            Assert.That(NUnitTestAssemblyRunner.ConvertSetting<string>("NUnit"), Is.EqualTo("NUnit"));
        }

        #endregion

        #region ITestListener Implementation

        void ITestListener.TestStarted(ITest test)
        {
            _activeTests.Add(test.Name, true);
            TestContext.Out.WriteLine($"Added {(test.IsSuite ? "Suite" : "Test")} {test.Name} {test.FullName}");
            if (test.IsSuite)
            {
                _suiteStartedCount++;
            }
            else
            {
                _testStartedCount++;
                _observedPartitionNumbers.Add(TestContext.PartitionNumber);
            }
        }

        void ITestListener.TestFinished(ITestResult result)
        {
            _activeTests.Remove(result.Test.Name);
            TestContext.Out.WriteLine($"Removed {(result.Test.IsSuite ? "Suite" : "Test")} {result.Test.Name} {result.Test.FullName}");
            if (result.Test.IsSuite)
            {
                _suiteFinishedCount++;
            }
            else
            {
                _testFinishedCount++;

                switch (result.ResultState.Status)
                {
                    case TestStatus.Passed:
                        _successCount++;
                        break;
                    case TestStatus.Failed:
                        _failCount++;
                        break;
                    case TestStatus.Skipped:
                        _skipCount++;
                        break;
                    case TestStatus.Inconclusive:
                        _inconclusiveCount++;
                        break;
                }
            }
        }

        /// <summary>
        /// Called when a test produces output for immediate display
        /// </summary>
        /// <param name="output">A TestOutput object containing the text to display</param>
        void ITestListener.TestOutput(TestOutput output)
        {
            _testOutputCount++;
        }

        /// <summary>
        /// Called when a test produces message to be sent to listeners
        /// </summary>
        /// <param name="message">A TestMessage object containing the text to send</param>
        void ITestListener.SendMessage(TestMessage message)
        {
        }

        #endregion

        #region Helper Methods

        private ITest LoadMockAssembly()
        {
            return LoadMockAssembly(EmptySettings);
        }

        private ITest LoadMockAssembly(IDictionary<string, object> settings)
        {
            return _runner.Load(
                Path.Combine(TestContext.CurrentContext.TestDirectory, MockAssemblyFile),
                settings);
        }

        private static Assembly GetMockAssembly() =>
            AssemblyHelper.Load(Path.Combine(TestContext.CurrentContext.TestDirectory, MockAssemblyFile));

        private ITest LoadSlowTests(int workers)
        {
            var settings = new Dictionary<string, object> { { FrameworkPackageSettings.NumberOfTestWorkers, workers } };

            return _runner.Load(Path.Combine(TestContext.CurrentContext.TestDirectory, SlowTestsFile), settings);
        }

        private void CheckParameterOutput(ITestResult result)
        {
            var childResult = TestFinder.Find(
                "DisplayRunParameters", result, true);

            Assert.That(childResult, Is.Not.Null);
            Assert.That(childResult!.Output, Is.EqualTo(
                "Parameter X = 5" + Environment.NewLine +
                "Parameter Y = 7" + Environment.NewLine));
        }

        private static void AssertValidSuiteRun(ITestResult? result)
        {
            Assert.That(result, Is.Not.Null, "No result returned");
            Assert.Multiple(() =>
            {
                Assert.That(result.Test.IsSuite);
                Assert.That(result.Test, Is.TypeOf<TestAssembly>());
                Assert.That(result.Test.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(result.Test.TestCaseCount, Is.EqualTo(MockAssembly.Tests));
                Assert.That(result.ResultState, Is.EqualTo(ResultState.ChildFailure));
                Assert.That(result.PassCount, Is.EqualTo(MockAssembly.Passed));
                Assert.That(result.FailCount, Is.EqualTo(MockAssembly.Failed));
                Assert.That(result.WarningCount, Is.EqualTo(MockAssembly.Warnings));
                Assert.That(result.SkipCount, Is.EqualTo(MockAssembly.Skipped));
                Assert.That(result.InconclusiveCount, Is.EqualTo(MockAssembly.Inconclusive));
            });
        }

        #endregion

        #region Dynamic Assemblies

        private const int ExpectedDynamicTestCount = 2;
        private const string DynamicAssemblyName = "DynamicAssembly";
        private const string DynamicNamespaceName = "DynamicNamespace";
        private const string DynamicCode = @"
                namespace " + DynamicNamespaceName + @"
                {
                    public class DynamicFixture
                    {
                        [NUnit.Framework.Test]
                        public void Test1() { }

                        [NUnit.Framework.Test]
                        public void Test2() { }
                    }
                }
        ";

        [Test]
        public void LoadAndRunDynamicAssembly_ReflectionEmit()
        {
            LoadAndRunDynamicAssembly(CreateDynamicAssembly_ReflectionEmit);
        }

        [Test]
        public void LoadAndRunDynamicAssembly_Roslyn()
        {
            LoadAndRunDynamicAssembly(() => new TestCompiler().GenerateInMemoryAssembly(DynamicCode, DynamicAssemblyName));
        }

        private void LoadAndRunDynamicAssembly(Func<Assembly> assemblyGenerator)
        {
            var asm = assemblyGenerator();

            Assert.That(asm.GetName().Name, Is.EqualTo(DynamicAssemblyName));

            var suite = _runner.Load(asm, EmptySettings);

            Assert.That(suite.Name, Is.Not.Null.And.Not.Empty);
            Assert.That(suite.Tests[0].Name, Is.EqualTo(DynamicNamespaceName));
            Assert.That(suite.TestCaseCount, Is.EqualTo(ExpectedDynamicTestCount));

            var result = _runner.Run(TestListener.NULL, TestFilter.Empty);

            Assert.That(result.PassCount, Is.EqualTo(ExpectedDynamicTestCount));
            Assert.That(result.FailCount, Is.Zero);
        }

        private static Assembly CreateDynamicAssembly_ReflectionEmit()
        {
            /*
                Builds an assembly and class dynamically so that we have full control over assembly attributes and
                properties like name, codebase, location, etc.
                Structure of the contained class:

                namespace DynamicNamespace
                {
                    public class DynamicFixture
                    {
                        [NUnit.Framework.Test]
                        public void Test1() { }
                        [NUnit.Framework.Test]
                        public void Test2() { }
                }
             */

            // Create assembly and module
            var assemblyName = new AssemblyName(DynamicAssemblyName);
            var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
                assemblyName,
                AssemblyBuilderAccess.RunAndCollect);

            var moduleBuilder = assemblyBuilder.DefineDynamicModule(DynamicAssemblyName);

            // Create the DynamicFixture class
            var typeBuilder = moduleBuilder.DefineType(
                $"{DynamicNamespaceName}.DynamicFixture",
                TypeAttributes.Public);

            CreateEmptyTestMethod(typeBuilder, "Test1");
            CreateEmptyTestMethod(typeBuilder, "Test2");

            // Create the type
            typeBuilder.CreateType();

            return assemblyBuilder;

            static void CreateEmptyTestMethod(TypeBuilder typeBuilder, string methodName)
            {
                var testAttributeType = typeof(TestAttribute);
                var testAttributeConstructor = testAttributeType.GetConstructor(Type.EmptyTypes)!;

                // Create method
                var testMethod = typeBuilder.DefineMethod(
                    methodName,
                    MethodAttributes.Public,
                    typeof(void),
                    Type.EmptyTypes);

                var testMethodIL = testMethod.GetILGenerator();
                testMethodIL.Emit(OpCodes.Ret);

                // Apply [Test] attribute to method
                var testAttrBuilder = new CustomAttributeBuilder(testAttributeConstructor, Array.Empty<object>());
                testMethod.SetCustomAttribute(testAttrBuilder);
            }
        }
        #endregion
    }
}
