// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.UI;
using System.Xml;
using NUnit.Framework.Interfaces;

namespace NUnit.Framework.Internal
{
    /// <summary>
    /// TestProgressReporter translates ITestListener events into
    /// the async callbacks that are used to inform the client
    /// software about the progress of a test run.
    /// </summary>
    public sealed class TestProgressReporter : ITestListener
    {
        private static readonly Logger Log = InternalTrace.GetLogger("TestProgressReporter");

        private readonly ICallbackEventHandler _handler;

        // Every message is written by one reused fragment writer into one reused string builder.
        // A new XmlWriter per message allocates a 6K-char buffer, twice per test case.
        private readonly Lock _writerLock = new();
        private readonly StringBuilder _stringBuilder = new();
        private XmlWriter? _writer;

        /// <summary>
        /// Initializes a new instance of the <see cref="TestProgressReporter"/> class.
        /// </summary>
        /// <param name="handler">The callback handler to be used for reporting progress.</param>
        public TestProgressReporter(ICallbackEventHandler handler)
        {
            _handler = handler;
        }

        #region ITestListener Members

        /// <summary>
        /// Called when a test has just started
        /// </summary>
        /// <param name="test">The test that is starting</param>
        public void TestStarted(ITest test)
        {
            var message = WriteMessage(test, static (writer, test) => WriteTestStarted(writer, test));

            try
            {
                _handler.RaiseCallbackEvent(message);
            }
            catch (Exception ex)
            {
                Log.Error($"Exception processing {test.FullName}{Environment.NewLine}{ex}");
            }
        }

        private static void WriteTestStarted(XmlWriter writer, ITest test)
        {
            var parent = GetParent(test);
            var isSuite = test is TestSuite;
            writer.WriteStartElement(isSuite ? "start-suite" : "start-test");

            writer.WriteAttributeString("id", test.Id);
            writer.WriteAttributeString("parentId", parent is not null ? parent.Id : string.Empty);
            writer.WriteAttributeStringSafe("name", test.Name);
            writer.WriteAttributeStringSafe("fullname", test.FullName);
            writer.WriteAttributeStringSafe("type", test.TestType);

            if (isSuite)
            {
                // Only add framework-version for the Assembly start-suite
                if (test.TestType == "Assembly")
                {
                    writer.WriteAttributeString("framework-version", typeof(TestProgressReporter).Assembly.GetName().Version?.ToString());
                }
            }
            else
            {
                writer.WriteAttributeStringSafe("classname", test.ClassName ?? string.Empty);
                writer.WriteAttributeStringSafe("methodname", test.MethodName ?? string.Empty);
            }

            writer.WriteEndElement();
        }

        /// <summary>
        /// Called when a test has finished. Sends a result summary to the callback.
        /// </summary>
        /// <param name="result">The result of the test</param>
        public void TestFinished(ITestResult result)
        {
            var node = result.ToXml(false);
            var parent = GetParent(result.Test);
            node.AddAttribute("parentId", parent is not null ? parent.Id : string.Empty);

            var message = WriteMessage(node, static (writer, node) => node.WriteTo(writer));

            try
            {
                _handler.RaiseCallbackEvent(message);
            }
            catch (Exception ex)
            {
                Log.Error($"Exception processing {result.FullName}{Environment.NewLine}{ex}");
            }
        }

        /// <summary>
        /// Called when a test produces output for immediate display
        /// </summary>
        /// <param name="output">A TestOutput object containing the text to display</param>
        public void TestOutput(TestOutput output)
        {
            var message = WriteMessage(output, static (writer, output) => output.ToXml(writer));

            try
            {
                _handler.RaiseCallbackEvent(message);
            }
            catch (Exception ex)
            {
                Log.Error($"Exception processing TestOutput event{Environment.NewLine}{ex}");
            }
        }

        /// <summary>
        /// Called when a test produces a message to be sent to listeners
        /// </summary>
        /// <param name="message">A <see cref="TestMessage"/> object containing the text to send</param>
        public void SendMessage(TestMessage message)
        {
            var report = WriteMessage(message, static (writer, message) => message.ToXml(writer));

            try
            {
                _handler.RaiseCallbackEvent(report);
            }
            catch (Exception ex)
            {
                Log.Error($"Exception processing SendMessage event{Environment.NewLine}{ex}");
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Returns the parent test item for the target test item if it exists
        /// </summary>
        /// <param name="test"></param>
        /// <returns>parent test item</returns>
        private static ITest? GetParent(ITest test)
        {
            while (true)
            {
                var parent = test?.Parent;

                if (parent is null)
                {
                    return null;
                }

                if (parent.IsSuite)
                {
                    return parent;
                }

                test = parent;
            }
        }

        /// <summary>
        /// Writes one message as an XML fragment and returns it.
        /// </summary>
        /// <remarks>
        /// Events may come from several threads when they are not queued, so the shared
        /// writer is locked while a message is written; the handler is called outside the lock.
        /// </remarks>
        private string WriteMessage<TState>(TState state, Action<XmlWriter, TState> write)
        {
            lock (_writerLock)
            {
                _stringBuilder.Clear();
                var writer = _writer ??= XmlWriter.Create(new StringWriter(_stringBuilder, CultureInfo.InvariantCulture), XmlExtensions.FragmentWriterSettings);
                try
                {
                    write(writer, state);
                    writer.Flush();
                }
                catch
                {
                    // A writer that failed part-way stays in its error state: the next message gets a new one.
                    _writer = null;
                    throw;
                }

                return _stringBuilder.ToString();
            }
        }

        #endregion
    }
}
