// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Globalization;
using NUnit.Framework.Constraints;
using NUnit.Framework.Internal;

namespace NUnit.Framework.Tests.Internal
{
    [TestFixture]
    public class TextMessageWriterTests
    {
        private static readonly string NL = Environment.NewLine;

        private TextMessageWriter _writer;

        [SetUp]
        public void SetUp()
        {
            _writer = new TextMessageWriter();
        }

        [TearDown]
        public void TearDown()
        {
            _writer.Dispose();
        }

        [Test]
        public void DisplayStringDifferences()
        {
            string s72 = "abcdefghijklmnopqrstuvwxyz1234567890ABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";
            string exp = "abcdefghijklmnopqrstuvwxyz1234567890ABCDEFGHIJKLMNOPQRSTUVWXY...";

            _writer.DisplayStringDifferences(s72, "abcde", 5, 5, false, false, true);
            string message = _writer.ToString();
            Assert.That(message, Is.EqualTo(
                TextMessageWriter.Pfx_Expected + Q(exp) + NL +
                TextMessageWriter.Pfx_Actual + Q("abcde") + NL +
                "  ----------------^" + NL));
        }

        [Test]
        public void DisplayStringDifferences_NoClipping()
        {
            string s72 = "abcdefghijklmnopqrstuvwxyz1234567890ABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";

            _writer.DisplayStringDifferences(s72, "abcde", 5, 5, false, false, false);
            string message = _writer.ToString();
            Assert.That(message, Is.EqualTo(
                TextMessageWriter.Pfx_Expected + Q(s72) + NL +
                TextMessageWriter.Pfx_Actual + Q("abcde") + NL +
                "  ----------------^" + NL));
        }

        [Test]
        public void DisplayStringDifferences_IgnoreWhiteSpace()
        {
            string expected = "abc def";
            string actual = "a b c d e g";

            _writer.DisplayStringDifferences(expected, actual, 6, 10, false, true, false);
            string message = _writer.ToString();
            string expectedMessage =
                TextMessageWriter.Pfx_Expected + Q(expected) + ", ignoring white-space" + NL +
                "  -----------------^" + NL +
                TextMessageWriter.Pfx_Actual + Q(actual) + NL +
                "  ---------------------^" + NL;
            Assert.That(message, Is.EqualTo(expectedMessage));
        }

        [Test]
        public void DisplayStringDifferences_FormatCharactersBeforeDifference()
        {
            string expected = "\u200E-\u200E32\u066B768";
            string actual = "\u200E-\u200E32\u066C768";

            _writer.DisplayStringDifferences(expected, actual, 5, 5, false, false, true);
            string message = _writer.ToString();

            Assert.That(message, Is.EqualTo(
                TextMessageWriter.Pfx_Expected + Q("\\u200e-\\u200e32\u066B768") + NL +
                TextMessageWriter.Pfx_Actual + Q("\\u200e-\\u200e32\u066C768") + NL +
                "  --------------------------^" + NL +
                "  Differing characters: expected \\u066b, but was \\u066c" + NL));
        }

        [Test]
        public void DisplayStringDifferences_MultipleLeadingFormatCharacters()
        {
            string expected = "\u200E\u200E\u200E\u200E\u200E\u200E\u200E\u200E\u200E768";
            string actual = "\u200E\u200E\u200E\u200E\u200E\u200E\u200E\u200E1768";

            _writer.DisplayStringDifferences(expected, actual, 8, 8, false, false, true);
            string message = _writer.ToString();

            Assert.That(message, Is.EqualTo(
                TextMessageWriter.Pfx_Expected + Q("\\u200e\\u200e\\u200e\\u200e\\u200e\\u200e\\u200e\\u200e\\u200e768") + NL +
                TextMessageWriter.Pfx_Actual + Q("\\u200e\\u200e\\u200e\\u200e\\u200e\\u200e\\u200e\\u200e1768") + NL +
                "  -----------------------------------------------------------^" + NL +
                "  Differing characters: expected \\u200e, but was \\u0031" + NL));
        }

        [Test]
        public void WriteMessageLine_EmbeddedZeroes()
        {
            string expected, message;

            expected = message = "here's an embedded zero \0, in me";
            expected = "  " + expected.Replace("\0", "\\0") + NL;

            _writer.WriteMessageLine(0, message, null);
            message = _writer.ToString();

            Assert.That(message, Is.EqualTo(expected));
        }

        [Test]
        public void WriteMessageLine_EmbeddedZeroesAsArgs()
        {
            string expected, message, arg0;

            message = "here's an embedded zero {0}, in my args";
            arg0 = "\0";
            expected = "  " + string.Format(message, arg0).Replace("\0", "\\0") + NL;

            _writer.WriteMessageLine(0, message, arg0);
            message = _writer.ToString();

            Assert.That(message, Is.EqualTo(expected));
        }

        [Test]
        public void WriteMessageLine_EmbeddedNonNullControlChars()
        {
            string expected, message;

            expected = message = "Here we have embedded control characters \b\f in the string!";

            _writer.WriteMessageLine(0, message, null);
            message = _writer.ToString();
            expected = "  " + expected.Replace("\0", "\\0") + NL;

            Assert.That(message, Is.EqualTo(expected));
        }

        [Test]
        public void WriteMessageLine_DisplayDifference_WhenActual_IsNull()
        {
            string message;
            var mockTolerance = new Tolerance("00:00:10");

            _writer.DisplayDifferences("2023-01-01 13:00:00", null, mockTolerance);
            message = _writer.ToString();

            Assert.That(message, Does.Not.Contain("Off by"));
        }

        [Test]
        public void WriteMessageLine_DisplayDifference_WhenExpected_IsNull()
        {
            string message;
            var mockTolerance = new Tolerance("00:00:10");

            _writer.DisplayDifferences(null, "2023-01-01 13:00:00", mockTolerance);
            message = _writer.ToString();

            Assert.That(message, Does.Not.Contain("Off by"));
        }

        [Test]
        public void DisplayDifferences_NaNDifference_HasNoOffByLine()
        {
            CultureInfo culture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo customCulture = new CultureInfo("en-US");
                customCulture.NumberFormat.NaNSymbol = "NAN_SYMBOL";

                CultureInfo.CurrentCulture = customCulture;

                _writer.DisplayDifferences(1.0, double.NaN, new Tolerance(0.0));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }

            Assert.That(_writer.ToString(), Does.Not.Contain("Off by"));
        }

        [Test]
        public void DisplayDifferences_CustomNaNFormatter_HasNoOffByLine()
        {
            TestContext.AddFormatter<double>(val =>
            {
                double d = (double)val;
                return double.IsNaN(d) ? "not-a-number" : d.ToString(CultureInfo.InvariantCulture);
            });

            _writer.DisplayDifferences(1.0, double.NaN, new Tolerance(0.0));

            Assert.That(_writer.ToString(), Does.Not.Contain("Off by"));
        }

#if !NETFRAMEWORK
        [Test]
        public void DisplayDifferences_HalfNaNDifference_HasNoOffByLine()
        {
            _writer.DisplayDifferences((Half)1, Half.NaN, new Tolerance((Half)0));

            Assert.That(_writer.ToString(), Does.Not.Contain("Off by"));
        }
#endif

        [Test]
        public void DisplayDifferences_NumericDifference_WritesOffByLine()
        {
            _writer.DisplayDifferences(1.0, 2.0, new Tolerance(0.0));

            Assert.That(_writer.ToString(), Is.EqualTo(
                TextMessageWriter.Pfx_Expected + "1.0d +/- 0.0d" + NL +
                TextMessageWriter.Pfx_Actual + "2.0d" + NL +
                TextMessageWriter.Pfx_Difference + "1.0d" + NL));
        }

        [Test]
        public void WriteMessageLine_DisplayDifference_WhenActual_IsNotNull()
        {
            string message;
            var mockTolerance = new Tolerance("00:00:10");

            _writer.DisplayDifferences("2023-01-01 13:00:00", "2023-01-01 13:00:12", mockTolerance);
            message = _writer.ToString();

            Assert.That(message, Does.Not.Contain("Off by"));
        }

        [Test]
        public void DisplayDifferences_Unsigned_LinearTolerance_NoUnderflow()
        {
            _writer.DisplayDifferences(1UL, 3UL, new Tolerance(1UL));
            string message = _writer.ToString();
            Assert.That(message, Is.EqualTo(
                TextMessageWriter.Pfx_Expected + "1 +/- 1" + NL +
                TextMessageWriter.Pfx_Actual + "3" + NL +
                TextMessageWriter.Pfx_Difference + "2" + NL));
        }

        [Test]
        public void DisplayDifferences_Unsigned_PercentTolerance_NoUnderflow()
        {
            _writer.DisplayDifferences(100UL, 120UL, new Tolerance(10.0).Percent);
            string message = _writer.ToString();
            Assert.That(message, Is.EqualTo(
                TextMessageWriter.Pfx_Expected + "100 +/- 10.0d Percent" + NL +
                TextMessageWriter.Pfx_Actual + "120" + NL +
                TextMessageWriter.Pfx_Difference + "20.0d Percent" + NL));
        }

        [Test]
        public void DisplayDifferences_Signed_LinearTolerance_NoOverflow()
        {
            _writer.DisplayDifferences(int.MaxValue, int.MinValue, new Tolerance(1));
            string message = _writer.ToString();
            Assert.That(message, Does.EndWith(TextMessageWriter.Pfx_Difference + "4294967295" + NL));
        }

        [Test]
        public void DisplayStringDifferences_AsciiMismatch_DoesNotDisplayCodePoints()
        {
            _writer.DisplayStringDifferences("cat", "bat", 0, false, false);

            string expected =
                TextMessageWriter.Pfx_Expected + Q("cat") + NL +
                TextMessageWriter.Pfx_Actual + Q("bat") + NL +
                "  -----------^" + NL;

            Assert.That(_writer.ToString(), Is.EqualTo(expected));
        }

        [Test]
        public void DisplayStringDifferences_NonAsciiMismatch_DisplaysCodePoints()
        {
            _writer.DisplayStringDifferences("\u200E-\u200E32\u066B768", "\u200E-\u200E32\u066C768", 5, false, false);

            string expected =
                TextMessageWriter.Pfx_Expected + Q("\\u200e-\\u200e32\u066B768") + NL +
                TextMessageWriter.Pfx_Actual + Q("\\u200e-\\u200e32\u066C768") + NL +
                "  --------------------------^" + NL +
                "  Differing characters: expected \\u066b, but was \\u066c" + NL;

            Assert.That(_writer.ToString(), Is.EqualTo(expected));
        }

        [Test]
        public void DisplayStringDifferences_ControlOrInvisibleCharMismatch_DisplaysCodePoints()
        {
            _writer.DisplayStringDifferences("a\u00A0b", "a b", 1, false, false);

            Assert.That(_writer.ToString(), Does.Contain("Differing characters: expected \\u00a0, but was \\u0020"));
        }

        [Test]
        public void DisplayStringDifferences_ClippedNonAsciiMismatch_DisplaysCorrectCodePoints()
        {
            string expected = new string('a', 50) + "\u066B" + new string('b', 50);
            string actual = new string('a', 50) + "\u066C" + new string('b', 50);

            _writer.DisplayStringDifferences(expected, actual, 50, false, true);

            Assert.That(_writer.ToString(), Does.Contain("Differing characters: expected \\u066b, but was \\u066c"));
        }

        [Test]
        public void DisplayStringDifferences_EndOfStringWithNonAscii_DisplaysEndOfString()
        {
            _writer.DisplayStringDifferences("abc\u200E", "abc", 3, false, false);

            Assert.That(_writer.ToString(), Does.Contain("Differing characters: expected \\u200e, but was <end of string>"));
        }

        [Test]
        public void DisplayStringDifferences_SurrogatePairMismatch_DisplaysSupplementaryCodePoints()
        {
            _writer.DisplayStringDifferences("a\U0001F600b", "a\U0001F601b", 1, false, false);

            Assert.That(_writer.ToString(), Does.Contain("Differing characters: expected \\U0001f600, but was \\U0001f601"));
        }

        private string Q(string s)
        {
            return "\"" + s + "\"";
        }
    }
}
