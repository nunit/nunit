// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Tests.TestUtilities;
using NUnit.TestData.TestCaseAttributeFixture;

namespace NUnit.Framework.Tests.Attributes
{
    [TestFixture]
    public class TestCaseAttributeTests
    {
        [TestCase(12, 3, 4)]
        [TestCase(12, 2, 6)]
        [TestCase(12, 4, 3)]
        public void IntegerDivisionWithResultPassedToTest(int n, int d, int q)
        {
            Assert.That(n / d, Is.EqualTo(q));
        }

        [TestCase(12, 3, ExpectedResult = 4)]
        [TestCase(12, 2, ExpectedResult = 6)]
        [TestCase(12, 4, ExpectedResult = 3)]
        public int IntegerDivisionWithResultCheckedByNUnit(int n, int d)
        {
            return n / d;
        }

        [TestCase(2, 2, ExpectedResult = 4)]
        public double CanConvertIntToDouble(double x, double y)
        {
            return x + y;
        }

        [TestCase("2.2", "3.3", ExpectedResult = 5.5)]
        public decimal CanConvertStringToDecimal(decimal x, decimal y)
        {
            return x + y;
        }

        [TestCase(2.2, 3.3, ExpectedResult = 5.5)]
        public decimal CanConvertDoubleToDecimal(decimal x, decimal y)
        {
            return x + y;
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public decimal CanConvertIntToDecimal(decimal x, decimal y)
        {
            return x + y;
        }

#pragma warning disable NUnit1001 // The value of the argument cannot be assigned to the parameter
#pragma warning disable NUnit1005 // The type of the value specified via ExpectedResult cannot match the method's return type
        [TestCase(5, 2, ExpectedResult = 7)]
        [TestCase(0x00FFFFFF, 0, ExpectedResult = 0x00FFFFFF)]
        public uint CanConvertIntToUInt(uint x, uint y)
        {
            return x + y;
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public ushort CanConvertIntToUShort(ushort x, ushort y)
        {
            return (ushort)(x + y);
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public ulong CanConvertIntToULong(ulong x, ulong y)
        {
            return x + y;
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public nuint CanConvertIntToNUInt(nuint x, nuint y)
        {
            return x + y;
        }

        [TestCase(0x00FFFFFF, TestName = "{m}(Clear)", ExpectedResult = 0x00FFFFFF)]
        [TestCase(0xFFFFFFFF, TestName = "{m}(White)", ExpectedResult = 0xFFFFFFFF)]
        public uint CanConvertHexIntAndUInt(uint stopColor)
        {
            return stopColor;
        }
#pragma warning restore NUnit1005
#pragma warning restore NUnit1001

        [TestCase(5, 2, ExpectedResult = 7)]
        public short CanConvertSmallIntsToShort(short x, short y)
        {
            return (short)(x + y);
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public byte CanConvertSmallIntsToByte(byte x, byte y)
        {
            return (byte)(x + y);
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public sbyte CanConvertSmallIntsToSByte(sbyte x, sbyte y)
        {
            return (sbyte)(x + y);
        }

        [TestCase(nameof(TestCaseAttributeFixture.MethodCausesConversionOverflow), RunState.NotRunnable)]
        [TestCase(nameof(TestCaseAttributeFixture.MethodCausesUIntConversionOverflow), RunState.NotRunnable)]
        [TestCase(nameof(TestCaseAttributeFixture.MethodCausesUShortConversionOverflow), RunState.NotRunnable)]
        [TestCase(nameof(TestCaseAttributeFixture.MethodCausesULongConversionOverflow), RunState.NotRunnable)]
        [TestCase(nameof(TestCaseAttributeFixture.MethodCausesNUIntConversionOverflow), RunState.NotRunnable)]
        [TestCase(nameof(TestCaseAttributeFixture.VoidTestCaseWithExpectedResult), RunState.NotRunnable)]
        [TestCase(nameof(TestCaseAttributeFixture.TestCaseWithNullableReturnValueAndNullExpectedResult), RunState.Runnable)]
        public void TestCaseRunnableState(string methodName, RunState expectedState)
        {
            var test = (Test)TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), methodName).Tests[0];
            Assert.That(test.RunState, Is.EqualTo(expectedState));
        }

        [TestCase("12-October-1942")]
        public void CanConvertStringToDateTime(DateTime dt)
        {
            Assert.That(dt.Year, Is.EqualTo(1942));
        }

        [TestCase("1942-10-12")]
        public void CanConvertIso8601DateStringToDateTime(DateTime dt)
        {
            Assert.That(dt, Is.EqualTo(new DateTime(1942, 10, 12)));
        }

        [TestCase("1942-10-12", ExpectedResult = "1942-10-12")]
        public DateTime CanConvertExpectedResultStringToDateTime(DateTime dt)
        {
            return dt;
        }

        [TestCase("4:44:15")]
        public void CanConvertStringToTimeSpan(TimeSpan ts)
        {
            Assert.That(ts.Hours, Is.EqualTo(4));
            Assert.That(ts.Minutes, Is.EqualTo(44));
            Assert.That(ts.Seconds, Is.EqualTo(15));
        }

        [TestCase("4:44:15", ExpectedResult = "4:44:15")]
        public TimeSpan CanConvertExpectedResultStringToTimeSpan(TimeSpan ts)
        {
            return ts;
        }

        [TestCase("2018-10-09 15:15:00+02:30")]
        public void CanConvertStringToDateTimeOffset(DateTimeOffset offset)
        {
            Assert.That(offset.Year, Is.EqualTo(2018));
            Assert.That(offset.Month, Is.EqualTo(10));
            Assert.That(offset.Day, Is.EqualTo(9));

            Assert.That(offset.Hour, Is.EqualTo(15));
            Assert.That(offset.Minute, Is.EqualTo(15));
            Assert.That(offset.Second, Is.EqualTo(0));

            Assert.That(offset.Offset.Hours, Is.EqualTo(2));
            Assert.That(offset.Offset.Minutes, Is.EqualTo(30));
        }

        [TestCase("2018-10-09 15:15:00+02:30", ExpectedResult = "2018-10-09 15:15:00+02:30")]
        public DateTimeOffset CanConvertExpectedResultStringToDateTimeOffset(DateTimeOffset offset)
        {
            return offset;
        }

        [TestCase(null)]
        public void CanPassNullAsFirstArgument(object? a)
        {
            Assert.That(a, Is.Null);
        }

        [TestCase([1, "two", 3.0])]
        [TestCase(["zip"])]
        public void CanPassObjectArrayAsFirstArgument(object[] a)
        {
            Assert.That(a, Is.Not.Null.And.Not.Empty);
        }

        [TestCase(["a", "b"])]
        public void CanPassArrayAsArgument(object[] array)
        {
            Assert.That(array[0], Is.EqualTo("a"));
            Assert.That(array[1], Is.EqualTo("b"));
        }

        [TestCase("a", "b")]
        public void ArgumentsAreCoalescedInObjectArray(object[] array)
        {
            Assert.That(array[0], Is.EqualTo("a"));
            Assert.That(array[1], Is.EqualTo("b"));
        }

        [TestCase(1, "b")]
        public void ArgumentsOfDifferentTypeAreCoalescedInObjectArray(object[] array)
        {
            Assert.That(array[0], Is.EqualTo(1));
            Assert.That(array[1], Is.EqualTo("b"));
        }

        [TestCase(arg: new object?[] { null })]
        [TestCase([new object?[] { null }])]
        public void NullArgumentsNeedToBeExplicitlySetInObjectArray(object?[] array)
        {
            Assert.That(array, Is.EqualTo(new object?[] { null }));
        }

        [TestCase(ExpectedResult = null)]
        public object? ResultCanBeNull()
        {
            return null;
        }

        [TestCase("a", "b")]
        [TestCase(arg: new[] { "a", "b" })]
        public void HandlesParamsArrayAsSoleArgument(params string[] array)
        {
            Assert.That(array[0], Is.EqualTo("a"));
            Assert.That(array[1], Is.EqualTo("b"));
        }

        [TestCase("a")]
        public void HandlesParamsArrayWithOneItemAsSoleArgument(params string[] array)
        {
            Assert.That(array[0], Is.EqualTo("a"));
        }

        [TestCase("a", "b", "c", "d")]
        public void HandlesParamsArrayAsLastArgument(string s1, string s2, params object[] array)
        {
            Assert.That(s1, Is.EqualTo("a"));
            Assert.That(s2, Is.EqualTo("b"));
            Assert.That(array[0], Is.EqualTo("c"));
            Assert.That(array[1], Is.EqualTo("d"));
        }

        [TestCase("a", "b")]
        public void HandlesParamsArrayWithNoItemsAsLastArgument(string s1, string s2, params object[] array)
        {
            Assert.That(s1, Is.EqualTo("a"));
            Assert.That(s2, Is.EqualTo("b"));
            Assert.That(array, Is.Empty);
        }

        [TestCase("a", "b", "c")]
        public void HandlesParamsArrayWithOneItemAsLastArgument(string s1, string s2, params object[] array)
        {
            Assert.That(s1, Is.EqualTo("a"));
            Assert.That(s2, Is.EqualTo("b"));
            Assert.That(array[0], Is.EqualTo("c"));
        }

        [TestCase(1, 2)]
        [TestCase(1L, 2L)]
        public static void HandlesImplicitlyConvertibleParamsValues(params long[] a)
        {
            Assert.That(a, Is.EqualTo([1L, 2L]));
        }

        [Test]
        public static void IncompatibleParamsValuesFail()
        {
            const string methodName = nameof(TestCaseAttributeFixture.IncompatibleValueToParamsArray);
            TestSuite suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), methodName);

            var testCases = suite.Tests;

            Assert.That(testCases, Has.Count.EqualTo(2));

            for (var i = 0; i < testCases.Count; i++)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCases[i].RunState, Is.EqualTo(RunState.NotRunnable));
                    Assert.That(testCases[i].Properties[PropertyNames.SkipReason][0], Does.Contain("Cannot convert"));
                });
            }
        }

        [Test]
        public static void ParamsArrayWithZeroOneOrMoreArgument()
        {
            TestSuite suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), nameof(TestCaseAttributeFixture.TestWithParamOfArrays));

            var testCases = suite.Tests;

            Assert.That(testCases, Has.Count.EqualTo(3));

            using (Assert.EnterMultipleScope())
            {
                foreach (var testCase in testCases)
                {
                    Assert.That(testCase.RunState, Is.EqualTo(RunState.Runnable));
                    ITestResult result = TestBuilder.RunTest((Test)testCase, null);
                    Assert.That(result.ResultState, Is.EqualTo(ResultState.Success), testCase.Name);
                }
            }
        }

        [TestCase("x", ExpectedResult = new[] { "x", "b", "c" })]
        [TestCase("x", "y", ExpectedResult = new[] { "x", "y", "c" })]
        [TestCase("x", "y", "z", ExpectedResult = new[] { "x", "y", "z" })]
        public string[] HandlesOptionalArguments(string s1, string s2 = "b", string s3 = "c")
        {
            return [s1, s2, s3];
        }

        [TestCase(ExpectedResult = new[] { "a", "b" })]
        [TestCase("x", ExpectedResult = new[] { "x", "b" })]
        [TestCase("x", "y", ExpectedResult = new[] { "x", "y" })]
        public string[] HandlesAllOptionalArguments(string s1 = "a", string s2 = "b")
        {
            return [s1, s2];
        }

#pragma warning disable NUnit1004 // The TestCaseAttribute provided too many arguments
        [TestCase("a", "b", Explicit = true)]
        public void ShouldNotRunAndShouldNotFailInConsoleRunner()
        {
            Assert.Fail();
        }
#pragma warning restore NUnit1004 // The TestCaseAttribute provided too many arguments

        [Test]
        public void CanSpecifyDescription()
        {
            Test test = (Test)TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), nameof(TestCaseAttributeFixture.MethodHasDescriptionSpecified)).Tests[0];
            Assert.That(test.Properties.Get(PropertyNames.Description), Is.EqualTo("My Description"));
        }

        [Test]
        public void CanSpecifyTestName_FixedText()
        {
            Test test = (Test)TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), nameof(TestCaseAttributeFixture.MethodHasTestNameSpecified_FixedText)).Tests[0];
            Assert.That(test.Name, Is.EqualTo("XYZ"));
            Assert.That(test.FullName, Is.EqualTo("NUnit.TestData.TestCaseAttributeFixture.TestCaseAttributeFixture.XYZ"));
        }

        [Test]
        public void CanSpecifyTestName_WithMethodName()
        {
            Test test = (Test)TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), nameof(TestCaseAttributeFixture.MethodHasTestNameSpecified_WithMethodName)).Tests[0];
            var expectedName = "MethodHasTestNameSpecified_WithMethodName+XYZ";
            Assert.That(test.Name, Is.EqualTo(expectedName));
            Assert.That(test.FullName, Is.EqualTo("NUnit.TestData.TestCaseAttributeFixture.TestCaseAttributeFixture." + expectedName));
        }

        [Test]
        public void CanSpecifyCategory()
        {
            Test test = (Test)TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), nameof(TestCaseAttributeFixture.MethodHasSingleCategory)).Tests[0];
            IList categories = test.Properties["Category"];
            Assert.That(categories, Is.EqualTo(new[] { "XYZ" }));
        }

        [Test]
        public void CanSpecifyMultipleCategories()
        {
            Test test = (Test)TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), nameof(TestCaseAttributeFixture.MethodHasMultipleCategories)).Tests[0];
            IList categories = test.Properties["Category"];
            Assert.That(categories, Is.EqualTo(new[] { "X", "Y", "Z" }));
        }

        [Test]
        public void CanIgnoreIndividualTestCases()
        {
            var methodName = nameof(TestCaseAttributeFixture.MethodWithIgnoredTestCases);
            TestSuite suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), methodName);

            Test? testCase = TestFinder.Find($"{methodName}(1)", suite, false);
            Assert.That(testCase, Is.Not.Null);
            Assert.That(testCase.RunState, Is.EqualTo(RunState.Runnable));

            testCase = TestFinder.Find($"{methodName}(2)", suite, false);
            Assert.That(testCase, Is.Not.Null);
            Assert.That(testCase.RunState, Is.EqualTo(RunState.Ignored));

            testCase = TestFinder.Find($"{methodName}(3)", suite, false);
            Assert.That(testCase, Is.Not.Null);
            Assert.That(testCase.RunState, Is.EqualTo(RunState.Ignored));
            Assert.That(testCase.Properties.Get(PropertyNames.SkipReason), Is.EqualTo("Don't Run Me!"));
        }

        [Test]
        public void CanIgnoreIndividualTestCasesWithUntilDate()
        {
            var methodName = nameof(TestCaseAttributeFixture.MethodWithIgnoredWithUntilDateTestCases);
            TestSuite suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), methodName);
            Test? testCase = TestFinder.Find($"{methodName}(1)", suite, false);
            Assert.That(testCase, Is.Not.Null);
            Assert.That(testCase.RunState, Is.EqualTo(RunState.Runnable));

            string untilDateString = DateTimeOffset.Parse("4242-01-01", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal).ToString("u");
            testCase = TestFinder.Find($"{methodName}(2)", suite, false);
            Assert.That(testCase, Is.Not.Null);
            Assert.That(testCase.RunState, Is.EqualTo(RunState.Ignored));
            Assert.That(testCase.Properties.Get(PropertyNames.SkipReason), Is.EqualTo($"Ignoring until {untilDateString}. Should not run"));
            Assert.That(testCase.Properties.Get(PropertyNames.IgnoreUntilDate), Is.EqualTo(untilDateString));

            untilDateString = DateTimeOffset.Parse("1942-01-01", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal).ToString("u");

            testCase = TestFinder.Find($"{methodName}(3)", suite, false);
            Assert.That(testCase, Is.Not.Null);
            Assert.That(testCase.RunState, Is.EqualTo(RunState.Runnable));
            Assert.That(testCase.Properties.Get(PropertyNames.IgnoreUntilDate), Is.EqualTo(untilDateString));

            untilDateString = DateTimeOffset.Parse("4242-01-01T01:23:45Z", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal).ToString("u");

            testCase = TestFinder.Find($"{methodName}(4)", suite, false);
            Assert.That(testCase, Is.Not.Null);
            Assert.That(testCase.RunState, Is.EqualTo(RunState.Ignored));
            Assert.That(testCase.Properties.Get(PropertyNames.SkipReason), Is.EqualTo($"Ignoring until {untilDateString}. Don't Run Me!"));
            Assert.That(testCase.Properties.Get(PropertyNames.IgnoreUntilDate), Is.EqualTo(untilDateString));

            testCase = TestFinder.Find($"{methodName}(5)", suite, false);
            Assert.That(testCase, Is.Not.Null);
            Assert.That(testCase.RunState, Is.EqualTo(RunState.NotRunnable));
        }

        [Test]
        public void CanMarkIndividualTestCasesExplicit()
        {
            var methodName = nameof(TestCaseAttributeFixture.MethodWithExplicitTestCases);
            TestSuite suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), methodName);

            Test? testCase = TestFinder.Find($"{methodName}(1)", suite, false);
            Assert.That(testCase, Is.Not.Null);
            Assert.That(testCase.RunState, Is.EqualTo(RunState.Runnable));

            testCase = TestFinder.Find($"{methodName}(2)", suite, false);
            Assert.That(testCase, Is.Not.Null);
            Assert.That(testCase.RunState, Is.EqualTo(RunState.Explicit));

            testCase = TestFinder.Find($"{methodName}(3)", suite, false);
            Assert.That(testCase, Is.Not.Null);
            Assert.That(testCase.RunState, Is.EqualTo(RunState.Explicit));
            Assert.That(testCase.Properties.Get(PropertyNames.SkipReason), Is.EqualTo("Connection failing"));
        }

        [Test]
        public void CanIncludePlatform()
        {
            bool isLinux = OSPlatform.CurrentPlatform.IsUnix;
            bool isMacOSX = OSPlatform.CurrentPlatform.IsMacOSX;

            const string methodName = nameof(TestCaseAttributeFixture.MethodWithIncludePlatform);
            TestSuite suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), methodName);

            Test? testCase1 = TestFinder.Find($"{methodName}(1)", suite, false);
            Test? testCase2 = TestFinder.Find($"{methodName}(2)", suite, false);
            Test? testCase3 = TestFinder.Find($"{methodName}(3)", suite, false);
            Test? testCase4 = TestFinder.Find($"{methodName}(4)", suite, false);
            Assert.That(testCase1, Is.Not.Null);
            Assert.That(testCase2, Is.Not.Null);
            Assert.That(testCase3, Is.Not.Null);
            Assert.That(testCase4, Is.Not.Null);
            if (isLinux)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase4.RunState, Is.EqualTo(RunState.Skipped));
                });
            }
            else if (isMacOSX)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase4.RunState, Is.EqualTo(RunState.Skipped));
                });
            }
            else
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase4.RunState, Is.EqualTo(RunState.Skipped));
                });
            }
        }

        [Test]
        public void CanExcludePlatform()
        {
            bool isLinux = OSPlatform.CurrentPlatform.IsUnix;
            bool isMacOSX = OSPlatform.CurrentPlatform.IsMacOSX;

            const string methodName = nameof(TestCaseAttributeFixture.MethodWithExcludePlatform);
            TestSuite suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), methodName);

            Test? testCase1 = TestFinder.Find($"{methodName}(1)", suite, false);
            Test? testCase2 = TestFinder.Find($"{methodName}(2)", suite, false);
            Test? testCase3 = TestFinder.Find($"{methodName}(3)", suite, false);
            Test? testCase4 = TestFinder.Find($"{methodName}(4)", suite, false);
            Assert.That(testCase1, Is.Not.Null);
            Assert.That(testCase2, Is.Not.Null);
            Assert.That(testCase3, Is.Not.Null);
            Assert.That(testCase4, Is.Not.Null);
            if (isLinux)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase4.RunState, Is.EqualTo(RunState.Runnable));
                });
            }
            else if (isMacOSX)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase4.RunState, Is.EqualTo(RunState.Runnable));
                });
            }
            else
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase4.RunState, Is.EqualTo(RunState.Runnable));
                });
            }
        }

        [Test]
        public void CanIncludeRuntime()
        {
            bool isNetCore;
            Type? monoRuntimeType = Type.GetType("Mono.Runtime", false);
            bool isMono = monoRuntimeType is not null;
#if NETCOREAPP
            isNetCore = true;
#else
            isNetCore = false;
#endif

            const string methodName = nameof(TestCaseAttributeFixture.MethodWithIncludeRuntime);
            TestSuite suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), methodName);

            Test? testCase1 = TestFinder.Find($"{methodName}(1)", suite, false);
            Test? testCase2 = TestFinder.Find($"{methodName}(2)", suite, false);
            Test? testCase3 = TestFinder.Find($"{methodName}(3)", suite, false);
            Assert.That(testCase1, Is.Not.Null);
            Assert.That(testCase2, Is.Not.Null);
            Assert.That(testCase3, Is.Not.Null);
            if (isNetCore)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Skipped));
                });
            }
            else if (isMono)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Runnable));
                });
            }
            else
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Skipped));
                });
            }
        }

        [Test]
        public void CanExcludeRuntime()
        {
            bool isNetCore;
            Type? monoRuntimeType = Type.GetType("Mono.Runtime", false);
            bool isMono = monoRuntimeType is not null;
#if NETCOREAPP
            isNetCore = true;
#else
            isNetCore = false;
#endif

            const string methodName = nameof(TestCaseAttributeFixture.MethodWithExcludeRuntime);
            TestSuite suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), methodName);

            Test? testCase1 = TestFinder.Find($"{methodName}(1)", suite, false);
            Test? testCase2 = TestFinder.Find($"{methodName}(2)", suite, false);
            Test? testCase3 = TestFinder.Find($"{methodName}(3)", suite, false);
            Assert.That(testCase1, Is.Not.Null);
            Assert.That(testCase2, Is.Not.Null);
            Assert.That(testCase3, Is.Not.Null);
            if (isNetCore)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Runnable));
                });
            }
            else if (isMono)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Skipped));
                });
            }
            else
            {
                Assert.Multiple(() =>
                {
                    Assert.That(testCase1.RunState, Is.EqualTo(RunState.Skipped));
                    Assert.That(testCase2.RunState, Is.EqualTo(RunState.Runnable));
                    Assert.That(testCase3.RunState, Is.EqualTo(RunState.Runnable));
                });
            }
        }

        [Test]
        public void TestNameIntrospectsArrayValues()
        {
            TestSuite suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture), nameof(TestCaseAttributeFixture.MethodWithArrayArguments));

            Assert.That(suite.TestCaseCount, Is.EqualTo(4));
            var expectedNames = new[]
            {
                @"MethodWithArrayArguments([])",
                @"MethodWithArrayArguments([1, ""text"", null])",
                @"MethodWithArrayArguments([1, Int32[], 4])",
                @"MethodWithArrayArguments([1, 2, 3, 4, 5, ...])"
            };
            Assert.That(suite.Tests.Select(t => t.Name), Is.EquivalentTo(expectedNames));
        }

        #region Nullable<> tests

        [TestCase(12, 3, 4)]
        [TestCase(12, 2, 6)]
        [TestCase(12, 4, 3)]
        public void NullableIntegerDivisionWithResultPassedToTest(int? n, int? d, int? q)
        {
            Assert.That(n / d, Is.EqualTo(q));
        }

        [TestCase(12, 3, ExpectedResult = 4)]
        [TestCase(12, 2, ExpectedResult = 6)]
        [TestCase(12, 4, ExpectedResult = 3)]
        public int? NullableIntegerDivisionWithResultCheckedByNUnit(int? n, int? d)
        {
            return n / d;
        }

        [TestCase(2, 2, ExpectedResult = 4)]
        public double? CanConvertIntToNullableDouble(double? x, double? y)
        {
            return x + y;
        }

        [TestCase(1)]
        public void CanConvertIntToNullableShort(short? x)
        {
            Assert.That(x.HasValue);
            Assert.That(x.Value, Is.EqualTo(1));
        }

        [TestCase(1)]
        public void CanConvertIntToNullableByte(byte? x)
        {
            Assert.That(x.HasValue);
            Assert.That(x.Value, Is.EqualTo(1));
        }

        [TestCase(1)]
        public void CanConvertIntToNullableSByte(sbyte? x)
        {
            Assert.That(x.HasValue);
            Assert.That(x.Value, Is.EqualTo(1));
        }

        [TestCase(1)]
        public void CanConvertIntToNullableLong(long? x)
        {
            Assert.That(x.HasValue);
            Assert.That(x.Value, Is.EqualTo(1));
        }

        [TestCase(1)]
        public void CanConvertIntToLong(long x)
        {
            Assert.That(x, Is.EqualTo(1));
        }

        [TestCase("2.2", "3.3", ExpectedResult = 5.5)]
        public decimal? CanConvertStringToNullableDecimal(decimal? x, decimal? y)
        {
            Assert.That(x.HasValue);
            Assert.That(y.HasValue);
            return x.Value + y.Value;
        }

        [TestCase(null)]
        public void SupportsNullableDecimal(decimal? x)
        {
            Assert.That(x.HasValue, Is.False);
        }

        [TestCase(2.2, 3.3, ExpectedResult = 5.5)]
        public decimal? CanConvertDoubleToNullableDecimal(decimal? x, decimal? y)
        {
            return x + y;
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public decimal? CanConvertIntToNullableDecimal(decimal? x, decimal? y)
        {
            return x + y;
        }

#pragma warning disable NUnit1001 // The value of the argument cannot be assigned to the parameter
#pragma warning disable NUnit1005 // The type of the value specified via ExpectedResult cannot match the method's return type
        [TestCase(5, 2, ExpectedResult = 7)]
        [TestCase(0x00FFFFFF, 0, ExpectedResult = 0x00FFFFFF)]
        [TestCase(0x00FFFFFF, 0x00000001, ExpectedResult = 0x01000000)]
        public uint? CanConvertIntToNullableUIntWithResult(uint? x, uint? y)
        {
            return x + y;
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public ushort? CanConvertIntToNullableUShort(ushort? x, ushort? y)
        {
            return (ushort?)(x + y);
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public ulong? CanConvertIntToNullableULong(ulong? x, ulong? y)
        {
            return x + y;
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public nuint? CanConvertIntToNullableNUInt(nuint? x, nuint? y)
        {
            return x + y;
        }
#pragma warning restore NUnit1005
#pragma warning restore NUnit1001

        [TestCase(5, 2, ExpectedResult = 7)]
        public short? CanConvertSmallIntsToNullableShort(short? x, short? y)
        {
            return (short?)(x + y);
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public byte? CanConvertSmallIntsToNullableByte(byte? x, byte? y)
        {
            return (byte?)(x + y);
        }

        [TestCase(5, 2, ExpectedResult = 7)]
        public sbyte? CanConvertSmallIntsToNullableSByte(sbyte? x, sbyte? y)
        {
            return (sbyte?)(x + y);
        }

        [TestCase("12-October-1942")]
        public void CanConvertStringToNullableDateTime(DateTime? dt)
        {
            Assert.That(dt.HasValue);
            Assert.That(dt.Value.Year, Is.EqualTo(1942));
        }

        [TestCase(null)]
        public void SupportsNullableDateTime(DateTime? dt)
        {
            Assert.That(dt.HasValue, Is.False);
        }

        [TestCase("4:44:15")]
        public void CanConvertStringToNullableTimeSpan(TimeSpan? ts)
        {
            Assert.That(ts.HasValue);
            Assert.That(ts.Value.Hours, Is.EqualTo(4));
            Assert.That(ts.Value.Minutes, Is.EqualTo(44));
            Assert.That(ts.Value.Seconds, Is.EqualTo(15));
        }

        [TestCase(null)]
        public void SupportsNullableTimeSpan(TimeSpan? dt)
        {
            Assert.That(dt.HasValue, Is.False);
        }

        [TestCase(1)]
        public void NullableSimpleFormalParametersWithArgument(int? a)
        {
            Assert.That(a, Is.EqualTo(1));
        }

        [TestCase(null)]
        public void NullableSimpleFormalParametersWithNullArgument(int? a)
        {
            Assert.That(a, Is.Null);
        }

        [TestCase(null, ExpectedResult = null)]
        [TestCase(1, ExpectedResult = 1)]
        public int? TestCaseWithNullableReturnValue(int? a)
        {
            return a;
        }

        [TestCase(1, ExpectedResult = 1)]
        public T TestWithGenericReturnType<T>(T arg1)
        {
            return arg1;
        }

        [TestCase(1, ExpectedResult = 1)]
        public async Task<T> TestWithAsyncGenericReturnType<T>(T arg1)
        {
            return await Task.Run(() => arg1);
        }

        #endregion

        [TestCase(TypeArgs = [typeof(int)])]
        public void ExplicitTypeArgsWithoutParameters<T>()
        {
            Assert.That(typeof(T), Is.EqualTo(typeof(int)));
        }

        [TestCase("2", TypeArgs = [typeof(long)])]
        public void ExplicitTypeArgsWithUnrelatedParameters<T>(string input)
        {
            Assert.That(typeof(T), Is.EqualTo(typeof(long)));
            Assert.That(input, Is.EqualTo("2"));
        }

        [TestCase(2, TypeArgs = [typeof(long)], ExpectedResult = typeof(long))]
        [TestCase(2L, TypeArgs = [typeof(long)], ExpectedResult = typeof(long))]
        [TestCase(2, ExpectedResult = typeof(int))]
        [TestCase(2L, ExpectedResult = typeof(long))]
        [TestCase(2, TypeArgs = [typeof(double)], ExpectedResult = typeof(double))]
        public Type GenericMethodAndParameterWithExplicitOrImplicitTyping<T>(T _)
            => typeof(T);

#if !NETFRAMEWORK
        [TestCase<double>(2)]
        [TestCase<double>(2.0)]
        public void ExplicitGenericTypeArgsWithCompatibleParameters<T>(T input)
        {
            Assert.That(input, Is.InstanceOf<T>());
        }

        [TestCase<int, double>(2, 2.0)]
        public void ExplicitGenericTypeArgsWithCompatibleParameters<T1, T2>(T1 input1, T2 input2)
        {
            Assert.Multiple(() =>
            {
                Assert.That(input1, Is.InstanceOf<T1>());
                Assert.That(input2, Is.InstanceOf<T2>());
            });
        }

        [TestCase<string, int, double>("2", 2, 2.0)]
        public void ExplicitGenericTypeArgsWithCompatibleParameters<T1, T2, T3>(T1 input1, T2 input2, T3 input3)
        {
            Assert.Multiple(() =>
            {
                Assert.That(input1, Is.InstanceOf<T1>());
                Assert.That(input2, Is.InstanceOf<T2>());
                Assert.That(input3, Is.InstanceOf<T3>());
            });
        }

        [TestCase<bool, string, int, double>(true, "2", 2, 2.0)]
        public void ExplicitGenericTypeArgsWithCompatibleParameters<T1, T2, T3, T4>(T1 input1, T2 input2, T3 input3, T4 input4)
        {
            Assert.Multiple(() =>
            {
                Assert.That(input1, Is.InstanceOf<T1>());
                Assert.That(input2, Is.InstanceOf<T2>());
                Assert.That(input3, Is.InstanceOf<T3>());
                Assert.That(input4, Is.InstanceOf<T4>());
            });
        }

        [TestCase<bool, char, string, int, double>(true, 'N', "2", 2, 2.0)]
        public void ExplicitGenericTypeArgsWithCompatibleParameters<T1, T2, T3, T4, T5>(T1 input1, T2 input2, T3 input3, T4 input4, T5 input5)
        {
            Assert.Multiple(() =>
            {
                Assert.That(input1, Is.InstanceOf<T1>());
                Assert.That(input2, Is.InstanceOf<T2>());
                Assert.That(input3, Is.InstanceOf<T3>());
                Assert.That(input4, Is.InstanceOf<T4>());
                Assert.That(input5, Is.InstanceOf<T5>());
            });
        }

#endif

        [Test]
        public void ExplicitTypeArgsWithUnassignableParametersFailsAtRuntime()
        {
            var suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture),
                nameof(TestCaseAttributeFixture.MethodWithIncompatibleTypeArgs));

            var test = (Test)suite.Tests[0];

            Assert.That(test.RunState, Is.EqualTo(RunState.Runnable));

            var result = TestBuilder.RunTest(test);

            Assert.That(result.FailCount, Is.EqualTo(1));
            Assert.That(result.Message, Does.Contain("Object of type 'System.String' cannot be converted to type 'System.Int32'."));
        }

        [Test]
        public void MethodWithoutTypeArgsWithIncompatibleParametersFailsAtRuntime()
        {
            var suite = TestBuilder.MakeParameterizedMethodSuite(
                typeof(TestCaseAttributeFixture),
                nameof(TestCaseAttributeFixture.MethodWithoutTypeArgsWithIncompatibleParameters));

            Assert.Multiple(() =>
            {
                for (int i = 0; i < suite.TestCaseCount; i++)
                {
                    var test = (Test)suite.Tests[i];

                    Assert.That(test.RunState, Is.EqualTo(RunState.Runnable));

                    var result = TestBuilder.RunTest(test);

                    Assert.That(result.FailCount, Is.EqualTo(1));
                    Assert.That(result.Message, Does.Contain("Object of type 'System.Double' cannot be converted to type 'System.String'."));
                }
            });
        }

        [TestCase(2, TypeArgs = [typeof(long)])]
        public void ExplicitTypeArgsWithGenericConstraintSatisfied<T>(int input)
            where T : IConvertible
        {
            var convertedValue = ((IConvertible)input).ToType(typeof(T), null);

            Assert.That(convertedValue, Is.TypeOf<T>());
            Assert.That(convertedValue, Is.Not.TypeOf(input.GetType()));
        }

        [TestCase(0, TypeArgs = [typeof(int)])]
#if !NETFRAMEWORK
        [TestCase<int>(0)]
#endif
        [TestCase(0)]
        [TestCase(1L)]
        [TestCase(2UL)]
        [TestCase(3F)]
        [TestCase(4D)]
        public void GenericNullable<TValue>(TValue? value)
            where TValue : struct, IConvertible
        {
            Assert.That(value, Is.Not.Null);
            int index = value.Value.ToInt32(null);
#pragma warning disable NUnit2021 // Incompatible types for EqualTo constraint
            Assert.That(value.Value, Is.EqualTo(index));
#pragma warning restore NUnit2021 // Incompatible types for EqualTo constraint
            Assert.That(value.Value, Is.InstanceOf(ExpectedType[index]));
        }

        private static readonly Type[] ExpectedType = [typeof(int), typeof(long), typeof(ulong), typeof(float), typeof(double)];

        [TestCase("Hello", null)]
        [TestCase(null, "World")]
        [TestCase("Hello", "World")]
        public void GenericNullableClass<TValue>(TValue? greeting, TValue? to)
            where TValue : class
        {
            Assert.That(greeting, Is.Null.Or.Not.Null);
            Assert.That(to, Is.Not.Null.Or.Null);
        }

        [TestCase(3, null)]
        [TestCase(null, 4.0)]
        [TestCase(3, 4)]
        public void GenericNullableStruct<TValue>(TValue? greeting, TValue? to)
            where TValue : struct
        {
            Assert.That(greeting, Is.Null.Or.Not.Null);
            Assert.That(to, Is.Not.Null.Or.Null);
        }
    }
}
