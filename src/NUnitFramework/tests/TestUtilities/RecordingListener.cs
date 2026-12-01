// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System.Collections.Generic;
using NUnit.Framework.Interfaces;

namespace NUnit.Framework.Tests.TestUtilities
{
    /// <summary>
    /// Records TestStarted and TestFinished events as "Started name" and "Finished status name".
    /// </summary>
    internal sealed class RecordingListener : ITestListener
    {
        public List<string> Events { get; } = [];

        public void TestStarted(ITest test) => Events.Add($"Started {test.Name}");

        public void TestFinished(ITestResult result) => Events.Add($"Finished {result.ResultState.Status} {result.Name}");

        public void TestOutput(TestOutput output)
        {
        }

        public void SendMessage(TestMessage message)
        {
        }
    }
}
