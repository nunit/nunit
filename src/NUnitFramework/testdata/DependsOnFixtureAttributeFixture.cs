// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using NUnit.Framework;

namespace NUnit.TestData
{
    public static class FixtureDependencyEvents
    {
        private static readonly object SyncRoot = new();

        public static List<string> Events { get; } = [];

        public static void Reset()
        {
            lock (SyncRoot)
                Events.Clear();
        }

        public static void Record() => Record(TestContext.CurrentContext.Test.Name);

        private static void Record(string value)
        {
            lock (SyncRoot)
                Events.Add(value);
        }
    }

    public class FixtureDependencyBase
    {
    }

    #region Basic Functionality
    [TestFixture]
    public class FixtureDependencyBefore
    {
        [Test]
        public void BeforeTest()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencyBefore))]
    public class FixtureDependencyAfter
    {
        [Test]
        public void AfterTest()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    public class FixtureDependencyBeforeFailing
    {
        [Test]
        public void BeforeFailingTest()
        {
            Assert.Fail("Intentional failure for dependency behavior testing");
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencyBeforeFailing))]
    public class FixtureDependencyAfterFailing
    {
        [Test]
        public void AfterFailingDependencyTest()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencyBeforeFailing))]
    public class FixtureDependencyAfterFailingParameterized
    {
        [TestCase(1)]
        [TestCase(2)]
        public void AfterFailingDependencyCase(int value)
        {
            Assert.That(value, Is.Positive);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencyBeforeFailing), AllowFailure = true)]
    public class FixtureDependencyAfterFailingAllowed
    {
        [Test]
        public void AfterFailingDependencyAllowedTest()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    public class ForkingDependencyRoot
    {
        [Test]
        public void RootTest()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(ForkingDependencyRoot))]
    public class ForkingDependencyNodeA
    {
        [Test]
        public void NodeATest()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(ForkingDependencyRoot))]
    public class ForkingDependencyNodeB
    {
        [Test]
        public void NodeBTest()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(MethodDependencyOrdered))]
    public class FixtureDependsOnFixtureWithInternalMethodDependencies
    {
        [Test]
        public void AfterTest()
        {
            FixtureDependencyEvents.Record();
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    public class FixtureDependencyFilteredOutDependentBefore
    {
        [Test]
        public void BeforeTest()
        {
            FixtureDependencyEvents.Record();
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencyFilteredOutDependentBefore))]
    public class FixtureDependencyFilteredOutDependentAfter
    {
        [Test]
        public void AfterTest()
        {
            FixtureDependencyEvents.Record();
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    public class FixtureDependencyFilteredOutIndependent
    {
        [Test]
        public void IndependentTest()
        {
            FixtureDependencyEvents.Record();
            Assert.That(true, Is.True);
        }
    }
    #endregion

    #region Referential Integrity
    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencyCycleB))]
    public class FixtureDependencyCycleA
    {
        [Test]
        public void A()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencyCycleA))]
    public class FixtureDependencyCycleB
    {
        [Test]
        public void B()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencyCycleA))]
    public class FixtureDependencyCycleReferrer
    {
        [Test]
        public void C()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencySelfReferential))]
    public class FixtureDependencySelfReferential
    {
        [Test]
        public void B()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencyBase))]
    public class FixtureDependencySelfReferentialBase : FixtureDependencyBase
    {
        [Test]
        public void B()
        {
            Assert.That(true, Is.True);
        }
    }
    #endregion

    #region Feature Compatibility
    [TestFixture]
    public class FixtureDependencyOrderBefore
    {
        [Test]
        public void Before()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencyOrderBefore))]
#pragma warning disable CS0618 // Type or member is obsolete
    [Order(1)]
#pragma warning restore CS0618 // Type or member is obsolete
    public class FixtureDependencyOrderAfter
    {
        [Test]
        public void After()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
#pragma warning disable CS0618 // Type or member is obsolete
    [Order(2)]
#pragma warning restore CS0618 // Type or member is obsolete
    public class FixtureDependencyOrderTarget
    {
        [Test]
        public void Target()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(FixtureDependencyOrderTarget))]
    public class FixtureDependencyOrderReferrer
    {
        [Test]
        public void Referrer()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [Parallelizable(ParallelScope.All)]
    public class FixtureDependencyParallelBeforeSlow
    {
        [Test]
        public void BeforeSlowTest()
        {
            Thread.Sleep(150);
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [Parallelizable(ParallelScope.All)]
    [DependsOnFixture(typeof(FixtureDependencyParallelBeforeSlow))]
    public class FixtureDependencyParallelAfter
    {
        [Test]
        public void AfterParallelDependency()
        {
            Assert.That(true, Is.True);
        }
    }

    [TestFixture]
    [Parallelizable(ParallelScope.All)]
    public class FixtureDependencyParallelIndependent
    {
        [Test]
        public void IndependentTest()
        {
            Assert.That(true, Is.True);
        }
    }

    #endregion

    #region Queued Dispatch
    // Non-parallel chains run by a dispatcher that only queues work items.
    // The dependencies sleep, so a dependent that does not wait would start first.

    [TestFixture]
    public class QueuedDependencyBeforeSlow
    {
        [Test]
        public void QueuedBeforeSlowTest()
        {
            Thread.Sleep(150);
            FixtureDependencyEvents.Record();
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(QueuedDependencyBeforeSlow))]
    public class QueuedDependencyAfter
    {
        [Test]
        public void QueuedAfterTest()
        {
            FixtureDependencyEvents.Record();
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(QueuedDependencyAfter))]
    public class QueuedDependencyAfterAfter
    {
        [Test]
        public void QueuedAfterAfterTest()
        {
            FixtureDependencyEvents.Record();
        }
    }

    [TestFixture]
    public class QueuedDependencyBeforeSlowFailing
    {
        [Test]
        public void QueuedBeforeSlowFailingTest()
        {
            Thread.Sleep(150);
            FixtureDependencyEvents.Record();
            Assert.Fail("Intentional failure for dependency behavior testing");
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(QueuedDependencyBeforeSlowFailing))]
    public class QueuedDependencyAfterFailing
    {
        [Test]
        public void QueuedAfterFailingTest()
        {
            FixtureDependencyEvents.Record();
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(QueuedDependencyAfterFailing))]
    public class QueuedDependencyAfterSkipped
    {
        [Test]
        public void QueuedAfterSkippedTest()
        {
            FixtureDependencyEvents.Record();
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(QueuedDependencyBeforeSlowFailing), AllowFailure = true)]
    public class QueuedDependencyAfterFailingAllowed
    {
        [Test]
        public void QueuedAfterFailingAllowedTest()
        {
            FixtureDependencyEvents.Record();
        }
    }

    [TestFixture]
    public class QueuedDependencyBeforeBlocking
    {
        public static ManualResetEventSlim Started { get; } = new();

        public static ManualResetEventSlim Release { get; } = new();

        public static void Reset()
        {
            Started.Reset();
            Release.Reset();
        }

        [Test]
        public void QueuedBeforeBlockingTest()
        {
            Started.Set();

            // Bounded, so a broken test can not block the run forever.
            Release.Wait(TimeSpan.FromSeconds(10));
            FixtureDependencyEvents.Record();
        }
    }

    [TestFixture]
    [DependsOnFixture(typeof(QueuedDependencyBeforeBlocking))]
    public class QueuedDependencyAfterBlocking
    {
        [Test]
        public void QueuedAfterBlockingTest()
        {
            FixtureDependencyEvents.Record();
        }
    }

    // Methods used to build long dependency chains in code.
    [TestFixture]
    public class QueuedDependencyChain
    {
        public static int RecordedStackDepth { get; set; }

        [Test]
        public void PassingLink()
        {
        }

        [Test]
        public void FailingLink()
        {
            Assert.Fail("Intentional failure for dependency behavior testing");
        }

        [Test]
        public void RecordStackDepth()
        {
            RecordedStackDepth = new StackTrace().FrameCount;
        }
    }

    // The dependency runs on the STA worker, its dependent is then started from there.
    [TestFixture]
    public class QueuedDependencyOtherWorker
    {
        public static string? DependentThreadName { get; set; }

        public static string? DependentWorkerId { get; set; }

        [Test]
        [NonParallelizable]
        [Apartment(ApartmentState.STA)]
        public void StaDependency()
        {
        }

        [Test]
        [DependsOnTest(nameof(StaDependency))]
        public void Dependent()
        {
            DependentThreadName = Thread.CurrentThread.Name;
            DependentWorkerId = TestContext.CurrentContext.WorkerId;
        }
    }

    [TestFixture]
    [Parallelizable(ParallelScope.All)]
    public class QueuedDependencyParallelIndependent
    {
        [Test]
        public void QueuedParallelIndependentTest()
        {
            FixtureDependencyEvents.Record();
        }
    }

    #endregion
}
