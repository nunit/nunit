// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using NUnit.Compatibility;
using NUnit.Framework.Constraints;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal.Execution;
using NUnit.Framework.Internal.Extensions;
using System.Diagnostics.CodeAnalysis;

#if NETFRAMEWORK
using System.Runtime.Remoting.Messaging;
#endif

namespace NUnit.Framework.Internal
{
    /// <summary>
    /// Helper class used to save and restore certain static or
    /// singleton settings in the environment that affect tests
    /// or which might be changed by the user tests.
    /// </summary>
    public class TestExecutionContext
#if NETFRAMEWORK
        : LongLivedMarshalByRefObject, ILogicalThreadAffinative
#else
        : LongLivedMarshalByRefObject
#endif
    {
        // NOTE: Be very careful when modifying this class. It uses
        // conditional compilation extensively and you must give
        // thought to whether any new features will be supported
        // on each platform. In particular, instance fields,
        // properties, initialization and restoration must all
        // use the same conditions for each feature.

        #region Instance Fields

        /// <summary>
        /// Link to a prior saved context
        /// </summary>
        private readonly TestExecutionContext? _priorContext;

        /// <summary>
        /// Indicates that a stop has been requested
        /// </summary>
        private TestExecutionStatus _executionStatus;

        /// <summary>
        /// The event listener currently receiving notifications
        /// </summary>
        private ITestListener _listener = TestListener.NULL;

        /// <summary>
        /// The number of assertions for the current test
        /// </summary>
        private int _assertCount;

        private Randomizer? _randomGenerator;

        /// <summary>
        /// The current test result
        /// </summary>
        private TestResult _currentResult;

        private SandboxedThreadState _sandboxedThreadState;

        private ExecutionHooks.ExecutionHooks? _executionHooks;

        #endregion

        #region Constructors

        // TODO: Fix design where properties are not set at unknown times.

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.

        /// <summary>
        /// Initializes a new instance of the <see cref="TestExecutionContext"/> class.
        /// </summary>
        public TestExecutionContext()
        {
            _priorContext = null;
            TestCaseTimeout = 0;
            UpstreamActions = new List<ITestAction>();

            UpdateContextFromEnvironment();

            CurrentValueFormatter = (val) => MsgUtils.DefaultValueFormatter(val);
            IsSingleThreaded = false;
            DefaultFloatingPointTolerance = Tolerance.Default;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TestExecutionContext"/> class.
        /// </summary>
        /// <param name="other">An existing instance of TestExecutionContext.</param>
        public TestExecutionContext(TestExecutionContext other)
        {
            _priorContext = other;

            CurrentTest = other.CurrentTest;
            if (other._executionHooks is not null)
            {
                _executionHooks = new ExecutionHooks.ExecutionHooks(other._executionHooks);
            }
            CurrentResult = other.CurrentResult;
            TestObject = other.TestObject;
            _listener = other._listener;
            StopOnError = other.StopOnError;
            TestCaseTimeout = other.TestCaseTimeout;
            ThrowOnEachFailureUnderDebugger = other.ThrowOnEachFailureUnderDebugger;
            UseCancellation = other.UseCancellation;
            CancellationToken = other.CancellationToken;
            CancelAfterPhase = other.CancelAfterPhase;
            CancelAfterTimeout = other.CancelAfterTimeout;
            GlobalCancellationToken = other.GlobalCancellationToken;
            UpstreamActions = new List<ITestAction>(other.UpstreamActions);

            _sandboxedThreadState = other._sandboxedThreadState;

            DefaultFloatingPointTolerance = other.DefaultFloatingPointTolerance;

            CurrentValueFormatter = other.CurrentValueFormatter;
            CurrentNullEquivalents = other.CurrentNullEquivalents;

            Dispatcher = other.Dispatcher;
            ParallelScope = other.ParallelScope;
            IsSingleThreaded = other.IsSingleThreaded;
        }
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.

        #endregion

        #region CurrentContext Instance

        // NOTE: We use different implementations for various platforms.

#if !NETFRAMEWORK
        private static readonly AsyncLocal<TestExecutionContext?> AsyncLocalCurrentContext = new();
        /// <summary>
        /// Gets and sets the current context.
        /// </summary>
        [AllowNull]
        public static TestExecutionContext CurrentContext
        {
            get => AsyncLocalCurrentContext.Value ??= new AdhocContext();
            internal set // internal so that AdhocTestExecutionTests can get at it
                => AsyncLocalCurrentContext.Value = value;
        }
#else
        // In all other builds, we use the CallContext
        /// <summary>
        /// Gets and sets the current context.
        /// </summary>
        public static TestExecutionContext CurrentContext
        {
            get
            {
                var context = CallContext.GetData(NUnitCallContext.TestExecutionContextKey) as TestExecutionContext;

                if (context is null)
                {
                    context = new AdhocContext();
                    CallContext.SetData(NUnitCallContext.TestExecutionContextKey, context);
                }

                return context;
            }
            private set
            {
                if (value is null)
                    CallContext.FreeNamedDataSlot(NUnitCallContext.TestExecutionContextKey);
                else
                    CallContext.SetData(NUnitCallContext.TestExecutionContextKey, value);
            }
        }
#endif

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the current test
        /// </summary>
        public Test CurrentTest { get; set; }

        /// <summary>
        /// The time the current test started execution
        /// </summary>
        public DateTime StartTime { get; set; }

        /// <summary>
        /// The time the current test started in Ticks
        /// </summary>
        public long StartTicks { get; set; }

        /// <summary>
        /// Gets the elapsed time for running the test in seconds
        /// </summary>
        public double Duration
        {
            get
            {
                var tickCount = Stopwatch.GetTimestamp() - StartTicks;
                return (double)tickCount / Stopwatch.Frequency;
            }
        }

        /// <summary>
        /// Gets or sets the current test result
        /// </summary>
        public TestResult CurrentResult
        {
            get => _currentResult;
            set
            {
                _currentResult = value;
                if (value is not null)
                    OutWriter = value.OutWriter;
            }
        }

        /// <summary>
        /// Gets a TextWriter that will send output to the current test result.
        /// </summary>
        public TextWriter OutWriter { get; private set; }

        /// <summary>
        /// The current test object - that is the user fixture
        /// object on which tests are being executed.
        /// </summary>
        public object? TestObject { get; set; }

        /// <summary>
        /// Get or set indicator that run should stop on the first error
        /// </summary>
        public bool StopOnError { get; set; }

        /// <summary>
        /// Gets an enum indicating whether a stop has been requested.
        /// </summary>
        public TestExecutionStatus ExecutionStatus
        {
            get
            {
                // ExecutionStatus may have been set to StopRequested or AbortRequested
                // in a prior context. If so, reflect the same setting in this context.
                if (_executionStatus == TestExecutionStatus.Running && _priorContext is not null)
                    _executionStatus = _priorContext.ExecutionStatus;

                return _executionStatus;
            }
            set
            {
                _executionStatus = value;

                // Push the same setting up to all prior contexts
                if (_priorContext is not null)
                    _priorContext.ExecutionStatus = value;
            }
        }

        /// <summary>
        /// The current test event listener
        /// </summary>
        internal ITestListener Listener
        {
            get => _listener;
            set => _listener = value;
        }

        /// <summary>
        /// The current WorkItemDispatcher. Made public for
        /// use by nunitlite.tests
        /// </summary>
        public IWorkItemDispatcher Dispatcher { get; set; }

        /// <summary>
        /// The ParallelScope to be used by tests running in this context.
        /// For builds with out the parallel feature, it has no effect.
        /// </summary>
        public ParallelScope ParallelScope { get; set; }

        /// <summary>
        /// Default tolerance value used for floating point equality
        /// when no other tolerance is specified.
        /// </summary>
        public Tolerance DefaultFloatingPointTolerance { get; set; }

        /// <summary>
        /// The worker that spawned the context.
        /// For builds without the parallel feature, it is null.
        /// </summary>
        public TestWorker? TestWorker { get; internal set; }

        /// <summary>
        /// Gets the RandomGenerator specific to this Test
        /// </summary>
        public Randomizer RandomGenerator
        {
            get
            {
                if (_randomGenerator is null)
                    _randomGenerator = new Randomizer(CurrentTest.Seed);
                return _randomGenerator;
            }
        }

        /// <summary>
        /// Gets the assert count.
        /// </summary>
        /// <value>The assert count.</value>
        internal int AssertCount => _assertCount;

        /// <summary>
        /// The current nesting level of multiple assert blocks
        /// </summary>
        internal int MultipleAssertLevel { get; set; }

        /// <summary>
        /// Gets a value indicating that we are currently inside a multiple assert scope.
        /// </summary>
        internal bool IsInsideMultipleAssert => MultipleAssertLevel > 0;

        /// <summary>
        /// Gets or sets wether asserts in multiple assert block should throw first-change exceptions under debugger.
        /// </summary>
        internal bool ThrowOnEachFailureUnderDebugger { get; set; }

        /// <summary>
        /// Gets or sets the test case timeout value
        /// </summary>
        public int TestCaseTimeout { get; set; }

        /// <summary>
        /// Gets or sets whether the test case should use a <see cref="CancellationToken"/>.
        /// </summary>
        public bool UseCancellation { get; set; }

        /// <summary>
        /// Gets or sets the <see cref="CancellationToken"/> for the <see cref="CancelAfterAttribute"/> timeout.
        /// </summary>
        public CancellationToken CancellationToken { get; internal set; }

        /// <summary>
        /// Gets or sets the name of the phase guarded by <see cref="CancellationToken"/>:
        /// "Test", "SetUp", "TearDown", "OneTimeSetUp" or "OneTimeTearDown". Used in the message reported
        /// when the <see cref="CancelAfterAttribute"/> timeout is exceeded.
        /// </summary>
        internal string CancelAfterPhase { get; set; } = "Test";

        /// <summary>
        /// Gets or sets the <see cref="CancelAfterAttribute"/> timeout in milliseconds of the phase guarded by
        /// <see cref="CancellationToken"/>. Used in the message reported when the timeout is exceeded.
        /// </summary>
        internal int CancelAfterTimeout { get; set; }

        /// <summary>
        /// Gets or sets the <see cref="CancellationToken"/> for the whole test run.
        /// </summary>
        internal CancellationToken GlobalCancellationToken { get; set; }

        /// <summary>
        /// Gets a list of ITestActions set by upstream tests
        /// </summary>
        public List<ITestAction> UpstreamActions { get; }

        // TODO: Put in checks on all of these settings
        // with side effects so we only change them
        // if the value is different

        /// <summary>
        /// Saves or restores the CurrentCulture
        /// </summary>
        public CultureInfo CurrentCulture
        {
            get => _sandboxedThreadState.Culture;
            set
            {
                _sandboxedThreadState = _sandboxedThreadState.WithCulture(value);
                Thread.CurrentThread.CurrentCulture = value;
            }
        }

        /// <summary>
        /// Saves or restores the CurrentUICulture
        /// </summary>
        public CultureInfo CurrentUICulture
        {
            get => _sandboxedThreadState.UICulture;
            set
            {
                _sandboxedThreadState = _sandboxedThreadState.WithUICulture(value);
                Thread.CurrentThread.CurrentUICulture = value;
            }
        }

        /// <summary>
        /// Gets or sets the current <see cref="IPrincipal"/> for the Thread.
        /// </summary>
        public IPrincipal? CurrentPrincipal
        {
            get => _sandboxedThreadState.Principal;
            set
            {
                _sandboxedThreadState = _sandboxedThreadState.WithPrincipal(value);
                ThreadUtility.SetCurrentThreadPrincipal(value);
            }
        }

        /// <summary>
        /// The current head of the ValueFormatter chain, copied from MsgUtils.ValueFormatter
        /// </summary>
        public ValueFormatter CurrentValueFormatter { get; private set; }

        /// <summary>
        /// Identifies non-null values that null and equality constraints treat as null,
        /// or <see langword="null"/> if none were added.
        /// </summary>
        internal NullEquivalents? CurrentNullEquivalents { get; private set; }

        /// <summary>
        /// If true, all tests must run on the same thread. No new thread may be spawned.
        /// </summary>
        public bool IsSingleThreaded { get; set; }

        /// <summary>
        /// The number of times the current test has been scheduled for execution.
        /// Currently only being executed in a test using the <see cref="RetryAttribute"/>
        /// </summary>
        public int CurrentRepeatCount { get; set; }

        /// <summary>
        /// Hook Extension to support high level test extensions.
        /// </summary>
        public ExecutionHooks.ExecutionHooks ExecutionHooks =>
            _executionHooks ?? throw new InvalidOperationException("Execution hooks have not been enabled for this context.");

        /// <summary>
        /// Property indicating whether execution hooks are enabled.
        /// </summary>
        internal bool ExecutionHooksEnabled => _executionHooks is not null;

        /// <summary>
        /// The filtered list of tests that will run under the current suite.
        /// Set immediately before OneTimeSetUp executes; null at all other times.
        /// </summary>
        internal IReadOnlyList<ITest>? ActiveTests => _activeTests?.Value;

        private Lazy<IReadOnlyList<ITest>>? _activeTests;

        internal void SetActiveTests(Func<IReadOnlyList<ITest>> factory)
            => _activeTests = new Lazy<IReadOnlyList<ITest>>(factory);

        #endregion

        #region Instance Methods

        /// <summary>
        /// Get or Create if necessary the Hook Extension instance to support high level test extensions.
        /// </summary>
        internal ExecutionHooks.ExecutionHooks GetOrCreateExecutionHooks() => _executionHooks ??= new ExecutionHooks.ExecutionHooks();

        /// <summary>
        /// Record any changes in the environment made by
        /// the test code in the execution context so it
        /// will be passed on to lower level tests.
        /// </summary>
        [MemberNotNull(nameof(_sandboxedThreadState))]
        public void UpdateContextFromEnvironment()
        {
            _sandboxedThreadState = SandboxedThreadState.Capture();
        }

        /// <summary>
        /// Set up the execution environment to match a context.
        /// Note that we may be running on the same thread where the
        /// context was initially created or on a different thread.
        /// </summary>
        public void EstablishExecutionEnvironment()
        {
            _sandboxedThreadState.Restore();
            CurrentContext = this;
        }

        /// <summary>
        /// Increments the assert count by one.
        /// </summary>
        public void IncrementAssertCount()
        {
            Interlocked.Increment(ref _assertCount);
        }

        /// <summary>
        /// Increments the assert count by a specified amount.
        /// </summary>
        public void IncrementAssertCount(int count)
        {
            // TODO: Temporary implementation
            while (count-- > 0)
                Interlocked.Increment(ref _assertCount);
        }

        /// <summary>
        /// Adds a new ValueFormatterFactory to the chain of formatters
        /// </summary>
        /// <param name="formatterFactory">The new factory</param>
        public void AddFormatter(ValueFormatterFactory formatterFactory)
        {
            CurrentValueFormatter = formatterFactory(CurrentValueFormatter);
        }

        /// <summary>
        /// Treats non-null values of type <typeparamref name="TSupported"/> for which
        /// <paramref name="isNullEquivalent"/> returns true as null in null and equality constraints,
        /// and formats them as <paramref name="formattedValue"/> in failure messages.
        /// Predicates added earlier still apply.
        /// </summary>
        /// <typeparam name="TSupported">The type the predicate applies to, which also applies to types derived from it.
        /// It can't be an interface, <see cref="object"/>, <see cref="ValueType"/>, <see cref="Enum"/>,
        /// a type that NUnit compares with its default equality or a dedicated constraint (a string, primitive, enum,
        /// other numeric type, <see cref="DateTime"/>, <see cref="DateTimeOffset"/>, <see cref="TimeSpan"/>,
        /// or a tuple of those),
        /// an <see cref="ArraySegment{T}"/>, or a <see cref="Nullable{T}"/>.</typeparam>
        /// <param name="isNullEquivalent">Returns true for a value that is equivalent to null.</param>
        /// <param name="formattedValue">How failure messages show a null-equivalent value.
        /// Defaults to <c>null</c> followed by the type name.</param>
        /// <exception cref="ArgumentException"><typeparamref name="TSupported"/> is one of the excluded types.</exception>
        public void AddNullEquivalent<TSupported>(Func<TSupported, bool> isNullEquivalent, string? formattedValue = null)
        {
            ArgumentNullException.ThrowIfNull(isNullEquivalent);

            Type type = typeof(TSupported);
            if (type == typeof(object) || type == typeof(ValueType) || type == typeof(Enum) || type.IsInterface)
                throw new ArgumentException("Add it for the concrete or base class that has null-equivalent values, not for an interface, object, ValueType or Enum.");

            if (Nullable.GetUnderlyingType(type) is Type underlyingType)
            {
                throw new ArgumentException(
                    $"A non-null {type} is boxed as its underlying type, so the predicate would never be called. Add it for {underlyingType} instead.");
            }

            if (!type.CanBeNullEquivalent())
            {
                throw new ArgumentException(
                    $"Values of type {type} are compared with their default equality or a dedicated constraint and can't be treated as null.");
            }

            CurrentNullEquivalents = NullEquivalents.Add(CurrentNullEquivalents, type, value => isNullEquivalent((TSupported)value));
            _anyNullEquivalentsAdded = true;

            string formatted = formattedValue ?? $"null {type.GetDisplayName()}";
            AddFormatter(next => value => value is TSupported supported && isNullEquivalent(supported)
                ? formatted
                : next(value));
        }

        /// <summary>
        /// Returns true if <paramref name="value"/> is null, or is equivalent to null
        /// according to the predicates added to the current context.
        /// </summary>
        internal static bool IsNullOrNullEquivalent([NotNullWhen(false)] object? value)
        {
            if (value is null)
                return true;

            NullEquivalents? nullEquivalents = GetNullEquivalents();

            return nullEquivalents is not null && nullEquivalents.IsNullEquivalent(value);
        }

        /// <summary>
        /// The null-equivalent predicates of the current context, or <see langword="null"/> if none were added.
        /// </summary>
        internal static NullEquivalents? GetNullEquivalents() => _anyNullEquivalentsAdded ? CurrentContext.CurrentNullEquivalents : null;

        // Equality constraints look up the null-equivalent predicates for every compared pair.
        // Until a test adds one, skip reading the current context.
        private static volatile bool _anyNullEquivalentsAdded;

        private TestExecutionContext CreateIsolatedContext()
        {
            var context = new TestExecutionContext(this);

            if (context.CurrentTest is not null)
                context.CurrentResult = context.CurrentTest.MakeTestResult();

            context.TestWorker = TestWorker;

            return context;
        }

        /// <summary>
        /// Sends a message from test to listeners. This message is not kind of test output and doesn't go to test result.
        /// </summary>
        /// <param name="destination">A name recognized by the intended listeners.</param>
        /// <param name="message">A message to be sent</param>
        public void SendMessage(string destination, string message)
        {
            Listener?.SendMessage(new TestMessage(destination, message, CurrentTest.Id));
        }

        #endregion

        #region Nested IsolatedContext Class

        /// <summary>
        /// An IsolatedContext is used when running code
        /// that may effect the current result in ways that
        /// should not impact the final result of the test.
        /// A new TestExecutionContext is created with an
        /// initially clear result, which is discarded on
        /// exiting the context.
        /// </summary>
        /// <example>
        ///     using (new TestExecutionContext.IsolatedContext())
        ///     {
        ///         // Code that should not impact the result
        ///     }
        /// </example>
        public class IsolatedContext : IDisposable
        {
            private readonly TestExecutionContext _originalContext;

            /// <summary>
            /// Save the original current TestExecutionContext and
            /// make a new isolated context current.
            /// </summary>
            public IsolatedContext()
            {
                _originalContext = CurrentContext;
                CurrentContext = _originalContext.CreateIsolatedContext();
            }

            /// <summary>
            /// Restore the original TestExecutionContext.
            /// </summary>
            public void Dispose()
            {
                _originalContext.OutWriter?.Write(CurrentContext.CurrentResult?.Output);
                CurrentContext = _originalContext;
            }
        }

        #endregion

        #region Nested AdhocTestExecutionContext

        /// <summary>
        /// An AdhocTestExecutionContext is created whenever a context is needed
        /// but not available in CurrentContext. This happens when tests are run
        /// on an ad-hoc basis or Asserts are used outside of tests.
        /// </summary>
        public class AdhocContext : TestExecutionContext
        {
            /// <summary>
            /// Construct an AdhocTestExecutionContext, which is used
            /// whenever the current TestExecutionContext is found to be null.
            /// </summary>
            public AdhocContext()
            {
                // A constant name on typeof(AdhocContext), so that trimming tools keep AdhocTestMethod.
                var adhocTestMethod = typeof(AdhocContext).GetMethod(nameof(AdhocTestMethod), BindingFlags.NonPublic | BindingFlags.Instance)
                    ?? throw new InvalidOperationException($"Method {typeof(AdhocContext).FullName}.{nameof(AdhocTestMethod)} not found");
                CurrentTest = new TestMethod(new MethodWrapper(typeof(AdhocContext), adhocTestMethod));
                CurrentResult = CurrentTest.MakeTestResult();
            }

            private void AdhocTestMethod()
            {
            }
        }

        #endregion
    }
}
