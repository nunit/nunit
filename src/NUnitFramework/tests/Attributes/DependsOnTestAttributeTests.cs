// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Linq;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Execution;
using NUnit.Framework.Internal.Filters;
using NUnit.Framework.Tests.TestUtilities;
using NUnit.TestData;

namespace NUnit.Framework.Tests.Attributes
{
    [TestFixture]
    [NonParallelizable]
    public class DependsOnTestAttributeTests
    {
        [SetUp]
        public void SetUp()
        {
            FixtureDependencyEvents.Reset();
        }

        [Test]
        public void AttributeUsageIsMethodLevelSingleUse()
        {
            var usage = (AttributeUsageAttribute?)Attribute.GetCustomAttribute(typeof(DependsOnTestAttribute), typeof(AttributeUsageAttribute));

            Assert.That(usage, Is.Not.Null, $"{nameof(DependsOnTestAttribute)} should have an AttributeUsage attribute.");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(usage.ValidOn, Is.EqualTo(AttributeTargets.Method));
                Assert.That(usage.AllowMultiple, Is.False);
                Assert.That(usage.Inherited, Is.False);
            }
        }

        [Test]
        public void AppliesPropertiesForMethodDependencies()
        {
            var test = TestBuilder.MakeTestFromMethod(typeof(MethodDependencyOrdered), nameof(MethodDependencyOrdered.After));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(test.Properties.Get(PropertyNames.DependsOnTest), Is.EqualTo(nameof(MethodDependencyOrdered.Before)));
                Assert.That(test.Properties.Get(PropertyNames.DependsOnAllowFailure), Is.False);
            }
        }

        [Test]
        public void TestDependenciesAreOrdered()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyOrdered)) as CompositeWorkItem;
            Assert.That(work, Is.Not.Null);

            TestBuilder.ExecuteWorkItem(work);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(work.Children, Has.Count.EqualTo(2));
                Assert.That(work.Children[0].Test.Name, Is.EqualTo(nameof(MethodDependencyOrdered.Before)));
                Assert.That(work.Children[1].Test.Name, Is.EqualTo(nameof(MethodDependencyOrdered.After)));
                Assert.That(FixtureDependencyEvents.Events, Is.EqualTo([nameof(MethodDependencyOrdered.Before), nameof(MethodDependencyOrdered.After)]));
            }
        }

        [Test]
        public void DependentTestIsSkippedIfDependencyFails()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyFailing));
            var result = TestBuilder.ExecuteWorkItem(work);

            var beforeResult = result.Children.Single(x => x.Name == nameof(MethodDependencyFailing.BeforeFailing));
            var afterResult = result.Children.Single(x => x.Name == nameof(MethodDependencyFailing.AfterFailing));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(afterResult.ResultState.Status, Is.EqualTo(TestStatus.Skipped));
                Assert.That(afterResult.Message, Does.Contain($"Dependency on {nameof(MethodDependencyFailing.BeforeFailing)} did not pass"));
                Assert.That(FixtureDependencyEvents.Events, Does.Contain(nameof(MethodDependencyFailing.BeforeFailing)));
                Assert.That(FixtureDependencyEvents.Events, Does.Not.Contain(nameof(MethodDependencyFailing.AfterFailing)));
            }
        }

        [Test]
        public void DependentTestSkippedByFailedDependencySendsFinishedEvent()
        {
            var listener = new RecordingListener();
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyFailing));
            work.Context.Listener = listener;

            TestBuilder.ExecuteWorkItem(work);

            const string after = nameof(MethodDependencyFailing.AfterFailing);
            Assert.That(listener.Events.Where(e => e.EndsWith(after, StringComparison.Ordinal)),
                Is.EqualTo([$"Finished Skipped {after}"]));
        }

        [Test]
        public void DependentParameterizedTestSkippedByFailedDependencyKeepsCasesUnderItsSuite()
        {
            var listener = new RecordingListener();
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyFailingParameterized));
            work.Context.Listener = listener;

            var result = TestBuilder.ExecuteWorkItem(work);

            const string after = nameof(MethodDependencyFailingParameterized.AfterFailing);
            var suiteResult = result.Children.Single(x => x.Name == after);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Children.Select(x => x.Name), Is.EquivalentTo([nameof(MethodDependencyFailingParameterized.BeforeFailing), after]));
                Assert.That(suiteResult.Children.Select(x => x.Name), Is.EqualTo([$"{after}(1)", $"{after}(2)"]));
                Assert.That(suiteResult.SkipCount, Is.EqualTo(2));
                Assert.That(result.SkipCount, Is.EqualTo(2));
                Assert.That(listener.Events.Where(e => e.Contains(after, StringComparison.Ordinal)),
                    Is.EqualTo([$"Finished Skipped {after}(1)", $"Finished Skipped {after}(2)", $"Finished Skipped {after}"]));
            }
        }

        [Test]
        public void DependentTestsAreOrderedWhenDependenciesFork()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyFork)) as CompositeWorkItem;
            Assert.That(work, Is.Not.Null);

            TestBuilder.ExecuteWorkItem(work);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(work.Children, Has.Count.EqualTo(3));
                Assert.That(work.Children[0].Test.Name, Is.EqualTo(nameof(MethodDependencyFork.Root)));
                Assert.That(work.Children[1].Test.Name, Is.EqualTo(nameof(MethodDependencyFork.NodeA)));
                Assert.That(work.Children[2].Test.Name, Is.EqualTo(nameof(MethodDependencyFork.NodeB)));
            }
        }

        [Test]
        public void DependentTestRunsWhenDependencyFailsAndRequiresSuccessIsFalse()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyFailingAllowed));
            var result = TestBuilder.ExecuteWorkItem(work);

            var beforeResult = result.Children.Single(x => x.Name == nameof(MethodDependencyFailingAllowed.BeforeFailing));
            var afterResult = result.Children.Single(x => x.Name == nameof(MethodDependencyFailingAllowed.AfterFailingAllowed));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(afterResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(FixtureDependencyEvents.Events, Does.Contain(nameof(MethodDependencyFailingAllowed.BeforeFailing)));
                Assert.That(FixtureDependencyEvents.Events, Does.Contain(nameof(MethodDependencyFailingAllowed.AfterFailingAllowed)));
            }
        }

        [Test]
        public void FilteredOutDependencyIsStillRunWhenDependentTestIsSelected()
        {
            var filter = new MethodNameFilter(nameof(MethodDependencyOrdered.After));
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyOrdered), filter);
            var result = TestBuilder.ExecuteWorkItem(work);

            var beforeResult = result.Children.Single(x => x.Name == nameof(MethodDependencyOrdered.Before));
            var afterResult = result.Children.Single(x => x.Name == nameof(MethodDependencyOrdered.After));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(afterResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(FixtureDependencyEvents.Events, Is.EqualTo([nameof(MethodDependencyOrdered.Before), nameof(MethodDependencyOrdered.After)]));
            }
        }

        [Test]
        public void FilteredOutDependencyIsNotRunWhenDependentTestIsFilteredOut()
        {
            var filter = new MethodNameFilter(nameof(MethodDependencyFilteredOutDependent.OrderedIndependent));
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyFilteredOutDependent), filter);
            var result = TestBuilder.ExecuteWorkItem(work);

            var resultChildren = result.Children.ToArray();
            var orderedResult = resultChildren.Single(x => x.Name == nameof(MethodDependencyFilteredOutDependent.OrderedIndependent));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultChildren, Has.Length.EqualTo(1));
                Assert.That(orderedResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(FixtureDependencyEvents.Events, Is.EqualTo([nameof(MethodDependencyFilteredOutDependent.OrderedIndependent)]));
            }
        }

        [Test]
        public void DependentTestIsNotRunnableIfDependencyAbsent()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyMissing));
            var result = TestBuilder.ExecuteWorkItem(work);

            var dependantResult = result.Children.Single(x => x.Name == nameof(MethodDependencyMissing.DependsOnMissingMethod));
            var expectedMsg = "Test dependency NotATestMethod can not be found. Please verify it was configured correctly and was not filtered out.";

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dependantResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(dependantResult.ResultState.Label, Is.EqualTo("Invalid"));
                Assert.That(dependantResult.Message, Does.Contain(expectedMsg));
                Assert.That(FixtureDependencyEvents.Events, Does.Not.Contain(nameof(MethodDependencyMissing.DependsOnMissingMethod)));
            }
        }

        [Test]
        public void CycleMarksAllTestsAsNotRunnable()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyCycle));
            var result = TestBuilder.ExecuteWorkItem(work);

            var aResult = result.Children.Single(x => x.Name == nameof(MethodDependencyCycle.A));
            var bResult = result.Children.Single(x => x.Name == nameof(MethodDependencyCycle.B));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(aResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(bResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(aResult.ResultState.Label, Is.EqualTo("Invalid"));
                Assert.That(bResult.ResultState.Label, Is.EqualTo("Invalid"));
                Assert.That(aResult.Message, Does.Contain("Circular or self-referential test dependency detected."));
                Assert.That(bResult.Message, Does.Contain("Circular or self-referential test dependency detected."));
                Assert.That(FixtureDependencyEvents.Events, Is.Empty);
            }
        }

        [Test]
        public void DependentTestReferencingCycleIsMarkedAsNotRunnable()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyCycle));
            var result = TestBuilder.ExecuteWorkItem(work);

            var referrerResult = result.Children.Single(x => x.Name == nameof(MethodDependencyCycle.Referrer));
            var aResult = result.Children.Single(x => x.Name == nameof(MethodDependencyCycle.A));
            var bResult = result.Children.Single(x => x.Name == nameof(MethodDependencyCycle.B));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(referrerResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(aResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(bResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(referrerResult.ResultState.Label, Is.EqualTo("Invalid"));
                Assert.That(referrerResult.Message, Does.Contain("Circular or self-referential test dependency detected."));
            }
        }

        [Test]
        public void SelfReferentialMethodMarksTestAsNotRunnable()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencySelfReferential));
            var result = TestBuilder.ExecuteWorkItem(work);

            var selfResult = result.Children.Single(x => x.Name == nameof(MethodDependencySelfReferential.Self));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(selfResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(selfResult.ResultState.Label, Is.EqualTo("Invalid"));
                Assert.That(selfResult.Message, Does.Contain("Circular or self-referential test dependency detected."));
            }
        }

        [Test]
        public void BaseClassReferenceMarksTestAsRunnable()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyOnBaseClass));
            var result = TestBuilder.ExecuteWorkItem(work);

            var selfResult = result.Children.Single(x => x.Name == nameof(MethodDependencyOnBaseClass.Self));
            var baseResult = result.Children.Single(x => x.Name == nameof(MethodDependencyOnBaseClass.BaseMethod));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(selfResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(baseResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
            }
        }

        [Test]
        public void DependencyOnMethodInAnotherFixtureMarksTestAsNotRunnable()
        {
            var suite = new TestSuite("dummy").Containing(typeof(MethodDependenciesBetweenClasses.FixtureA), typeof(MethodDependenciesBetweenClasses.FixtureB));
            var work = TestBuilder.CreateWorkItem(suite);
            var result = TestBuilder.ExecuteWorkItem(work);

            var resultFixtureA = result.Children.Single(x => x.Name == "MethodDependenciesBetweenClasses+FixtureA");
            var resultMethodA = resultFixtureA.Children.Single(x => x.Name == nameof(MethodDependenciesBetweenClasses.FixtureA.A_Self));

            var resultFixtureB = result.Children.Single(x => x.Name == "MethodDependenciesBetweenClasses+FixtureB");
            var resultMethodB = resultFixtureB.Children.Single(x => x.Name == nameof(MethodDependenciesBetweenClasses.FixtureB.B_Self));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultMethodA.ResultState.Status, Is.EqualTo(TestStatus.Passed));

                Assert.That(resultMethodB.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(resultMethodB.ResultState.Label, Is.EqualTo("Invalid"));
                Assert.That(resultMethodB.Message, Does.Contain("Test dependency A_Self can not be found. Please verify it was configured correctly and was not filtered out."));
            }
        }

        [Test]
        public void DependencyTargetWithOrderIsMarkedInvalid()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyOrderTarget));
            var result = TestBuilder.ExecuteWorkItem(work);

            var referrerResult = result.Children.Single(x => x.Name == nameof(MethodDependencyOrderTarget.Referrer));
            var targetResult = result.Children.Single(x => x.Name == nameof(MethodDependencyOrderTarget.Target));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(referrerResult.ResultState.Status, Is.EqualTo(TestStatus.Skipped));
                Assert.That(referrerResult.Message, Does.Contain("did not pass"));
                Assert.That(targetResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(targetResult.ResultState.Label, Is.EqualTo("Invalid"));
                Assert.That(targetResult.Message, Does.Contain("Test may not participate in both DependsOn and Order chains."));
            }
        }

        [Test]
        public void OrderAndDependsOnCoexistIndependently()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyOrderIndependent));
            var result = TestBuilder.ExecuteWorkItem(work);

            var dependencyAfter = result.Children.Single(x => x.Name == nameof(MethodDependencyOrderIndependent.After));
            var dependencyBefore = result.Children.Single(x => x.Name == nameof(MethodDependencyOrderIndependent.Before));
            var order = result.Children.Single(x => x.Name == nameof(MethodDependencyOrderIndependent.OrderedIndependent));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dependencyBefore.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(dependencyAfter.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(order.ResultState.Status, Is.EqualTo(TestStatus.Passed));
            }
        }

        [Test]
        public void ParallelConfiguredTestInvalidatesDependencyChain()
        {
            var fixture = TestBuilder.MakeFixture<MethodDependencyParallel>();
            var dispatcher = new ParallelWorkItemDispatcher(4);
            var context = new TestExecutionContext
            {
                Dispatcher = dispatcher
            };

            var work = TestBuilder.CreateWorkItem(fixture, context) as CompositeWorkItem;
            Assert.That(work, Is.Not.Null);

            dispatcher.Start(work);
            work.WaitForCompletion();

            var result = work.Result;
            var beforeResult = result.Children.Single(x => x.Name == nameof(MethodDependencyParallel.BeforeSlow));
            var afterResult = result.Children.Single(x => x.Name == nameof(MethodDependencyParallel.AfterParallelDependency));
            var independentResult = result.Children.Single(x => x.Name == nameof(MethodDependencyParallel.IndependentTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(afterResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(beforeResult.ResultState.Label, Is.EqualTo("Invalid"));
                Assert.That(afterResult.ResultState.Label, Is.EqualTo("Invalid"));
                Assert.That(beforeResult.Message, Does.Contain("Test dependency chains may not include tests configured for parallel execution."));
                Assert.That(afterResult.Message, Does.Contain("Test dependency chains may not include tests configured for parallel execution."));
                Assert.That(independentResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(FixtureDependencyEvents.Events, Does.Not.Contain(nameof(MethodDependencyParallel.BeforeSlow)));
                Assert.That(FixtureDependencyEvents.Events, Does.Not.Contain(nameof(MethodDependencyParallel.AfterParallelDependency)));
            }
        }

        [Test]
        public void DependentTestUsingDependsOnAndOrderIsMarkedInvalid()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependencyOrderReferrer));
            var result = TestBuilder.ExecuteWorkItem(work);

            var beforeResult = result.Children.Single(x => x.Name == nameof(MethodDependencyOrderReferrer.Before));
            var afterResult = result.Children.Single(x => x.Name == nameof(MethodDependencyOrderReferrer.After));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(afterResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(afterResult.ResultState.Label, Is.EqualTo("Invalid"));
                Assert.That(afterResult.Message, Does.Contain("Test may not participate in both DependsOn and Order chains."));
            }
        }

        [Test]
        public void ParameterizedTestDependsOnRegularTest()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodParameterizedTestDependsOnMethod));
            var result = TestBuilder.ExecuteWorkItem(work);

            const string parameterizedTestA = nameof(MethodParameterizedTestDependsOnMethod.ParameterizedTestA);

            var beforeResult = result.Children.Single(x => x.Name == parameterizedTestA);
            var afterResult = result.Children.Single(x => x.Name == nameof(MethodParameterizedTestDependsOnMethod.A));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(afterResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(FixtureDependencyEvents.Events, Is.EqualTo(["A", $"{parameterizedTestA}(1)", $"{parameterizedTestA}(2)"]));
            }
        }

        [Test]
        public void RegularTestDependsOnParameterizedTest()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependsOnParameterizedTest));
            var result = TestBuilder.ExecuteWorkItem(work);

            const string parameterizedTestA = nameof(MethodDependsOnParameterizedTest.ParameterizedTestA);

            var beforeResult = result.Children.Single(x => x.Name == parameterizedTestA);
            var afterResult = result.Children.Single(x => x.Name == nameof(MethodDependsOnParameterizedTest.A));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(afterResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(FixtureDependencyEvents.Events, Is.EqualTo([$"{parameterizedTestA}(1)", $"{parameterizedTestA}(2)", "A"]));
            }
        }

        [Test]
        public void RegularTestDependsOnFailingParameterizedTest()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependsOnParameterizedTestWithFailure));
            var result = TestBuilder.ExecuteWorkItem(work);

            const string parameterizedTestA = nameof(MethodDependsOnParameterizedTestWithFailure.ParameterizedTestA);

            var beforeResult = result.Children.Single(x => x.Name == parameterizedTestA);
            var afterResult = result.Children.Single(x => x.Name == nameof(MethodDependsOnParameterizedTestWithFailure.A));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeResult.ResultState.Status, Is.EqualTo(TestStatus.Failed));
                Assert.That(beforeResult.ResultState.Site, Is.EqualTo(FailureSite.Child));
                Assert.That(afterResult.ResultState.Status, Is.EqualTo(TestStatus.Skipped));
                Assert.That(afterResult.Message, Does.Contain($"Dependency on {parameterizedTestA} did not pass"));
                Assert.That(FixtureDependencyEvents.Events, Is.EqualTo([$"{parameterizedTestA}(1)", $"{parameterizedTestA}(2)"]));
            }
        }

        [Test]
        public void RegularTestDependsOnGenericParameterizedTest()
        {
            var work = TestBuilder.CreateWorkItem(typeof(MethodDependsOnGenericParameterizedTest));
            var result = TestBuilder.ExecuteWorkItem(work);

            const string parameterizedTestA = nameof(MethodDependsOnGenericParameterizedTest.ParameterizedTestA);

            var beforeResult = result.Children.Single(x => x.Name == parameterizedTestA);
            var afterResult = result.Children.Single(x => x.Name == nameof(MethodDependsOnGenericParameterizedTest.A));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(afterResult.ResultState.Status, Is.EqualTo(TestStatus.Passed));
                Assert.That(FixtureDependencyEvents.Events, Is.EqualTo([$"{parameterizedTestA}<Int32>(1)", $"{parameterizedTestA}<Int32>(2)", "A"]));
            }
        }
    }
}
