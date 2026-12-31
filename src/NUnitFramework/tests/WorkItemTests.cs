// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Execution;
using NUnit.Framework.Tests.TestUtilities;

namespace NUnit.Framework.Tests
{
    public class WorkItemTests
    {
        private WorkItem _workItem;
        private TestExecutionContext _context;

        [SetUp]
        public void CreateWorkItems()
        {
            var test = TestBuilder.MakeTestCase(typeof(DummyFixture), nameof(DummyFixture.DummyTest));

            _context = new TestExecutionContext();

            _workItem = TestBuilder.CreateWorkItem(test, _context);
        }

        [TearDown]
        public void DisposeWorkItems()
        {
            _workItem.Dispose();
        }

        [Test]
        public void ConstructWorkItem()
        {
            Assert.Multiple(() =>
            {
                Assert.That(_workItem, Is.TypeOf<SimpleWorkItem>());
                Assert.That(_workItem.Test.Name, Is.EqualTo("DummyTest"));
                Assert.That(_workItem.State, Is.EqualTo(WorkItemState.Ready));
            });
        }

        [Test]
        public void ExecuteWorkItem()
        {
            _workItem.Execute();

            Assert.Multiple(() =>
            {
                Assert.That(_workItem.State, Is.EqualTo(WorkItemState.Complete));
                Assert.That(_context.CurrentResult.ResultState, Is.EqualTo(ResultState.Success));
                Assert.That(_context.ExecutionStatus, Is.EqualTo(TestExecutionStatus.Running));
            });
        }

        [Test]
        public void ParentlessMethodIsRejectedEvenWithoutSetUpOrTearDown()
        {
            var test = new TestMethod(new MethodWrapper(typeof(DummyFixture), nameof(DummyFixture.DummyTest)));

            var result = TestBuilder.RunTest(test);

            Assert.That(result.ResultState, Is.EqualTo(ResultState.Error));
            Assert.That(result.Message, Does.Contain(nameof(InvalidOperationException)).And.Contain("parent TestFixture"));
        }

        [Test]
        public void CanStopRun()
        {
            _context.ExecutionStatus = TestExecutionStatus.StopRequested;
            _workItem.Execute();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(_workItem.State, Is.EqualTo(WorkItemState.Complete));
                Assert.That(_context.CurrentResult.ResultState, Is.EqualTo(ResultState.Cancelled));
                Assert.That(_context.ExecutionStatus, Is.EqualTo(TestExecutionStatus.StopRequested));
            }
        }

        // Use static for simplicity
        private static class DummyFixture
        {
            private static readonly int Delay = 0;

            public static void DummyTest()
            {
                if (Delay > 0)
                    Thread.Sleep(Delay);
            }
        }

        [TestCaseSource(nameof(GetTargetApartmentTestData))]
        public void GetsTargetApartmentFromParentTests(Test test, ApartmentState expected)
        {
            var work = new FakeWorkItem(test, TestFilter.Empty);

            Assert.That(work.TargetApartment, Is.EqualTo(expected));
        }

        [TestCaseSource(nameof(GetTargetApartmentTestData))]
        public void GetsTargetApartmentFromParentTestsInWrappedTests(Test test, ApartmentState expected)
        {
            var work = new FakeWorkItem(test, TestFilter.Empty);
            var wrapped = new FakeWorkItem(work);

            Assert.That(wrapped.TargetApartment, Is.EqualTo(expected));
        }

        private static IEnumerable<TestCaseData> GetTargetApartmentTestData()
        {
            yield return new TestCaseData(CreateFakeTests(ApartmentState.Unknown, ApartmentState.Unknown, ApartmentState.Unknown), ApartmentState.Unknown);
            yield return new TestCaseData(CreateFakeTests(ApartmentState.Unknown, ApartmentState.Unknown, ApartmentState.STA), ApartmentState.STA);
            yield return new TestCaseData(CreateFakeTests(ApartmentState.Unknown, ApartmentState.STA, ApartmentState.Unknown), ApartmentState.STA);
            yield return new TestCaseData(CreateFakeTests(ApartmentState.STA, ApartmentState.Unknown, ApartmentState.Unknown), ApartmentState.STA);
            yield return new TestCaseData(CreateFakeTests(ApartmentState.Unknown, ApartmentState.Unknown, ApartmentState.MTA), ApartmentState.MTA);
            yield return new TestCaseData(CreateFakeTests(ApartmentState.Unknown, ApartmentState.MTA, ApartmentState.Unknown), ApartmentState.MTA);
            yield return new TestCaseData(CreateFakeTests(ApartmentState.MTA, ApartmentState.Unknown, ApartmentState.Unknown), ApartmentState.MTA);
            yield return new TestCaseData(CreateFakeTests(ApartmentState.STA, ApartmentState.MTA, ApartmentState.Unknown), ApartmentState.MTA);
            yield return new TestCaseData(CreateFakeTests(ApartmentState.MTA, ApartmentState.STA, ApartmentState.Unknown), ApartmentState.STA);
        }

        private static ITest CreateFakeTests(ApartmentState assemblyApartment, ApartmentState fixtureApartment, ApartmentState methodApartment) =>
            new FakeTest("Method", methodApartment)
            {
                Parent = new FakeTest("Fixture", fixtureApartment)
                {
                    Parent = new FakeTest("Assembly", assemblyApartment)
                }
            };

        private class FakeTest : Test
        {
            public FakeTest(string name, ApartmentState apartmentState) : base(name)
            {
                if (apartmentState != ApartmentState.Unknown)
                    Properties.Add(PropertyNames.ApartmentState, apartmentState);
            }

            public override object[] Arguments => throw new System.NotImplementedException();

            public override string XmlElementName => "MockTest";

            public override bool HasChildren => Tests.Count > 0;

            public override IList<ITest> Tests => new List<ITest>();

            public override TNode AddToXml(TNode parentNode, bool recursive)
            {
                throw new System.NotImplementedException();
            }

            public override TestResult MakeTestResult() => new FakeTestResult(this);
        }

        private class FakeTestResult : TestResult
        {
            public FakeTestResult(ITest test) : base(test)
            {
            }

            public override int TotalCount => 1;

            public override int PassCount => 1;

            public override int FailCount => 0;

            public override int WarningCount => 0;

            public override int SkipCount => 0;

            public override int InconclusiveCount => 0;

            public override bool HasChildren => false;

            public override IEnumerable<ITestResult> Children => Enumerable.Empty<ITestResult>();

            protected internal override TestResult CalculateDeltaResult(TestResult previous, Exception? exception)
            {
                FakeTestResult deltaResult = new FakeTestResult(Test)
                {
                    StartTime = StartTime,
                    EndTime = EndTime,
                    Duration = Duration
                };

                CalculateDeltaResult(deltaResult, previous, exception);

                return deltaResult;
            }

            public override TestResult Clone()
            {
                return new FakeTestResult(Test);
            }
        }

        private class FakeWorkItem : WorkItem
        {
            public FakeWorkItem(WorkItem wrappedItem) : base(wrappedItem)
            {
            }

            public FakeWorkItem(Test test, ITestFilter filter) : base(test, filter)
            {
            }

            protected override void PerformWork()
            {
                throw new System.NotImplementedException();
            }
        }
    }
}
