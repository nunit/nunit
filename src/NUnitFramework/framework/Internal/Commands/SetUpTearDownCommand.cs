// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;

namespace NUnit.Framework.Internal.Commands
{
    /// <summary>
    /// SetUpTearDownCommand runs SetUp methods for a suite,
    /// runs the test and then runs TearDown methods.
    /// </summary>
    public class SetUpTearDownCommand : BeforeAndAfterTestCommand
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SetUpTearDownCommand"/> class.
        /// </summary>
        /// <param name="innerCommand">The inner command.</param>
        /// <param name="setUpTearDown">List of setup/teardown items</param>
        public SetUpTearDownCommand(TestCommand innerCommand, SetUpTearDownItem setUpTearDown)
            : base(innerCommand)
        {
            var testMethod = innerCommand.Test as TestMethod;
            Guard.ArgumentValid(testMethod is not null, "SetUpTearDownCommand may only apply to a TestMethod", nameof(innerCommand));
            testMethod.RequireParentFixture();
            ArgumentNullException.ThrowIfNull(setUpTearDown);

            BeforeTest = setUpTearDown.RunSetUp;

            AfterTest = setUpTearDown.RunTearDown;
        }
    }
}
