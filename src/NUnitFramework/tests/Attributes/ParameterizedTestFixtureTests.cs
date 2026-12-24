// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Tests.TestUtilities;
using NUnit.TestData;

namespace NUnit.Framework.Tests.Attributes
{
    [TestFixture(45, 45, 90)]
    [TestFixture(null, null, null)]
    public class NullableParameterizedTestFixture
    {
        private readonly int? _one;
        private readonly int? _two;
        private readonly int? _expected;

        public NullableParameterizedTestFixture(int? one, int? two, int? expected)
        {
            _one = one;
            _two = two;
            _expected = expected;
        }

        [Test]
        public void TestAddition()
        {
            if (_one.HasValue && _two.HasValue && _expected.HasValue)
            {
                Assert.That(_one.Value + _two.Value, Is.EqualTo(_expected.Value));
            }
            else
            {
                Assert.That(_one, Is.Null);
                Assert.That(_two, Is.Null);
            }
        }
    }

    [TestFixture("hello", "hello", "goodbye")]
    [TestFixture("zip", "zip")]
    [TestFixture(42, 42, 99)]
    [TestFixture(null, null, "null test")]
    [TestFixture(default(string), default(string), "typed null test")]
    public class ParameterizedTestFixture
    {
        private readonly string? _eq1;
        private readonly string? _eq2;
        private readonly string? _neq;

        public ParameterizedTestFixture(string? eq1, string? eq2, string? neq)
        {
            _eq1 = eq1;
            _eq2 = eq2;
            _neq = neq;
        }

        public ParameterizedTestFixture(string? eq1, string? eq2)
            : this(eq1, eq2, null)
        {
        }

        public ParameterizedTestFixture(int eq1, int eq2, int neq)
        {
            _eq1 = eq1.ToString();
            _eq2 = eq2.ToString();
            _neq = neq.ToString();
        }

        [Test]
        public void TestEquality()
        {
            Assert.That(_eq2, Is.EqualTo(_eq1));
            if (_eq1 is not null && _eq2 is not null)
                Assert.That(_eq2.GetHashCode(), Is.EqualTo(_eq1.GetHashCode()));
        }

        [Test]
        public void TestInequality()
        {
            Assert.That(_neq, Is.Not.EqualTo(_eq1));
            if (_eq1 is not null && _neq is not null)
                Assert.That(_neq.GetHashCode(), Is.Not.EqualTo(_eq1.GetHashCode()));
        }
    }

    public class ParameterizedTestFixtureNamingTests
    {
        private TestSuite _fixture;

        [SetUp]
        public void MakeFixture()
        {
            _fixture = TestBuilder.MakeFixture(typeof(NUnit.TestData.ParameterizedTestFixture));
        }

        [Test]
        public void TopLevelSuiteIsNamedCorrectly()
        {
            Assert.That(_fixture.Name, Is.EqualTo("ParameterizedTestFixture"));
            Assert.That(_fixture.FullName, Is.EqualTo("NUnit.TestData.ParameterizedTestFixture"));
        }

        [Test]
        public void SuiteHasCorrectNumberOfInstances()
        {
            Assert.That(_fixture.Tests, Has.Count.EqualTo(2));
        }

        [Test]
        public void FixtureInstancesAreNamedCorrectly()
        {
            var names = new List<string>();
            var fullnames = new List<string>();
            foreach (Test test in _fixture.Tests)
            {
                names.Add(test.Name);
                fullnames.Add(test.FullName);
            }

            Assert.That(names, Is.EquivalentTo(new[]
            {
                "ParameterizedTestFixture(1)", "ParameterizedTestFixture(2)"
            }));
            Assert.That(fullnames, Is.EquivalentTo(new[]
            {
                "NUnit.TestData.ParameterizedTestFixture(1)", "NUnit.TestData.ParameterizedTestFixture(2)"
            }));
        }

        [Test]
        public void MethodWithoutParamsIsNamedCorrectly()
        {
            TestSuite instance = (TestSuite)_fixture.Tests[0];
            Test? method = TestFinder.Find("MethodWithoutParams", instance, false);
            Assert.That(method, Is.Not.Null);
            Assert.That(method.FullName, Is.EqualTo(instance.FullName + ".MethodWithoutParams"));
        }

        [Test]
        public void MethodWithParamsIsNamedCorrectly()
        {
            TestSuite instance = (TestSuite)_fixture.Tests[0];
            TestSuite? method = (TestSuite?)TestFinder.Find("MethodWithParams", instance, false);
            Assert.That(method, Is.Not.Null);

            Test testcase = (Test)method.Tests[0];
            Assert.That(testcase.Name, Is.EqualTo("MethodWithParams(10,20)"));
            Assert.That(testcase.FullName, Is.EqualTo(instance.FullName + ".MethodWithParams(10,20)"));
        }

        [Test]
        public void ParameterizedMethodSuiteFullNameIncludesTestFixtureArguments()
        {
            Assert.That(_fixture.Tests, Has.Count.EqualTo(2));

            using (Assert.EnterMultipleScope())
            {
                foreach (var instance in _fixture.Tests)
                {
                    var methodSuite = instance.Tests.OfType<ParameterizedMethodSuite>().Single();

                    Assert.That(
                        methodSuite.FullName,
                        Is.EqualTo(instance.FullName + "." + nameof(NUnit.TestData.ParameterizedTestFixture.MethodWithParams)));
                }
            }
        }
    }

    public class AnotherParameterizedTestFixtureNamingTests
    {
        private TestSuite _fixture;

        [OneTimeSetUp]
        public void MakeFixture()
        {
            _fixture = TestBuilder.MakeFixture(typeof(AnotherParameterizedTestFixture));
        }

        [Test]
        public void TopLevelSuiteIsNamedCorrectly()
        {
            Assert.That(_fixture.Name, Is.EqualTo(nameof(AnotherParameterizedTestFixture)));
            Assert.That(_fixture.FullName, Is.EqualTo($"NUnit.TestData.{nameof(AnotherParameterizedTestFixture)}"));
        }

        [Test]
        public void SuiteHasCorrectNumberOfInstances()
        {
            Assert.That(_fixture.Tests, Has.Count.EqualTo(2));
        }

        [Test]
        public void FixtureInstancesAreNamedCorrectly()
        {
            var names = new List<string>();
            var fullnames = new List<string>();
            foreach (Test test in _fixture.Tests)
            {
                names.Add(test.Name);
                fullnames.Add(test.FullName);
            }

            const string fixtureName1 = $"{nameof(AnotherParameterizedTestFixture)}({AnotherParameterizedTestFixture.DisplayParameterValue1})";
            const string fixtureName2 = $"{nameof(AnotherParameterizedTestFixture)}({AnotherParameterizedTestFixture.DisplayParameterValue2})";

            Assert.That(names, Is.EquivalentTo(new[] { fixtureName1, fixtureName2 }));
            Assert.That(fullnames, Is.EquivalentTo(new[] { $"NUnit.TestData.{fixtureName1}", $"NUnit.TestData.{fixtureName2}" }));
        }

        [Test]
        public void MethodWithParamsIsNamedCorrectly()
        {
            TestSuite instance = (TestSuite)_fixture.Tests[0];
            TestSuite? method = (TestSuite?)TestFinder.Find(nameof(AnotherParameterizedTestFixture.TestCase), instance, false);
            Assert.That(method, Is.Not.Null);

            const string testName = $"{nameof(AnotherParameterizedTestFixture.TestCase)}({AnotherParameterizedTestFixture.DisplayParameterValue2})";

            Test testcase = (Test)method.Tests[0];
            Assert.That(testcase.Name, Is.EqualTo(testName));
            Assert.That(testcase.FullName, Is.EqualTo($"{instance.FullName}.{testName}"));
        }
    }

    public class ParameterizedTestFixtureTests
    {
        [Test]
        public void CanSpecifyCategory()
        {
            Test fixture = TestBuilder.MakeFixture(typeof(NUnit.TestData.TestFixtureWithSingleCategory));
            Assert.That(fixture.Properties.Get(PropertyNames.Category), Is.EqualTo("XYZ"));
        }

        [Test]
        public void CanSpecifyMultipleCategories()
        {
            Test fixture = TestBuilder.MakeFixture(typeof(NUnit.TestData.TestFixtureWithMultipleCategories));
            Assert.That(fixture.Properties[PropertyNames.Category], Is.EqualTo(new[] { "X", "Y", "Z" }));
        }

        [Test]
        public void NullArgumentForOrdinaryValueTypeParameterDoesNotThrowNullReferenceException()
        {
            Test fixture = TestBuilder.MakeFixture(typeof(NUnit.TestData.TestFixtureWithNullArgumentForOrdinaryValueTypeParameter));
            Assert.That(fixture.RunState, Is.EqualTo(RunState.NotRunnable));
            Assert.That(fixture.Properties.Get(PropertyNames.SkipReason), Is.EqualTo("No suitable constructor was found"));
        }

        [Test]
        public void NullArgumentForGenericParameterDoesNotThrowNullReferenceException()
        {
            Test parameterizedFixture = TestBuilder.MakeFixture(typeof(NUnit.TestData.TestFixtureWithNullArgumentForGenericParameter<>));
            ITest fixture = parameterizedFixture.Tests.Single();

            Assert.That(fixture.RunState, Is.EqualTo(RunState.NotRunnable));
            Assert.That(fixture.Properties.Get(PropertyNames.SkipReason), Is.EqualTo(
                "Fixture type contains generic parameters. You must either provide Type arguments or specify constructor arguments that allow NUnit to deduce the Type arguments."));
        }

        [TestCase(typeof(GenericClassWith<>.NestedClassImplicitTextFixtureAttribute))]
        [TestCase(typeof(GenericClassWith<>.NestedClassExplicitTestFixtureAttribute))]
        public void GenericClassWithNestedClassTests(Type nestedClass)
        {
            var suiteBuilder = new Framework.Internal.Builders.DefaultSuiteBuilder();
            var typeInfo = new TypeWrapper(nestedClass);
            Assert.That(suiteBuilder.CanBuildFrom(typeInfo), Is.True,
                "Nested generic fixtures should be discoverable when the declaring type provides TestFixtureAttribute(s).");
            TestSuite parameterizedFixture = suiteBuilder.BuildFrom(typeInfo);

            Assert.That(parameterizedFixture.Tests, Has.Count.EqualTo(2));
            var fixturesByName = parameterizedFixture.Tests.ToDictionary(t => t.Name);

            string nestedClassName = nestedClass.Name;
            string successfulName = $"GenericClassWith<String>+{nestedClassName}";
            string unsuccessfulName = $"GenericClassWith<Int32>+{nestedClassName}";

            Assert.That(fixturesByName.Keys, Is.EquivalentTo([successfulName, unsuccessfulName]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(parameterizedFixture.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(fixturesByName[successfulName].RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(fixturesByName[unsuccessfulName].RunState, Is.EqualTo(RunState.Runnable));
            }

            ITestResult fixtureResult = TestBuilder.RunTest(parameterizedFixture);
            Assert.That(fixtureResult.ResultState, Is.EqualTo(ResultState.ChildFailure), "Overall result");

            var resultsByName = fixtureResult.Children.ToDictionary(r => r.Name);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultsByName[successfulName].ResultState, Is.EqualTo(ResultState.Success), successfulName);
                ITestResult testResult = resultsByName[unsuccessfulName];
                Assert.That(testResult.ResultState, Is.EqualTo(ResultState.ChildFailure), unsuccessfulName);
                Assert.That(testResult.Children.First().ResultState, Is.EqualTo(ResultState.Failure), "Test");
            }
        }

        [Test]
        public void GenericClassWithNestedGenericClassTests()
        {
            var suiteBuilder = new Framework.Internal.Builders.DefaultSuiteBuilder();
            var typeInfo = new TypeWrapper(typeof(GenericClassWith<>.NestedGenericClass<>));
            Assert.That(suiteBuilder.CanBuildFrom(typeInfo), Is.True,
                "Nested generic fixtures should be discoverable when the declaring type provides TestFixtureAttribute(s).");
            TestSuite parameterizedFixture = suiteBuilder.BuildFrom(typeInfo);

            Assert.That(parameterizedFixture.Tests, Has.Count.EqualTo(6));
            var fixturesByName = parameterizedFixture.Tests.ToDictionary(t => t.Name);

            // Test where TOuter is the same as TInner are successful, others are unsuccessful
            string[] successfulNames =
            [
                "GenericClassWith<String>+NestedGenericClass<String>(\"42\")",
                "GenericClassWith<Int32>+NestedGenericClass<Int32>(42)",
            ];
            string[] unsuccessfulNames =
            [
                "GenericClassWith<String>+NestedGenericClass<Int32>(42)",
                "GenericClassWith<String>+NestedGenericClass<Int64>(42)",
                "GenericClassWith<Int32>+NestedGenericClass<String>(\"42\")",
                "GenericClassWith<Int32>+NestedGenericClass<Int64>(42)",
            ];

            Assert.That(fixturesByName.Keys, Is.EquivalentTo([.. successfulNames, .. unsuccessfulNames]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(parameterizedFixture.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(parameterizedFixture.Tests.Select(x => x.RunState), Has.All.EqualTo(RunState.Runnable));
            }

            ITestResult fixtureResult = TestBuilder.RunTest(parameterizedFixture);
            Assert.That(fixtureResult.ResultState, Is.EqualTo(ResultState.ChildFailure), "Overall result");

            var resultsByName = fixtureResult.Children.ToDictionary(r => r.Name);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(successfulNames.Select(name => resultsByName[name].ResultState), Has.All.EqualTo(ResultState.Success));
                foreach (var name in unsuccessfulNames)
                {
                    ITestResult testResult = resultsByName[name];
                    Assert.That(testResult.ResultState, Is.EqualTo(ResultState.ChildFailure), name);
                    Assert.That(testResult.Children.First().ResultState, Is.EqualTo(ResultState.Failure), "Test");
                }
            }
        }

        [Test]
        public void GenericClassWithNestedGenericClassWithoutParameters()
        {
            var suiteBuilder = new Framework.Internal.Builders.DefaultSuiteBuilder();
            var typeInfo = new TypeWrapper(typeof(GenericClassWith<>.NestedGenericClassWithoutParameters<>));
            Assert.That(suiteBuilder.CanBuildFrom(typeInfo), Is.False,
                "Nested generic fixtures requires their own TestFixtureAttribute(s).");
        }

        [TestCase(typeof(GenericClassWithoutParameters<>))]
        [TestCase(typeof(GenericClassWithoutParameters<>.NestedGenericClass<>))]
        public void GenericClassWithoutParameters(Type nestedClass)
        {
            var suiteBuilder = new Framework.Internal.Builders.DefaultSuiteBuilder();
            var typeInfo = new TypeWrapper(nestedClass);
            Assert.That(suiteBuilder.CanBuildFrom(typeInfo), Is.False,
                "Generic fixtures requires TestFixtureAttribute(s) on outer class.");
        }

        [TestCase(typeof(GenericBaseClass<>.NestedGenericClass<>), 2 * 2)]
        [TestCase(typeof(NonGenericBaseClass.NestedGenericClass<>), 1 * 2)]
        public void AbstractBaseClassWithNestedGenericClass(Type nestedClass, int numberOfTests)
        {
            var suiteBuilder = new Framework.Internal.Builders.DefaultSuiteBuilder();
            var typeInfo = new TypeWrapper(nestedClass);
            Assert.That(suiteBuilder.CanBuildFrom(typeInfo), Is.True,
                "Outer class abstractness is irrelevant.");
            TestSuite parameterizedFixture = suiteBuilder.BuildFrom(typeInfo);

            Assert.That(parameterizedFixture.Tests, Has.Count.EqualTo(numberOfTests));
        }

        [Test]
        public void NonGenericClassWithNestedGenericClassTests()
        {
            var suiteBuilder = new Framework.Internal.Builders.DefaultSuiteBuilder();
            var typeInfo = new TypeWrapper(typeof(NonGenericClassWith.NestedGenericClass<>));
            Assert.That(suiteBuilder.CanBuildFrom(typeInfo), Is.True,
                "Nested generic fixtures should be discoverable when the declaring type provides TestFixtureAttribute(s).");
            TestSuite parameterizedFixture = suiteBuilder.BuildFrom(typeInfo);

            // TestSourceAttribute wraps all tests in a ParameterizedFixtureSuite
            Assert.That(parameterizedFixture.Tests, Has.Count.EqualTo(1));

            IList<ITest> tests = parameterizedFixture.Tests[0].Tests;
            Assert.That(tests, Has.Count.EqualTo(3));
            var fixturesByName = tests.ToDictionary(t => t.Name);

            // Test where TInner is a class are successful, others are unsuccessful
            const string successfulName = "NonGenericClassWith+NestedGenericClass<String>(\"42\")";
            string[] unsuccessfulNames =
            [
                "NonGenericClassWith+NestedGenericClass<Int32>(42)",
                "NonGenericClassWith+NestedGenericClass<Int64>(42)",
            ];

            Assert.That(fixturesByName.Keys, Is.EquivalentTo([successfulName, .. unsuccessfulNames]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(parameterizedFixture.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(tests.Select(x => x.RunState), Has.All.EqualTo(RunState.Runnable));
            }

            ITestResult fixtureResult = TestBuilder.RunTest(parameterizedFixture);
            Assert.That(fixtureResult.ResultState, Is.EqualTo(ResultState.ChildFailure), "Overall result");

            var resultsByName = fixtureResult.Children.SelectMany(x => x.Children).ToDictionary(r => r.Name);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(resultsByName[successfulName].ResultState, Is.EqualTo(ResultState.Success), successfulName);
                foreach (var name in unsuccessfulNames)
                {
                    ITestResult testResult = resultsByName[name];
                    Assert.That(testResult.ResultState, Is.EqualTo(ResultState.ChildFailure), name);
                    Assert.That(testResult.Children.First().ResultState, Is.EqualTo(ResultState.Failure), "Test");
                }
            }
        }
    }

    [TestFixture(typeof(int))]
    [TestFixture(typeof(string))]
    public class ParameterizedTestFixtureWithTypeAsArgument
    {
        private readonly Type _someType;

        public ParameterizedTestFixtureWithTypeAsArgument(Type someType)
        {
            _someType = someType;
        }

        [Test]
        public void MakeSureTypeIsInSystemNamespace()
        {
            Assert.That(_someType.Namespace, Is.EqualTo("System"));
        }
    }

    [TestFixture("Zero")]
    [TestFixture("One", 1)]
    [TestFixture("Many", 1, 2, 3, 4)]
    [TestFixture(1.5, 8.2)]
    [TestFixtureSource(nameof(SourceData))]
    public class ParameterizedTestFixtureWithParamsArgument
    {
        private static IEnumerable SourceData()
        {
            yield return new object[] { "Many", 1, 2, 3, 4 };
            yield return new object[] { new double[] { 1.5, 8.2 } };
        }

        public ParameterizedTestFixtureWithParamsArgument(string name, params int[] parameterValues)
        {
            Name = name;
            ParameterValues = parameterValues;
        }

        public ParameterizedTestFixtureWithParamsArgument(params double[] parameterDoubleValues)
        {
            ParameterDoubleValues = parameterDoubleValues;
        }

        public string? Name { get; }
        public int[]? ParameterValues { get; }
        public double[]? ParameterDoubleValues { get; }

        [Test]
        public void CheckParametersPassedInAsExpected()
        {
            if (Name == "Zero")
            {
                Assert.That(ParameterValues, Is.Empty);
            }
            else if (Name == "One")
            {
                Assert.That(ParameterValues, Is.EqualTo(new[] { 1 }));
            }
            else if (Name == "Many")
            {
                Assert.That(ParameterValues, Is.EqualTo(new[] { 1, 2, 3, 4 }));
            }
            else if (Name is null)
            {
                Assert.That(ParameterDoubleValues, Is.EqualTo(new object[] { 1.5, 8.2 }));
            }
        }
    }
}
