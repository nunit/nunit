// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Filters;
using NUnit.Framework.Tests.TestUtilities;
using NUnit.TestData.TestFixtureSourceData;

namespace NUnit.Framework.Tests.Attributes
{
    public class TestFixtureSourceTests
    {
        [TestCase(typeof(StaticField_SameClass))]
        [TestCase(typeof(StaticProperty_SameClass))]
        [TestCase(typeof(StaticMethod_SameClass))]
        [TestCase(typeof(StaticAsyncMethod_SameClass))]
        [TestCase(typeof(StaticAsyncEnumerableMethod_SameClass))]
        [TestCase(typeof(StaticAsyncEnumerableMethodReturningTask_SameClass))]
        [TestCase(typeof(StaticField_DifferentClass))]
        [TestCase(typeof(StaticProperty_DifferentClass))]
        [TestCase(typeof(StaticMethod_DifferentClass))]
        [TestCase(typeof(StaticProperty_InheritedClass))]
        [TestCase(typeof(IEnumerableSource))]
        [TestCase(typeof(SourceReturnsObjectArray))]
        [TestCase(typeof(SourceReturnsFixtureParameters))]
        [TestCase(typeof(ExtraTestFixtureAttributeIsIgnored))]
        [TestCase(typeof(TestFixtureMayUseMultipleSourceAttributes))]
        [TestCase(typeof(DerivedClassUsingBaseClassDataSource))]
        [TestCase(typeof(BaseClassUsingDerivedClassDataSource))]
        public void CheckArgument(Type type)
        {
            var result = TestBuilder.RunTestFixture(type);

            Assert.Multiple(() =>
            {
                Assert.That(result.HasChildren, Is.True);
                Assert.That(result.ResultState, Is.EqualTo(ResultState.Success));
            });
        }

        [TestCase(typeof(InstanceField_SameClass))]
        [TestCase(typeof(InstanceProperty_SameClass))]
        [TestCase(typeof(InstanceMethod_SameClass))]
        public void CheckNotRunnable(Type type)
        {
            var suite = TestBuilder.MakeFixture(type);

            Assert.Multiple(() =>
            {
                Assert.That(suite.Tests[0].RunState, Is.EqualTo(RunState.NotRunnable));
                Assert.That(suite.Tests[0].Properties.Get(PropertyNames.SkipReason), Is.EqualTo(TestFixtureSourceAttribute.MUST_BE_STATIC));
            });
            //var result = TestBuilder.RunTestSuite(suite, null);
            //Assert.That(result.ResultState, Is.EqualTo(ResultState.NotRunnable));
        }

        [Test]
        public void CanIgnoreIndividualFixtures()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(IndividualInstancesMayBeIgnored));

            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[0].RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[1].RunState, Is.EqualTo(RunState.Ignored));
                Assert.That(suite.Tests[1].Properties.Get(PropertyNames.SkipReason), Is.EqualTo("There must be a reason"));
                Assert.That(suite.Tests[2].RunState, Is.EqualTo(RunState.Runnable));
            });
        }

        [Test]
        public void CanSpecifyParametrizedTestFixturesWithParamsArgs()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(TestFixtureSourceMayUseParamsArguments));

            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[0].RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[1].RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[2].RunState, Is.EqualTo(RunState.Runnable));
            });
        }

        [Test]
        public void CanSpecifyParametrizedTestFixturesWithOptionalArgs()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(TestFixtureSourceMayUseOptionalArguments));

            Assert.That(suite.Tests, Has.Count.EqualTo(2));
            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[0].RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[1].RunState, Is.EqualTo(RunState.Runnable));
            });

            var result = TestBuilder.RunTest(suite);
            Assert.That(result.ResultState, Is.EqualTo(ResultState.Success));
        }

        [Test]
        public void CanSpecifyParametrizedTestFixturesWithOptionalAndParamsArgs()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(TestFixtureSourceMayUseOptionalAndParamsArguments));

            Assert.That(suite.Tests, Has.Count.EqualTo(3));
            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[0].RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[1].RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[2].RunState, Is.EqualTo(RunState.Runnable));
            });

            var result = TestBuilder.RunTest(suite);
            Assert.That(result.ResultState, Is.EqualTo(ResultState.Success));
        }

        [Test]
        public void CanWarnAboutParametrizedTestFixturesWithInvalidOptionalArgs()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(TestFixtureSourceInvalidValuesForOptionalArguments));

            Assert.That(suite.Tests, Has.Count.EqualTo(3));

            foreach (var fixture in suite.Tests)
            {
                Assert.That(fixture.RunState, Is.EqualTo(RunState.NotRunnable));
                Assert.That(fixture.Properties.Get(PropertyNames.SkipReason), Is.EqualTo("No suitable constructor was found"));
            }
        }

        [Test]
        public void CanMarkIndividualFixturesExplicit()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(IndividualInstancesMayBeExplicit));

            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[0].RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests[1].RunState, Is.EqualTo(RunState.Explicit));
                Assert.That(suite.Tests[1].Properties.Get(PropertyNames.SkipReason), Is.EqualTo("Runs long"));
                Assert.That(suite.Tests[2].RunState, Is.EqualTo(RunState.Explicit));
            });
        }

        [Test]
        public void CanSetCategoriesOnIndividualFixtures()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(IndividualInstancesMayHaveCategoriesAndProperties));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(suite.Properties[PropertyNames.Category], Is.EquivalentTo(new[] { "FromAttribute" }));
                Assert.That(suite.Tests[0].Properties[PropertyNames.Category], Is.Empty);
                Assert.That(suite.Tests[1].Properties[PropertyNames.Category], Is.EquivalentTo(new[] { "Regression", "Slow" }));
            }
        }

        [Test]
        public void CategoryFilterSelectsTestsInFixtureWithCategoryFromSource()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(IndividualInstancesMayHaveCategoriesAndProperties));
            var filter = new CategoryFilter("Regression");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(filter.Pass(suite.Tests[0].Tests[0]), Is.False);
                Assert.That(filter.Pass(suite.Tests[1].Tests[0]), Is.True);
            }
        }

        [Test]
        public void CanSetDescriptionOnIndividualFixtures()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(IndividualInstancesMayHaveCategoriesAndProperties));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(suite.Tests[0].Properties.Get(PropertyNames.Description), Is.Null);
                Assert.That(suite.Tests[2].Properties.Get(PropertyNames.Description), Is.EqualTo("Fixture description"));
            }
        }

        [Test]
        public void CanSetPropertiesOnIndividualFixtures()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(IndividualInstancesMayHaveCategoriesAndProperties));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(suite.Tests[3].Properties.Get("Owner"), Is.EqualTo("NUnit"));
                Assert.That(suite.Tests[3].Properties.Get("Priority"), Is.EqualTo(1));
                Assert.That(suite.Tests[3].Properties.Get("Weight"), Is.EqualTo(1.5));
            }
        }

        #region Test name tests

        private static IEnumerable<TestCaseData> IndividualInstanceNameTestDataSource()
        {
            var suite = (ParameterizedFixtureSuite)TestBuilder.MakeFixture(typeof(IndividualInstanceNameTestDataFixture));

            foreach (var testFixture in suite.Tests)
            {
                var expectedName = (string?)testFixture.Properties.Get("ExpectedTestName");
                Assert.That(expectedName, Is.Not.Null);

                yield return new TestCaseData((TestFixture)testFixture, expectedName)
                    .SetArgDisplayNames(expectedName); // SetArgDisplayNames (here) is purely cosmetic for the purposes of these tests
            }
        }

        [TestCaseSource(nameof(IndividualInstanceNameTestDataSource))]
        public static void IndividualInstanceName(TestFixture testFixture, string expectedName)
        {
            Assert.That(testFixture.Name, Is.EqualTo(expectedName));
        }

        [TestCaseSource(nameof(IndividualInstanceNameTestDataSource))]
        public static void IndividualInstanceFullName(TestFixture testFixture, string expectedName)
        {
            var expectedFullName = typeof(IndividualInstanceNameTestDataFixture).Namespace + "." + expectedName;
            Assert.That(testFixture.FullName, Is.EqualTo(expectedFullName));
        }

        #endregion

        [Test]
        public void Issue1118()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(Issue1118_Fixture));
            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.Tests, Has.Count.EqualTo(3));
                Assert.That(suite.TestCaseCount, Is.EqualTo(6));
            });
        }

        [Test]
        public void ParameterizedMethodSuiteFullNameIncludesFixtureArguments()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(Issue2363_Fixture));
            Assert.That(suite.Tests, Has.Count.EqualTo(Issue2363_FixtureSource.Environments.Length));

            foreach (var fixture in suite.Tests)
            {
                var methodSuite = fixture.Tests.OfType<ParameterizedMethodSuite>().Single();

                Assert.That(
                    methodSuite.FullName,
                    Is.EqualTo(fixture.FullName + "." + nameof(Issue2363_Fixture.ParameterizedTest)));
            }
        }

        [Test]
        public void TheoryMethodSuiteFullNameIncludesFixtureArguments()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(Issue2363_TheoryFixture));
            Assert.That(suite.Tests, Has.Count.EqualTo(Issue2363_FixtureSource.Environments.Length));

            using (Assert.EnterMultipleScope())
            {
                foreach (var fixture in suite.Tests)
                {
                    var methodSuite = fixture.Tests.OfType<ParameterizedMethodSuite>().Single();

                    Assert.That(methodSuite.TestType, Is.EqualTo("Theory"));
                    Assert.That(
                        methodSuite.FullName,
                        Is.EqualTo(fixture.FullName + "." + nameof(Issue2363_TheoryFixture.TheoryTest)));
                }
            }
        }

        [Test]
        public void ParameterizedMethodSuiteFullNameInNormalFixtureIsUnchanged()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(Issue2363_NormalFixture));
            var methodSuite = suite.Tests.OfType<ParameterizedMethodSuite>().Single();

            Assert.That(methodSuite.FullName,
                Is.EqualTo(typeof(Issue2363_NormalFixture).FullName + "." + nameof(Issue2363_NormalFixture.ParameterizedTest)));
        }

        [Test]
        public void ParameterizedMethodSuiteFullNameInInheritedMethodUsesFixtureType()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(Issue2363_DerivedFixture));
            var methodSuite = suite.Tests.OfType<ParameterizedMethodSuite>().Single();

            Assert.That(methodSuite.FullName,
                Is.EqualTo(typeof(Issue2363_DerivedFixture).FullName + "." + nameof(Issue2363_BaseFixture.InheritedParameterizedTest)));
        }

        [Test]
        public void ParameterizedMethodSuiteFullNameInGenericFixtureIncludesFixtureArguments()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(Issue2363_GenericFixture<>));

            Assert.That(suite.Tests, Has.Count.EqualTo(1));
            Assert.That(suite.Tests[0], Is.TypeOf<ParameterizedFixtureSuite>());

            var fixtures = suite.Tests[0].Tests;
            Assert.That(fixtures, Has.Count.EqualTo(Issue2363_FixtureSource.Environments.Length));

            using (Assert.EnterMultipleScope())
            {
                foreach (var fixture in fixtures)
                {
                    var methodSuite = fixture.Tests.OfType<ParameterizedMethodSuite>().Single();

                    Assert.That(
                        methodSuite.FullName,
                        Is.EqualTo(fixture.FullName + "." + nameof(Issue2363_GenericFixture<string>.ParameterizedTest)));
                }
            }
        }

        [Test]
        public void ParameterizedMethodSuiteFullNameInNestedFixtureIncludesFixtureArguments()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(Issue2363_OuterClass.NestedFixture));

            Assert.That(suite.Tests, Has.Count.EqualTo(Issue2363_FixtureSource.Environments.Length));

            using (Assert.EnterMultipleScope())
            {
                foreach (var fixture in suite.Tests)
                {
                    var methodSuite = fixture.Tests.OfType<ParameterizedMethodSuite>().Single();

                    Assert.That(
                        methodSuite.FullName,
                        Is.EqualTo(fixture.FullName + "." + nameof(Issue2363_OuterClass.NestedFixture.ParameterizedTest)));
                }
            }
        }

        [TestCase(typeof(Issue2363_Fixture))]
        [TestCase(typeof(Issue2363_GenericFixture<>))]
        [TestCase(typeof(Issue2363_OuterClass.NestedFixture))]
        public void ParameterizedMethodSuiteCopyKeepsFullName(Type fixtureType)
        {
            TestSuite suite = TestBuilder.MakeFixture(fixtureType);
            var methodSuites = GetDescendants(suite).OfType<ParameterizedMethodSuite>().ToList();

            // One parameterized method suite per fixture instance (one per environment).
            Assert.That(methodSuites, Has.Count.EqualTo(Issue2363_FixtureSource.Environments.Length));

            using (Assert.EnterMultipleScope())
            {
                foreach (var methodSuite in methodSuites)
                {
                    TestSuite copy = methodSuite.Copy(TestFilter.Empty);

                    Assert.That(copy.FullName, Is.EqualTo(methodSuite.FullName));
                }
            }
        }

        private static IEnumerable<ITest> GetDescendants(ITest test)
        {
            foreach (var child in test.Tests)
            {
                yield return child;

                foreach (var descendant in GetDescendants(child))
                    yield return descendant;
            }
        }

        [Test]
        public void NoNamespaceSourceWithTwoValues()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(NoNamespaceTestFixtureSourceWithTwoValues));
            Assert.Multiple(() =>
            {
                Assert.That(suite, Is.TypeOf<ParameterizedFixtureSuite>());
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite.TestCaseCount, Is.EqualTo(2));
                Assert.That(suite.Tests, Has.Count.EqualTo(2));
                Assert.That(suite.Tests, Is.All.TypeOf<TestFixture>());
            });
        }

        [Test]
        public void NoNamespaceSourceWithSingleValue()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(NoNamespaceTestFixtureSourceWithSingleValue));
            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite, Is.TypeOf<ParameterizedFixtureSuite>());
                Assert.That(suite.TestCaseCount, Is.EqualTo(1));
            });
            Assert.That(suite.Tests, Has.Count.EqualTo(1));
            Assert.Multiple(() =>
            {
                Assert.That(suite.Tests[0], Is.TypeOf<TestFixture>());
                Assert.That(suite.Tests[0].TestCaseCount, Is.EqualTo(1));
            });
            Assert.That(suite.Tests[0].Tests, Has.Count.EqualTo(1));
            Assert.That(suite.Tests[0].Tests[0], Is.TypeOf<TestMethod>());
        }

        [Test]
        public void CanRunGenericFixtureSourceWithProperTypeArgsProvided()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(GenericFixtureSourceWithProperArgsProvided<>));
            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite is ParameterizedFixtureSuite);
            });
            Assert.That(suite.Tests, Has.Count.EqualTo(1));
            Assert.Multiple(() =>
            {
                Assert.That(suite.Tests[0] is ParameterizedFixtureSuite);
                Assert.That(suite.Tests[0].Tests, Has.Count.EqualTo(GenericFixtureSource.SourceTypes.Length));
            });
        }

        [Test]
        public void CanRunGenericFixtureSourceWithProperTypeAndConstructorArgsProvided()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(GenericFixtureSourceWithTypeAndConstructorArgs<>));
            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite is ParameterizedFixtureSuite);
            });
            Assert.That(suite.Tests, Has.Count.EqualTo(1));
            Assert.Multiple(() =>
            {
                Assert.That(suite.Tests[0] is ParameterizedFixtureSuite);
                Assert.That(suite.Tests[0].Tests, Has.Count.EqualTo(GenericFixtureWithTypeAndConstructorArgsSource.Source.Length));
            });
        }

        [Test]
        public void CanRunGenericFixtureSourceWithConstructorArgsProvidedAndTypeArgsDeduced()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(GenericFixtureSourceWithConstructorArgs<>));
            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite is ParameterizedFixtureSuite);
            });
            Assert.That(suite.Tests, Has.Count.EqualTo(1));
            Assert.Multiple(() =>
            {
                Assert.That(suite.Tests[0] is ParameterizedFixtureSuite);
                Assert.That(suite.Tests[0].Tests, Has.Count.EqualTo(GenericFixtureWithConstructorArgsSource.Source.Length));
            });
        }

        [Test]
        public void CanRunGenericFixtureSourceWithExplicitTypeArgs()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(GenericFixtureSourceWithExplicitTypeArgs<>));
            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite is ParameterizedFixtureSuite);
            });
            Assert.That(suite.Tests, Has.Count.EqualTo(1));
            Assert.Multiple(() =>
            {
                Assert.That(suite.Tests[0] is ParameterizedFixtureSuite);
                Assert.That(suite.Tests[0].Tests, Has.Count.EqualTo(GenericFixtureSource.SourceValues.Length));
            });

            var result = TestBuilder.RunTest(suite);
            Assert.That(result.ResultState, Is.EqualTo(ResultState.Success));
        }

        [Test]
        public void ParallelizableAttributeOnFixtureSourceIsAppliedToTests()
        {
            TestSuite suite = TestBuilder.MakeFixture(typeof(TextFixtureSourceWithParallelizableAttribute));
            Assert.Multiple(() =>
            {
                Assert.That(suite.RunState, Is.EqualTo(RunState.Runnable));
                Assert.That(suite, Is.TypeOf<ParameterizedFixtureSuite>());
                Assert.That(suite.TestCaseCount, Is.EqualTo(3));
            });

            Assert.That(suite.Tests, Has.Count.EqualTo(3));
            Assert.Multiple(() =>
            {
                Assert.That(suite.Tests[0].Properties.Get(PropertyNames.ParallelScope), Is.EqualTo(ParallelScope.All));
                Assert.That(suite.Tests[1].Properties.Get(PropertyNames.ParallelScope), Is.EqualTo(ParallelScope.All));
                Assert.That(suite.Tests[2].Properties.Get(PropertyNames.ParallelScope), Is.EqualTo(ParallelScope.All));
            });
        }
    }
}
