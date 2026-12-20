// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Globalization;

namespace NUnit.Framework.Tests.Attributes
{
    [TestFixture]
    public class SetCultureAttributeTests
    {
        private CultureInfo _originalCulture;
        private CultureInfo _originalUICulture;

        [SetUp]
        public void Setup()
        {
            _originalCulture = CultureInfo.CurrentCulture;
            _originalUICulture = CultureInfo.CurrentUICulture;
        }

        [Test, SetUICulture("fr-FR")]
        public void SetUICultureOnlyToFrench()
        {
            Assert.That(_originalCulture, Is.EqualTo(CultureInfo.CurrentCulture), "Culture should not change");
            Assert.That(CultureInfo.CurrentUICulture.Name, Is.EqualTo("fr-FR"), "UICulture not set correctly");
        }

        [Test, SetUICulture("fr-CA")]
        public void SetUICultureOnlyToFrenchCanadian()
        {
            Assert.That(_originalCulture, Is.EqualTo(CultureInfo.CurrentCulture), "Culture should not change");
            Assert.That(CultureInfo.CurrentUICulture.Name, Is.EqualTo("fr-CA"), "UICulture not set correctly");
        }

        [Test, SetUICulture("uk-UA")]
        public void SetUICultureOnlyToUkrainian()
        {
            Assert.That(_originalCulture, Is.EqualTo(CultureInfo.CurrentCulture), "Culture should not change");
            Assert.That(CultureInfo.CurrentUICulture.Name, Is.EqualTo("uk-UA"), "UICulture not set correctly");
        }

        [Test, SetCulture("fr-FR")]
        public void SetCultureOnlyToFrench()
        {
            Assert.That(_originalUICulture, Is.EqualTo(CultureInfo.CurrentUICulture), "UICulture should not change");
            Assert.That(CultureInfo.CurrentCulture.Name, Is.EqualTo("fr-FR"), "Culture not set correctly");
        }

        [Test, SetCulture("fr-FR"), SetUICulture("fr-FR")]
        public void SetBothCulturesToFrench()
        {
            Assert.That(CultureInfo.CurrentCulture.Name, Is.EqualTo("fr-FR"), "Culture not set correctly");
            Assert.That(CultureInfo.CurrentUICulture.Name, Is.EqualTo("fr-FR"), "UICulture not set correctly");
        }

        [Test, SetCulture("fr-CA"), SetUICulture("fr-CA")]
        public void SetBothCulturesToFrenchCanadian()
        {
            Assert.That(CultureInfo.CurrentCulture.Name, Is.EqualTo("fr-CA"), "Culture not set correctly");
            Assert.That(CultureInfo.CurrentUICulture.Name, Is.EqualTo("fr-CA"), "UICulture not set correctly");
        }

        [Test, SetCulture("uk-UA"), SetUICulture("uk-UA")]
        public void SetBothCulturesToUkrainian()
        {
            Assert.That(CultureInfo.CurrentCulture.Name, Is.EqualTo("uk-UA"), "Culture not set correctly");
            Assert.That(CultureInfo.CurrentUICulture.Name, Is.EqualTo("uk-UA"), "UICulture not set correctly");
        }

        [Test, SetCulture("fr-FR"), SetUICulture("fr-CA")]
        public void SetMixedCulturesToFrenchAndUIFrenchCanadian()
        {
            Assert.That(CultureInfo.CurrentCulture.Name, Is.EqualTo("fr-FR"), "Culture not set correctly");
            Assert.That(CultureInfo.CurrentUICulture.Name, Is.EqualTo("fr-CA"), "UICulture not set correctly");
        }

        [Test, SetCulture("uk-UA"), SetUICulture("en-US")]
        public void SetMixedCulturesToUkrainianAndUIEnglishUS()
        {
            Assert.That(CultureInfo.CurrentCulture.Name, Is.EqualTo("uk-UA"), "Culture not set correctly");
            Assert.That(CultureInfo.CurrentUICulture.Name, Is.EqualTo("en-US"), "UICulture not set correctly");
        }

        [TestFixture, SetCulture("uk-UA"), SetUICulture("uk-UA")]
        public class NestedBehavior
        {
            [Test]
            public void InheritedUkrainian()
            {
                Assert.That(CultureInfo.CurrentCulture.Name, Is.EqualTo("uk-UA"), "Culture not set correctly");
                Assert.That(CultureInfo.CurrentUICulture.Name, Is.EqualTo("uk-UA"), "UICulture not set correctly");
            }

            [Test, SetUICulture("fr-FR")]
            public void InheritedUkrainianWithUIFrench()
            {
                Assert.That(CultureInfo.CurrentCulture.Name, Is.EqualTo("uk-UA"), "Culture not set correctly");
                Assert.That(CultureInfo.CurrentUICulture.Name, Is.EqualTo("fr-FR"), "UICulture not set correctly");
            }
        }

        [Test, SetCulture("de-DE")]
        public void UseWithParameterizedTest()
        {
            // Get platform-specific culture formatting behavior
            var expectedResult = new DateTime(2010, 6, 1).ToString(new CultureInfo("de-DE"));

            Assert.That(new DateTime(2010, 6, 1).ToString(), Is.EqualTo(expectedResult));
        }
    }
}
