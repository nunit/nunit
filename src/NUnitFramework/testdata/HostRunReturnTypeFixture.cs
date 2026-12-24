// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework;

namespace NUnit.TestData.HostRunReturnTypeFixture
{
    // A return type that only these tests use, so a host registered for it can't affect tests running in parallel.
    public sealed class HostCoroutine : IEnumerator
    {
        public static int Created;

        public HostCoroutine() => Created++;

        public object? Current => null;

        public bool MoveNext() => false;

        public void Reset()
        {
        }
    }

    [TestFixture]
    public class CoroutineTests
    {
        public static readonly int[] Source = { 1, 2 };

        [Test]
        public HostCoroutine PlainTest() => new();

        [TestCase(1)]
        [TestCase(2)]
        public HostCoroutine ParameterizedTest(int i) => new();

        [TestCaseSource(nameof(Source))]
        public HostCoroutine SourceTest(int i) => new();

        [Test]
        public HostCoroutine CombinatorialTest([Values(1, 2)] int i) => new();

        [DatapointSource]
        public static readonly int[] Datapoints = { 3 };

        [Theory]
        public HostCoroutine TheoryTest(int i) => new();

        [TestCase(1, 2)]
        public HostCoroutine TooManyArguments(int i) => new();

        [Test, Ignore("Ignored on purpose")]
        public HostCoroutine IgnoredTest() => new();

        [Test]
        public int ReturnsInt() => 1;

        [Test]
        public void VoidTest()
        {
        }

        [Test]
        public Task TaskTest() => Task.CompletedTask;

        [Test]
        public Task<int> TaskOfIntTest() => Task.FromResult(1);
    }

    [TestFixture]
    public class CoroutineSetUpFixture
    {
        [OneTimeSetUp]
        public HostCoroutine OneTimeSetUp() => new();

        [SetUp]
        public HostCoroutine SetUp() => new();

        [TearDown]
        public HostCoroutine TearDown() => new();

        [OneTimeTearDown]
        public HostCoroutine OneTimeTearDown() => new();

        [Test]
        public void VoidTest()
        {
        }
    }

    [TestFixture]
    public class IntSetUpFixture
    {
        [SetUp]
        public int SetUp() => 1;

        [Test]
        public void VoidTest()
        {
        }
    }

    [TestFixture]
    public class ExpectedResultTests
    {
        public static int Invocations;

        [TestCase(ExpectedResult = null)]
        public HostCoroutine? ReturnsNull()
        {
            Invocations++;
            return null;
        }
    }
}

namespace NUnit.TestData.HostRunReturnTypeFixture.SetUpFixtureCase
{
    [SetUpFixture]
    public class CoroutineNamespaceSetUp
    {
        [OneTimeSetUp]
        public HostCoroutine OneTimeSetUp() => new();

        [OneTimeTearDown]
        public HostCoroutine OneTimeTearDown() => new();
    }

    [TestFixture]
    public class TestsUnderSetUpFixture
    {
        [Test]
        public void VoidTest()
        {
        }
    }
}
