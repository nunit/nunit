// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework.Constraints;
using NUnit.Framework.Tests.TestUtilities.Collections;
using static NUnit.Framework.Constraints.UniqueItemsConstraint;

namespace NUnit.Framework.Tests.Constraints
{
    [TestFixture]
    public class UniqueItemsConstraintTests : ConstraintTestBase
    {
        protected override Constraint TheConstraint { get; } = new UniqueItemsConstraint();

        [SetUp]
        public void SetUp()
        {
            StringRepresentation = "<uniqueitems>";
            ExpectedDescription = "all items unique";
        }

#pragma warning disable IDE0052 // Remove unread private members
        private static readonly object[] SuccessData = { new[] { 1, 3, 17, -2, 34 }, Array.Empty<object>() };
        private static readonly object[] FailureData =
        {
            new object[]
            {
                new[] { 1, 3, 17, 3, 34 },
                "< 1, 3, 17, 3, 34 >" + Environment.NewLine + "  Not unique items: < 3 >"
            }
        };
#pragma warning restore IDE0052 // Remove unread private members

        [Test, SetCulture("")]
        [TestCaseSource(nameof(IgnoreCaseData))]
        public void HonorsIgnoreCase(IEnumerable actual)
        {
            var constraint = new UniqueItemsConstraint().IgnoreCase;
            var result = constraint.ApplyTo(actual);

            Assert.That(result.IsSuccess, Is.False, $"{actual} should not be unique ignoring case");
        }

        [TestCaseSource(nameof(IgnoreWhiteSpaceData))]
        public void HonorsIgnoreWhiteSpace(IEnumerable actual)
        {
            var constraint = new UniqueItemsConstraint().IgnoreWhiteSpace;
            var result = constraint.ApplyTo(actual);

            Assert.That(result.IsSuccess, Is.False, $"{actual} should not be unique ignoring white-space");
        }

        [TestCaseSource(nameof(IgnoreLineEndingFormatData))]
        public void HonorsIgnoreLineEndingFormat(IEnumerable actual)
        {
            var constraint = new UniqueItemsConstraint().IgnoreLineEndingFormat;
            var result = constraint.ApplyTo(actual);

            Assert.That(result.IsSuccess, Is.False, $"{actual} should not be unique after ignoring line ending format");
        }

        [TestCaseSource(nameof(IgnoreLineEndingFormatData))] // reuse the same test data
        public void HonorsIgnoreWhiteSpaceAndIgnoreLineEndingFormat(IEnumerable actual)
        {
            var constraint = new UniqueItemsConstraint().IgnoreWhiteSpace.IgnoreLineEndingFormat;
            var result = constraint.ApplyTo(actual);

            Assert.That(result.IsSuccess, Is.False, $"{actual} should not be unique after ignoring line ending format");
        }

        [TestCaseSource(nameof(IgnoreCaseIgnoreLineEndingFormatData))]
        public void HonorsIgnoreCaseAndIgnoreLineEndingFormat(IEnumerable actual)
        {
            var constraint = new UniqueItemsConstraint().IgnoreCase.IgnoreLineEndingFormat;
            var result = constraint.ApplyTo(actual);

            Assert.That(result.IsSuccess, Is.False, $"{actual} should not be unique after ignoring line ending format");
        }

        [TestCaseSource(nameof(DistinctCharData))]
        public void DistinctCharsRemainUniqueWithAllIgnoreModifiers(IEnumerable actual)
        {
            Assert.That(actual, Is.Unique.IgnoreCase.IgnoreWhiteSpace.IgnoreLineEndingFormat);
        }

        [Test]
        public void UntypedCharsWithNullCanBeCheckedWithoutModifiers()
        {
            Assert.That(new SimpleObjectCollection('a', null, 'A'), Is.Unique);
        }

        private static readonly object[] DistinctCharData =
        {
            new object[] { new[] { 'a', 'b', ' ' } },
            new object[] { new char?[] { 'a', null, 'b', ' ', '\0' } },
            new object[] { new SimpleObjectCollection('a', null, 'b', ' ') }
        };

        private static readonly object[] IgnoreCaseData =
        {
            new object[] { new SimpleObjectCollection("x", "y", "z", "Z") },
            new object[] { new[] { 'A', 'B', 'C', 'c' } },
            new object[] { new char?[] { 'A', null, 'C', 'c' } },
            new object[] { new SimpleObjectCollection('A', null, 'C', 'c') },
            new object[] { new[] { '\u00E9', '\u00C9' } }, // e with acute accent
            new object[] { new[] { '\u03C3', '\u03A3' } }, // Greek sigma
            new object?[] { new char?[] { null, null } },
            new object[] { new[] { "a", "b", "c", "C" } }
        };

        private static readonly object[] IgnoreWhiteSpaceData =
        {
            new object[] { new SimpleObjectCollection("x", "y", "z", " z ") },
            new object[] { new[] { "a", "b", "c", " c " } },
            new object[] { new[] { 'a', ' ', '\t' } },
            new object[] { new char?[] { 'a', null, ' ', '\t' } },
            new object[] { new SimpleObjectCollection('a', ' ', '\t') },
            new object[] { new SimpleObjectCollection('a', null, ' ', '\t') },
            new object[] { new[] { '\r', ' ' } }
        };

        private static readonly object[] IgnoreLineEndingFormatData =
        [
            new object[] { new SimpleObjectCollection("x", "y", "z\r", "z\n") },
            new object[] { new SimpleObjectCollection("x", "y", "z\n", "z\r\n") },
            new object[] { new SimpleObjectCollection("x", "y", "z\r\n", "z\r") },
            new object[] { new[] { "a", "b", "\nc", "\rc" } },
            new object[] { new[] { "a", "b", "\rc", "\r\nc" } },
            new object[] { new[] { "a", "b", "\r\nc", "\nc" } },
            new object[] { new[] { 'a', '\r', '\n' } },
            new object[] { new char?[] { 'a', null, '\r', '\n' } },
            new object[] { new SimpleObjectCollection('a', null, '\r', '\n') },
        ];

        private static readonly object[] IgnoreCaseIgnoreLineEndingFormatData =
        [
            new object[] { new SimpleObjectCollection("x", "y", "Z\r", "z\n") },
            new object[] { new SimpleObjectCollection("x", "y", "Z\n", "z\r\n") },
            new object[] { new SimpleObjectCollection("x", "y", "Z\r\n", "z\r") },
            new object[] { new[] { "a", "b", "\nC", "\rc" } },
            new object[] { new[] { "a", "b", "\rC", "\r\nc" } },
            new object[] { new[] { "a", "b", "\r\nC", "\nc" } },
        ];

        private static readonly object[] DuplicateItemsData =
        {
            new object[] { new[] { 1, 2, 3, 2 }, new[] { 2 } },
            new object[] { new[] { 2, 1, 2, 3, 2 }, new[] { 2 } },
            new object[] { new[] { 2, 1, 2, 3, 3 }, new[] { 2, 3 } },
            new object[] { new[] { "x", null, "x" }, new[] { "x" } },
            new object[] { new[] { (1, "a"), (2, "b"), (1, "A") }, new[] { (1, "A") } },
            new object[] { new[] { Tuple.Create(1, "a"), Tuple.Create(2, "b"), Tuple.Create(1, "A") }, new[] { Tuple.Create(1, "A") } },
            new object[] { new[] { new KeyValuePair<int, string>(1, "a"), new KeyValuePair<int, string>(1, "A") }, new[] { new KeyValuePair<int, string>(1, "A") } },
            new object[] { new[] { new DictionaryEntry(1, "a"), new DictionaryEntry(1, "A") }, new[] { new DictionaryEntry(1, "A") } },
            new object[] { new SimpleObjectCollection((1, "a"), (1, "A")), new[] { (1, "A") } },
            new object[] { new (int, string)?[] { (1, "a"), (1, "A") }, new (int, string)?[] { (1, "A") } },
            new object[] { new[] { new StringTuple("a"), new StringTuple("A") }, new[] { new StringTuple("A") } },
            new object[] { new SimpleObjectCollection((1, "a"), (1L, "a")), new[] { (1L, "a") } },
            new object[] { new char?[] { 'a', 'b', 'A' }, new char?[] { 'A' } },
            new object[] { new List<char?> { 'a', null, 'A' }, new char?[] { 'A' } }
        };

        private static readonly IEnumerable<int> Range = Enumerable.Range(0, 10000);
        private static readonly TestCaseData[] PerformanceDataFastPath =
        {
            // Generic container
            new(Range, false),
            new(new List<int>(Range), false),
            new(new List<double>(Range.Select(v => (double)v)), false),
            new(new List<string>(Range.Select(v => v.ToString())), false),
            new(new List<string>(Range.Select(v => v.ToString())), true),
            new(new List<(int, string)>(Range.Select(v => (v, v.ToString()))), false),
            new(new List<KeyValuePair<int, int>>(Range.Select(v => new KeyValuePair<int, int>(v, v))), true),

            // Non-generic container
            new(new SimpleObjectCollection(Range), false)
            {
                ArgDisplayNames = new[] { "IEnumerable<int>", "false" }
            },
            new(new SimpleObjectCollection(Range.Cast<object>()), false)
            {
                ArgDisplayNames = new[] { "IEnumerable<object>", "false" },
            },
            new(new SimpleObjectCollection(Range.Select(v => (double)v).Cast<object>()), false)
            {
                ArgDisplayNames = new[] { "IEnumerable<double>", "false" }
            },
            new(new SimpleObjectCollection(Range.Select(v => v.ToString())), false)
            {
                ArgDisplayNames = new[] { "IEnumerable<string>", "false" }
            },
            new(new SimpleObjectCollection(Range.Select(v => v.ToString())), true)
            {
                ArgDisplayNames = new[] { "IEnumerable<string>", "true" }
            },
            new(new SimpleObjectCollection(Range.Select(v => new TestReferenceType() { A = v })), true)
            {
                ArgDisplayNames = new[] { "IEnumerable<TestReferenceType>", "true" }
            },
        };

        private static TestCaseData[] PerformanceDataFastPathMixedTypes
        {
            get
            {
                var refTypes = Range.Take(5000).Select(o => new TestReferenceType() { A = o }).Cast<object>();
                var valueTypes = Range.Skip<int>(5000).Select(o => new TestValueType() { A = o }).Cast<object>();
                var container = new List<object>();

                container.AddRange(refTypes);
                container.AddRange(valueTypes);

                return new[]
                {
                    new TestCaseData(new SimpleObjectCollection(container), true)
                    {
                        ArgDisplayNames = new[] { "IEnumerable<dynamic>", "true" }
                    }
                };
            }
        }

        [TestCaseSource(nameof(PerformanceDataFastPath))]
        [TestCaseSource(nameof(PerformanceDataFastPathMixedTypes))]
        public void PerformanceTests_FastPath(IEnumerable values, bool ignoreCase)
        {
            Warn.Unless(() =>
            {
                if (ignoreCase)
                    Assert.That(values, Is.Unique.IgnoreCase);
                else
                    Assert.That(values, Is.Unique);
            }, HelperConstraints.HasMaxTime(100));
        }

        private static readonly IEnumerable<int> RangeSlowpath = Enumerable.Range(0, 750);
        private static readonly TestCaseData[] SlowpathData =
        {
            new(RangeSlowpath.Select(o => o.ToString()))
            {
                ArgDisplayNames = new[] { "IEnumerable<string>" }
            },
            new(RangeSlowpath.Select(o => new DateTimeOffset(o, TimeSpan.Zero)).Cast<object>())
            {
                ArgDisplayNames = new[] { "IEnumerable<DateTimeOffset>" }
            },
            new(RangeSlowpath.Select(o => (char)o).Cast<object>())
            {
                ArgDisplayNames = new[] { "IEnumerable<char>" }
            },
            new(RangeSlowpath.Select(o => (double)o).Cast<object>())
            {
                ArgDisplayNames = new[] { "IEnumerable<double>" }
            },
            new(RangeSlowpath.Select(o => new KeyValuePair<int, int>(o, o)).Cast<object>())
            {
                ArgDisplayNames = new[] { "IEnumerable<KeyValuePair<,>>" }
            },
            new(RangeSlowpath.Select(o => new DictionaryEntry(o, o)).Cast<object>())
            {
                ArgDisplayNames = new[] { "IEnumerable<DictionaryEntry>" }
            }
        };

        [TestCaseSource(nameof(SlowpathData))]
        public void SlowPath_TakenWhenSpecialTypes(IEnumerable<object> testData)
        {
            var allData = new List<object> { new TestValueType() { A = 1 } };
            allData.AddRange(testData);

            var items = new SimpleObjectCollection(allData);
            var constraint = new UniqueItemsConstraint();
            var stopwatch = new Stopwatch();

            stopwatch.Start();
            constraint.ApplyTo(items);
            stopwatch.Stop();

            Assume.That(stopwatch.ElapsedMilliseconds, Is.GreaterThanOrEqualTo(30));
        }

        private static readonly TestCaseData[] FloatingPointData =
        {
            new TestCaseData(new[] { 1.0, 0.9, 3.0, 3.1 }, new[] { 0.9, 3.1 }),
            new TestCaseData(new[] { 1.0f, 0.9f, 3.0f, 3.1f }, new[] { 0.9f, 3.1f }),
            new TestCaseData(new double?[] { 1.0, 0.9, 3.0, 3.1 }, new double?[] { 0.9, 3.1 }),
            new TestCaseData(new List<double> { 1.0, 0.9, 3.0, 3.1 }, new[] { 0.9, 3.1 }),
            new TestCaseData(new object[] { 1.0, 0.9, 3.0, 3.1 }, new[] { 0.9, 3.1 }),
            new TestCaseData(new SimpleObjectCollection(1.0, 0.9, 3.0, 3.1), new[] { 0.9, 3.1 }),
            new TestCaseData(new[] { (1.0, 1), (0.9, 1), (3.0, 2), (3.1, 2) }, new[] { (0.9, 1), (3.1, 2) }),
            new TestCaseData(new (double?, int)[] { (1.0, 1), (0.9, 1), (3.0, 2), (3.1, 2) }, new (double?, int)[] { (0.9, 1), (3.1, 2) }),
            new TestCaseData(new[] { ((1.0, 1), 1), ((0.9, 1), 1), ((3.0, 2), 2), ((3.1, 2), 2) }, new[] { ((0.9, 1), 1), ((3.1, 2), 2) }),
            new TestCaseData(
                new[]
                {
                    new KeyValuePair<int, double>(1, 1.0), new KeyValuePair<int, double>(1, 0.9),
                    new KeyValuePair<int, double>(2, 3.0), new KeyValuePair<int, double>(2, 3.1),
                },
                new[] { new KeyValuePair<int, double>(1, 0.9), new KeyValuePair<int, double>(2, 3.1) }),
#if !NETFRAMEWORK
            new TestCaseData(new[] { (Half)1.0, (Half)0.9, (Half)3.0, (Half)3.1 }, new[] { (Half)0.9, (Half)3.1 }),
#endif
        };

        private static IEnumerable<TestCaseData> FloatingPointItems => FloatingPointData.Select(data => new TestCaseData(data.Arguments[0]));

        [TestCaseSource(nameof(FloatingPointItems))]
        public void FloatingPointItemsAreUniqueWithoutTolerance(IEnumerable actual)
        {
            Assert.That(actual, Is.Unique);
        }

        [TestCaseSource(nameof(FloatingPointData))]
        [DefaultFloatingPointTolerance(0.5)]
        public void HonorsDefaultFloatingPointTolerance(IEnumerable actual, IEnumerable duplicates)
        {
            var result = new UniqueItemsConstraint().ApplyTo(actual) as UniqueItemsConstraintResult;

            Assert.That(result, Is.Not.Null);
            Assert.That(result.NonUniqueItems, Is.EqualTo(duplicates));
        }

        [Test]
        [DefaultFloatingPointTolerance(0.5)]
        public void DecimalItemsIgnoreDefaultFloatingPointTolerance()
        {
            Assert.That(new[] { 1.0m, 0.9m, 1.1m }, Is.Unique);
        }

        [TestCaseSource(nameof(DuplicateItemsData))]
        public void DuplicateItemsTests(IEnumerable items, IEnumerable expectedFailures)
        {
            var constraint = new UniqueItemsConstraint().IgnoreCase;
            var result = constraint.ApplyTo(items) as UniqueItemsConstraintResult;

            Assert.That(result, Is.Not.Null);
            Assert.That(result.NonUniqueItems, Is.EqualTo(expectedFailures));
        }

        [Test]
        public void ComparesTupleItemsWithNUnitEquality()
        {
            var items = new[] { (new[] { 1, 2 }, 1), (new[] { 1, 2 }, 1) };

            Assert.That(items, Is.Not.Unique);
        }

        [Test]
        public void FindsDuplicatesInMixedItemsReadableOnlyOnce()
        {
            var items = new SingleUseEnumerable((1, "a"), (1, "a"), (2L, "b"));

            Assert.That(items, Is.Not.Unique);
        }

        [Test]
        public void RespectsCultureWhenCaseIgnored()
        {
            var constraint = new UniqueItemsConstraint().IgnoreCase;
            var items = new[] { "r\u00E9sum\u00E9", "re\u0301sume\u0301" };

            var result = constraint.ApplyTo(items) as UniqueItemsConstraintResult;

            Assert.That(result, Is.Not.Null);
            Assert.That(result.IsSuccess, Is.False);
        }

        [Test]
        public void DoesntRespectCultureWhenCasingMatters()
        {
            var constraint = new UniqueItemsConstraint();
            var items = new[] { "r\u00E9sum\u00E9", "re\u0301sume\u0301" };

            var result = constraint.ApplyTo(items) as UniqueItemsConstraintResult;

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.IsSuccess, Is.True);
        }

        private static TestCaseData[] RequiresDefaultComparer
        {
            get
            {
                var sameRef = new TestReferenceType() { A = 1 };

                return new[]
                {
                    new TestCaseData()
                    {
                        Arguments = new object[]
                        {
                            new SimpleObjectCollection(new TestValueType() { A = 1 }, new TestValueType() { A = 2 }),
                            true
                        },
                        ArgDisplayNames = new[] { "ValueTypes", "true" }
                    },

                    new TestCaseData()
                    {
                        Arguments = new object[]
                        {
                            new SimpleObjectCollection(new TestValueType() { A = 1 }, new TestValueType() { A = 1 }),
                            false
                        },
                        ArgDisplayNames = new[] { "ValueTypes", "false" }
                    },

                    new TestCaseData()
                    {
                        Arguments = new object[]
                        {
                            new SimpleObjectCollection(new TestReferenceType() { A = 1 }, new TestReferenceType() { A = 1 }),
                            true
                        },
                        ArgDisplayNames = new[] { "ReferenceTypes", "true" }
                    },

                    new TestCaseData()
                    {
                        Arguments = new object[]
                        {
                            new SimpleObjectCollection(sameRef, sameRef),
                            false
                        },
                        ArgDisplayNames = new[] { "ReferenceTypes", "false" }
                    },

                    new TestCaseData()
                    {
                        Arguments = new object[]
                        {
                            new SimpleObjectCollection(
                                new TestReferenceTypeOverridesEquals() { A = 1 },
                                new TestReferenceTypeOverridesEquals() { A = 1 }),
                            false
                        },
                        ArgDisplayNames = new[] { "ReferenceTypesOverridesEquals", "false" }
                    },

                    new TestCaseData()
                    {
                        Arguments = new object[]
                        {
                            new SimpleObjectCollection(new TestValueType() { A = 1 }, new TestReferenceType() { A = 1 }),
                            true
                        },
                        ArgDisplayNames = new[] { "MixedTypes", "true" }
                    },

                    new TestCaseData()
                    {
                        Arguments = new object[]
                        {
                            new SimpleObjectCollection(new TestValueType() { A = 1 }, sameRef, sameRef),
                            false
                        },
                        ArgDisplayNames = new[] { "MixedTypes", "false" }
                    }
                };
            }
        }

        [TestCaseSource(nameof(RequiresDefaultComparer))]
        public void DuplicateItemsTests_RequiresDefaultComparer(IEnumerable items, bool success)
        {
            var constraint = new UniqueItemsConstraint();
            var result = constraint.ApplyTo(items) as UniqueItemsConstraintResult;

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.IsSuccess, Is.EqualTo(success));
        }

        private sealed class TestReferenceType
        {
            public int A { get; set; }
        }

        private sealed class TestReferenceTypeOverridesEquals
        {
            public int A { get; set; }

            public override bool Equals(object? obj)
            {
                if (obj is TestReferenceTypeOverridesEquals other)
                    return other.A == A;
                return false;
            }

            public override int GetHashCode()
            {
                return A.GetHashCode();
            }
        }

        private struct TestValueType
        {
            public int A { get; set; }
        }

        private sealed class SingleUseEnumerable : IEnumerable
        {
            private readonly object[] _items;
            private bool _enumerated;

            public SingleUseEnumerable(params object[] items) => _items = items;

            public IEnumerator GetEnumerator()
            {
                if (_enumerated)
                    return Array.Empty<object>().GetEnumerator();

                _enumerated = true;
                return _items.GetEnumerator();
            }
        }

        private sealed class StringTuple : Tuple<string>
        {
            public StringTuple(string item1)
                : base(item1)
            {
            }
        }
    }
}
