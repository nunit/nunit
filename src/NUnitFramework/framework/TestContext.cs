// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework.Constraints;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Execution;
using NUnit.Framework.Internal.Extensions;

namespace NUnit.Framework
{
    /// <summary>
    /// Provide the context information of the current test.
    /// This is an adapter for the internal ExecutionContext
    /// class, hiding the internals from the user test.
    /// </summary>
    public class TestContext
    {
        private readonly TestExecutionContext _testExecutionContext;
        private TestAdapter? _test;
        private ResultAdapter? _result;

        #region Constructor

        /// <summary>
        /// Construct a TestContext for an ExecutionContext
        /// </summary>
        /// <param name="testExecutionContext">The ExecutionContext to adapt</param>
        public TestContext(TestExecutionContext testExecutionContext)
        {
            _testExecutionContext = testExecutionContext;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Get the current test context. This is created
        /// as needed. The user may save the context for
        /// use within a test, but it should not be used
        /// outside the test for which it is created.
        /// </summary>
        public static TestContext CurrentContext => new(TestExecutionContext.CurrentContext);

        /// <summary>
        /// Gets a TextWriter that will send output to the current test result.
        /// </summary>
        public static TextWriter Out => TestExecutionContext.CurrentContext.OutWriter;

        /// <summary>
        /// Gets a TextWriter that will send output directly to Console.Error
        /// </summary>
        public static TextWriter Error = new EventListenerTextWriter("Error", Console.Error);

        /// <summary>
        /// Gets a TextWriter for use in displaying immediate progress messages
        /// </summary>
        public static readonly TextWriter Progress = new EventListenerTextWriter("Progress", Console.Error);

        /// <summary>
        /// TestParameters object holds parameters for the test run, if any are specified
        /// </summary>
        public static readonly TestParameters Parameters = new();

        /// <summary>
        /// Gets the number of the partition to which the current test belongs,
        /// or 0 if partitioning is not used.
        /// </summary>
        public static int PartitionNumber { get; internal set; }

        /// <summary>
        /// Static DefaultWorkDirectory is now used as the source
        /// of the public instance property WorkDirectory. This is
        /// a bit odd but necessary to avoid breaking user tests.
        /// </summary>
        internal static string? DefaultWorkDirectory;

        /// <summary>
        /// Get a representation of the current test.
        /// </summary>
        public TestAdapter Test => _test ??= new(_testExecutionContext.CurrentTest);

        /// <summary>
        /// Gets a Representation of the TestResult for the current test.
        /// </summary>
        public ResultAdapter Result => _result ??= new(_testExecutionContext.CurrentResult);

        /// <summary>
        /// Gets the filtered list of tests that will run under the current suite.
        /// Available in a suite's OneTimeSetUp and OneTimeTearDown; null in other contexts.
        /// </summary>
        public IReadOnlyList<ITest>? ActiveTests => _testExecutionContext.ActiveTests;

        /// <summary>
        /// Gets the unique name of the Worker that is executing this test.
        /// </summary>
        public string? WorkerId => _testExecutionContext.TestWorker?.Name;

        /// <summary>
        /// Gets the directory containing the current test assembly.
        /// </summary>
        public string TestDirectory
        {
            get
            {
                Assembly? assembly = _testExecutionContext?.CurrentTest?.TypeInfo?.Assembly;

                if (assembly is not null)
                    return AssemblyHelper.GetDirectoryName(assembly);

                // Test is null, we may be loading tests rather than executing.
                // Assume that calling assembly is the test assembly.
                return AssemblyHelper.GetDirectoryName(Assembly.GetCallingAssembly());
            }
        }

        /// <summary>
        /// Gets the directory to be used for outputting files created
        /// by this test run.
        /// </summary>
        public string WorkDirectory => DefaultWorkDirectory
            ?? throw new InvalidOperationException("TestContext.WorkDirectory must not be accessed before DefaultTestAssemblyBuilder.Build runs.");

        /// <summary>
        /// Gets the random generator.
        /// </summary>
        /// <value>
        /// The random generator.
        /// </value>
        public Randomizer Random => _testExecutionContext.RandomGenerator;

        /// <summary>
        /// Gets the number of assertions executed
        /// up to this point in the test.
        /// </summary>
        public int AssertCount => _testExecutionContext.AssertCount;

        /// <summary>
        /// Get the number of times the current Test has been repeated
        /// when using the <see cref="RetryAttribute"/> or <see cref="RepeatAttribute"/>.
        /// </summary>
        public int CurrentRepeatCount => _testExecutionContext.CurrentRepeatCount;

        /// <summary>
        /// Gets the <see cref="CancellationToken"/> for the test case.
        /// </summary>
        public CancellationToken CancellationToken => _testExecutionContext.CancellationToken;

        /// <summary>
        /// Gets a value indicating that we are currently inside a multiple assert scope.
        /// </summary>
        public bool IsInsideMultipleAssert => _testExecutionContext.IsInsideMultipleAssert;

        #endregion

        #region Static Methods

        /// <summary>Write the string representation of a boolean value to the current result</summary>
        public static void Write(bool value)
        {
            Out.Write(value);
        }

        /// <summary>Write a char to the current result</summary>
        public static void Write(char value)
        {
            Out.Write(value);
        }

        /// <summary>Write a char array to the current result</summary>
        public static void Write(char[]? value)
        {
            Out.Write(value);
        }

        /// <summary>Write the string representation of a double to the current result</summary>
        public static void Write(double value)
        {
            Out.Write(value);
        }

        /// <summary>Write the string representation of an Int32 value to the current result</summary>
        public static void Write(int value)
        {
            Out.Write(value);
        }

        /// <summary>Write the string representation of an Int64 value to the current result</summary>
        public static void Write(long value)
        {
            Out.Write(value);
        }

        /// <summary>Write the string representation of a decimal value to the current result</summary>
        public static void Write(decimal value)
        {
            Out.Write(value);
        }

        /// <summary>Write the string representation of an object to the current result</summary>
        public static void Write(object? value)
        {
            Out.Write(value);
        }

        /// <summary>Write the string representation of a Single value to the current result</summary>
        public static void Write(float value)
        {
            Out.Write(value);
        }

        /// <summary>Write a string to the current result</summary>
        public static void Write(string? value)
        {
            Out.Write(value);
        }

        /// <summary>Write the string representation of a UInt32 value to the current result</summary>
        [CLSCompliant(false)]
        public static void Write(uint value)
        {
            Out.Write(value);
        }

        /// <summary>Write the string representation of a UInt64 value to the current result</summary>
        [CLSCompliant(false)]
        public static void Write(ulong value)
        {
            Out.Write(value);
        }

        /// <summary>Write a formatted string to the current result</summary>
        public static void Write(string format, object? arg1)
        {
            Out.Write(format, arg1);
        }

        /// <summary>Write a formatted string to the current result</summary>
        public static void Write(string format, object? arg1, object? arg2)
        {
            Out.Write(format, arg1, arg2);
        }

        /// <summary>Write a formatted string to the current result</summary>
        public static void Write(string format, object? arg1, object? arg2, object? arg3)
        {
            Out.Write(format, arg1, arg2, arg3);
        }

        /// <summary>Write a formatted string to the current result</summary>
        public static void Write(string format, params object?[] args)
        {
            Out.Write(format, args);
        }

        /// <summary>Write a line terminator to the current result</summary>
        public static void WriteLine()
        {
            Out.WriteLine();
        }

        /// <summary>Write the string representation of a boolean value to the current result followed by a line terminator</summary>
        public static void WriteLine(bool value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write a char to the current result followed by a line terminator</summary>
        public static void WriteLine(char value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write a char array to the current result followed by a line terminator</summary>
        public static void WriteLine(char[]? value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write the string representation of a double to the current result followed by a line terminator</summary>
        public static void WriteLine(double value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write the string representation of an Int32 value to the current result followed by a line terminator</summary>
        public static void WriteLine(int value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write the string representation of an Int64 value to the current result followed by a line terminator</summary>
        public static void WriteLine(long value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write the string representation of a decimal value to the current result followed by a line terminator</summary>
        public static void WriteLine(decimal value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write the string representation of an object to the current result followed by a line terminator</summary>
        public static void WriteLine(object? value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write the string representation of a Single value to the current result followed by a line terminator</summary>
        public static void WriteLine(float value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write a string to the current result followed by a line terminator</summary>
        public static void WriteLine(string? value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write the string representation of a UInt32 value to the current result followed by a line terminator</summary>
        [CLSCompliant(false)]
        public static void WriteLine(uint value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write the string representation of a UInt64 value to the current result followed by a line terminator</summary>
        [CLSCompliant(false)]
        public static void WriteLine(ulong value)
        {
            Out.WriteLine(value);
        }

        /// <summary>Write a formatted string to the current result followed by a line terminator</summary>
        public static void WriteLine(string format, object? arg1)
        {
            Out.WriteLine(format, arg1);
        }

        /// <summary>Write a formatted string to the current result followed by a line terminator</summary>
        public static void WriteLine(string format, object? arg1, object? arg2)
        {
            Out.WriteLine(format, arg1, arg2);
        }

        /// <summary>Write a formatted string to the current result followed by a line terminator</summary>
        public static void WriteLine(string format, object? arg1, object? arg2, object? arg3)
        {
            Out.WriteLine(format, arg1, arg2, arg3);
        }

        /// <summary>Write a formatted string to the current result followed by a line terminator</summary>
        public static void WriteLine(string format, params object?[] args)
        {
            Out.WriteLine(format, args);
        }

        /// <summary>
        /// This method adds a new ValueFormatterFactory to the
        /// chain of responsibility used for formatting values in messages.
        /// The scope of the change is the current TestContext.
        /// </summary>
        /// <param name="formatterFactory">The factory delegate</param>
        public static void AddFormatter(ValueFormatterFactory formatterFactory)
        {
            TestExecutionContext.CurrentContext.AddFormatter(formatterFactory);
        }

        /// <summary>
        /// Makes <see cref="Is.Null"/> pass, and <c>Is.Not.Null</c> fail, for a non-null value of type
        /// <typeparamref name="TSupported"/> for which <paramref name="isNullEquivalent"/> returns true.
        /// Use it for types that represent "no value" with a sentinel instance instead of a null reference.
        /// Failure messages show such a value as <paramref name="formattedValue"/>.
        /// Predicates added earlier still apply. If several predicates match a value, failure messages use the
        /// <paramref name="formattedValue"/> of the one added last. The scope of the change is the current TestContext.
        /// </summary>
        /// <typeparam name="TSupported">The type the predicate applies to, including types derived from it.
        /// It can't be a <see cref="Nullable{T}"/>: add the predicate for its underlying type instead.</typeparam>
        /// <param name="isNullEquivalent">Returns true for a value that is equivalent to null.</param>
        /// <param name="formattedValue">How failure messages show a null-equivalent value.
        /// Defaults to <c>null</c> followed by the type name.</param>
        /// <exception cref="ArgumentNullException"><paramref name="isNullEquivalent"/> is null.</exception>
        /// <exception cref="ArgumentException"><typeparamref name="TSupported"/> is a <see cref="Nullable{T}"/>.</exception>
        public static void AddNullEquivalent<TSupported>(Func<TSupported, bool> isNullEquivalent, string? formattedValue = null)
        {
            Func<object?, bool> predicate = NullEquivalents.CreatePredicate(isNullEquivalent);
            string formatted = formattedValue ?? $"null {typeof(TSupported).GetDisplayName()}";

            TestExecutionContext context = TestExecutionContext.CurrentContext;
            context.CurrentNullEquivalents = NullEquivalents.Add(context.CurrentNullEquivalents, predicate);
            context.AddFormatter(next => value => predicate(value) ? formatted : next(value));
        }

        /// <summary>
        /// Attach a file to the current test result
        /// </summary>
        /// <param name="filePath">Relative or absolute file path to attachment</param>
        /// <param name="description">Optional description of attachment</param>
        public static void AddTestAttachment(string filePath, string? description = null)
        {
            ArgumentNullException.ThrowIfNull(filePath);
            Guard.ArgumentValid(filePath.IndexOfAny(Path.GetInvalidPathChars()) == -1,
                $"Test attachment file path contains invalid path characters. {filePath}", nameof(filePath));

            if (!Path.IsPathRooted(filePath))
                filePath = Path.Combine(TestContext.CurrentContext.WorkDirectory, filePath);

            string prefix = string.Empty;
#if NETFRAMEWORK
            if (Environment.OSVersion.Platform == PlatformID.Win32NT & filePath.Length > 260)
                prefix = @"\\?\";
#endif

            if (!File.Exists($"{prefix}{filePath}"))
                throw new FileNotFoundException("Test attachment file path could not be found.", filePath);

            var result = TestExecutionContext.CurrentContext.CurrentResult;
            result.AddTestAttachment(new TestAttachment(filePath, description));
        }

        /// <summary>
        /// This method provides a simplified way to add a ValueFormatter
        /// delegate to the chain of responsibility, creating the factory
        /// delegate internally. It is useful when the Type of the object
        /// is the only criterion for selection of the formatter, since
        /// it can be used without getting involved with a compound function.
        /// </summary>
        /// <typeparam name="TSupported">The type supported by this formatter</typeparam>
        /// <param name="formatter">The ValueFormatter delegate</param>
        public static void AddFormatter<TSupported>(ValueFormatter formatter)
        {
            AddFormatter(next => val => (val is TSupported) ? formatter(val) : next(val));
        }

        #endregion

        #region Nested TestAdapter Class

        /// <summary>
        /// TestAdapter adapts a Test for consumption by
        /// the user test code.
        /// </summary>
        public class TestAdapter
        {
            private readonly Test _test;
            private MethodInfoAdapter? _methodInfoAdapter;

            #region Constructor

            /// <summary>
            /// Construct a TestAdapter for a Test
            /// </summary>
            /// <param name="test">The Test to be adapted</param>
            public TestAdapter(Test test)
            {
                _test = test;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the unique Id of a test
            /// </summary>
            public string ID => _test.Id;

            /// <summary>
            /// The name of the test, which may or may not be
            /// the same as the method name.
            /// </summary>
            public string Name => _test.Name;

            /// <summary>
            /// Get the Namespace of the test.
            /// </summary>
            public string? Namespace => _test.TypeInfo?.Namespace;

            /// <summary>
            /// Get the display name of the test.
            /// </summary>
            public string? DisplayName => _test.TypeInfo?.GetDisplayName();

            /// <summary>
            /// The method representing the test.
            /// </summary>
            [Obsolete("Use MethodInfo property instead. This property will be removed in a future version of NUnit.")]
            public IMethodInfo? Method => (_test as TestMethod)?.Method;

            /// <summary>
            /// Gets information about the actual the test method
            /// </summary>
            public MethodInfoAdapter? MethodInfo =>
                _methodInfoAdapter ??= _test.Method is null ? null : new MethodInfoAdapter(_test.Method);

            /// <summary>
            /// The name of the method representing the test.
            /// </summary>
            public string? MethodName => MethodInfo?.Name;

            /// <summary>
            /// Gets the underlying Type.
            /// </summary>
            public Type? Type => _test.TypeInfo?.Type;

            /// <summary>
            /// The FullName of the test
            /// </summary>
            public string FullName => _test.FullName;

            /// <summary>
            /// The ClassName of the test
            /// </summary>
            public string? ClassName => _test.ClassName;

            /// <summary>
            /// A shallow copy of the properties of the test.
            /// </summary>
            public PropertyBagAdapter Properties => new(_test.Properties);

            /// <summary>
            /// The arguments to use in creating the test or empty array if none are required.
            /// </summary>
            public object?[] Arguments => _test.Arguments;

            /// <summary>
            /// The expected result if there is one for the test
            /// </summary>
            public object? ExpectedResult => (_test as TestMethod)?.ExpectedResult;

            /// <summary>
            /// The parent of this test or suite
            /// </summary>
            public ITest? Parent => _test.Parent;

            /// <summary>
            /// Returns true if this is a TestSuite
            /// </summary>
            public bool IsSuite => _test.IsSuite;

            /// <summary>
            /// Returns all properties in the hierarchy
            /// Utility method for getting all properties in the hierarchy, with their included name, level and values.
            /// </summary>
            /// <returns></returns>
            public IDictionary<PropertyHierachyItem, IList> PropertyHierarchy()
            {
                var dict = new Dictionary<PropertyHierachyItem, IList>();
                ITest? test = _test;
                do
                {
                    foreach (var property in test.Properties.Keys)
                    {
                        var values = test.Properties[property];
                        if (values.Count > 0)
                            dict.Add(new PropertyHierachyItem(property, test.Name ?? string.Empty), values);
                    }
                    test = test.Parent;
                }
                while (test is not null);
                return dict;
            }

            /// <summary>
            /// Returns all property values in the hierarchy of a given name
            /// The returned values include the name of the level they are found at.
            /// </summary>
            /// <returns></returns>
            private IEnumerable<PropertyValueHierarchyItem> PropertyValues(string property)
                => _test.PropertyValues(property);

            /// <summary>
            /// Returns all values of a given property, with no duplicates
            /// </summary>
            /// <param name="property">Name of property</param>
            public IEnumerable<object> AllPropertyValues(string property)
            {
                return PropertyValues(property).SelectMany(x => (IEnumerable<object>)x.Values)
                                               .Distinct();
            }

            /// <summary>
            /// Return all categories in the hierarchy flattened
            /// </summary>
            public IEnumerable<string> AllCategories() => AllPropertyValues("Category").Select(o => (string)o).ToList();

            #endregion
        }

        #endregion

        #region Nested MethodInfoAdapter Class

        /// <summary>
        /// Useful when exposing IMethodInfo data without needing to expose the entire IMethodInfo interface
        /// and the possibility to invoke it.
        /// </summary>
        /// <param name="methodInfo">The <see cref="IMethodInfo"/> to be wrapped.</param>
        public class MethodInfoAdapter(IMethodInfo methodInfo)
        {
            private readonly IMethodInfo _methodInfo = methodInfo;

            /// <summary>
            /// Gets the name of the method.
            /// </summary>
            public string Name => _methodInfo.Name;

            /// <summary>
            /// Gets the declaring type of the method.
            /// </summary>
            public Type? DeclaringType => _methodInfo.MethodInfo.DeclaringType;

            /// <summary>
            /// Gets the parameters of the method.
            /// </summary>
            public IEnumerable<ParameterInfo> GetParameters() => _methodInfo.GetParameters().Select(x => x.ParameterInfo);
        }

        #endregion

        #region PropertyHierachyItem
        /// <summary>
        /// Represents properties at different test levels
        /// </summary>
        public class PropertyHierachyItem
        {
            /// <summary>
            /// Property with empty name and level.
            /// </summary>
            public PropertyHierachyItem()
            {
            }

            /// <summary>
            /// Property with given name and level.
            /// </summary>
            /// <param name="name"></param>
            /// <param name="level"></param>
            public PropertyHierachyItem(string name, string level)
            {
                Name = name;
                Level = level;
            }
            /// <summary>
            /// Name of propertyHierarchyItem
            /// </summary>
            public string Name { get; } = string.Empty;

            /// <summary>
            /// Name of test level, from ITest
            /// </summary>
            public string Level { get; } = string.Empty;
        }

        /// <summary>
        /// Represents property value at different test levels
        /// </summary>
        public class PropertyValueHierarchyItem
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="PropertyValueHierarchyItem"/> class.
            /// </summary>
            /// <param name="testName">Level</param>
            /// <param name="propValues">List of values</param>
            public PropertyValueHierarchyItem(string testName, IList propValues)
            {
                Level = testName;
                Values = propValues;
            }

            /// <summary>
            /// List of values for the given level
            /// </summary>
            public IList Values { get; set; }

            /// <summary>
            /// Level of the test (aka test name)
            /// </summary>
            public string Level { get; set; }
        }

        #endregion

        #region Nested ResultAdapter Class

        /// <summary>
        /// ResultAdapter adapts a TestResult for consumption by
        /// the user test code.
        /// </summary>
        public class ResultAdapter
        {
            private readonly TestResult _result;

            #region Constructor

            /// <summary>
            /// Construct a ResultAdapter for a TestResult
            /// </summary>
            /// <param name="result">The TestResult to be adapted</param>
            public ResultAdapter(TestResult result)
            {
                _result = result;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets a ResultState representing the outcome of the test
            /// up to this point in its execution.
            /// </summary>
            public ResultState Outcome => _result.ResultState;

            /// <summary>
            /// Gets the number of failed assertions.
            /// </summary>
            public int AssertionResultCount => _result.AssertionResultCount;

            /// <summary>
            /// Gets a list of the assertion results generated
            /// up to this point in the test.
            /// </summary>
            public IEnumerable<AssertionResult> Assertions => _result.AssertionResults;

            /// <summary>
            /// Gets the message associated with a test
            /// failure or with not running the test
            /// </summary>
            public string Message => _result.Message;

            /// <summary>
            /// The last exception recorded in this result.
            /// </summary>
            public Exception? RecordedException => _result.RecordedException;

            /// <summary>
            /// Gets any stack trace associated with an
            /// error or failure.
            /// </summary>
            public virtual string? StackTrace => _result.StackTrace;

            /// <summary>
            /// Gets the number of test cases that passed
            /// when running the test and all its children.
            /// </summary>
            public int PassCount => _result.PassCount;

            /// <summary>
            /// Gets the number of test cases that failed
            /// when running the test and all its children.
            /// </summary>
            public int FailCount => _result.FailCount;

            /// <summary>
            /// Gets the number of test cases that had warnings
            /// when running the test and all its children.
            /// </summary>
            public int WarningCount => _result.WarningCount;

            /// <summary>
            /// Gets the number of test cases that were skipped
            /// when running the test and all its children.
            /// </summary>
            public int SkipCount => _result.SkipCount;

            /// <summary>
            /// Gets the number of test cases that were inconclusive
            /// when running the test and all its children.
            /// </summary>
            public int InconclusiveCount => _result.InconclusiveCount;

            #endregion

            /// <summary>
            /// Create a clone of the current instance.
            /// </summary>
            /// <returns></returns>
            public ResultAdapter Clone()
            {
                return new ResultAdapter(_result.Clone());
            }

            /// <summary>
            /// Calculates the delta between the current TestResult and a previous TestResult.
            /// This method should be used in the context of execution hooks if you need to
            /// get the test result for a hooked method.
            /// </summary>
            public ResultAdapter CalculateDeltaWithPrevious(ResultAdapter previous, Exception? exception)
            {
                return new ResultAdapter(_result.CalculateDeltaResult(previous._result, exception));
            }
        }

        #endregion

        #region Nested PropertyBagAdapter Class

        /// <summary>
        /// <see cref="PropertyBagAdapter"/> adapts an <see cref="IPropertyBag"/>
        /// for consumption by the user.
        /// </summary>
        public class PropertyBagAdapter
        {
            private readonly IPropertyBag _source;

            /// <summary>
            /// Construct a <see cref="PropertyBagAdapter"/> from a source
            /// <see cref="IPropertyBag"/>.
            /// </summary>
            public PropertyBagAdapter(IPropertyBag source)
            {
                _source = source;
            }

            /// <summary>
            /// Get the first property with the given <paramref name="key"/>, if it can be found, otherwise
            /// returns null.
            /// </summary>
            public object? Get(string key)
            {
                return _source.Get(key);
            }

            /// <summary>
            /// Indicates whether <paramref name="key"/> is found in this
            /// <see cref="PropertyBagAdapter"/>.
            /// </summary>
            public bool ContainsKey(string key)
            {
                return _source.ContainsKey(key);
            }

            /// <summary>
            /// Returns a collection of properties
            /// with the given <paramref name="key"/>.
            /// </summary>
            public IEnumerable<object> this[string key]
            {
                get
                {
                    if (_source.TryGet(key, out var values))
                    {
                        foreach (var item in values)
                        {
                            yield return item;
                        }
                    }
                }
            }

            /// <summary>
            /// Returns the count of elements with the given <paramref name="key"/>.
            /// </summary>
            public int Count(string key)
            {
                return _source.TryGet(key, out var values) ? values.Count : 0;
            }

            /// <summary>
            /// Returns a collection of the property keys.
            /// </summary>
            public ICollection<string> Keys => _source.Keys;
        }

        #endregion
    }
}
