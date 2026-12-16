using NUnit.Framework;
using UnityEngine;

namespace SINGLELIMIT.Tests
{
    /// <summary>
    /// Minimal EditMode smoke tests that verify the Unity Test Framework wiring.
    /// These tests intentionally do not depend on or modify game systems.
    /// </summary>
    public sealed class EditModeSmokeTests
    {
        [Test]
        public void IntegerAddition_ReturnsExpectedSum()
        {
            int result = 7 + 5;

            Assert.AreEqual(12, result);
        }

        [Test]
        public void ThresholdComparison_IncludesTheThresholdValue()
        {
            int currentValue = 10;
            int threshold = 10;

            Assert.IsTrue(currentValue >= threshold);
        }

        [Test]
        public void MathfClamp_NegativeValueReturnsMinimum()
        {
            float result = Mathf.Clamp(-4f, 0f, 10f);

            Assert.AreEqual(0f, result);
        }
    }
}
