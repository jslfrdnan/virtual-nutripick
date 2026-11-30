using NUnit.Framework;
using UnityEngine;
using NutriPick.Player;

namespace NutriPick.Tests
{
    public class VrLookTests
    {
        [Test]
        public void RelativeHeadIsIdentityWhenAttitudeDoesNotChange()
        {
            var attitude = Quaternion.Euler(12f, 34f, -8f);
            var relative = VrLookController.RelativeHead(attitude, attitude, 90f);
            Assert.That(Quaternion.Angle(Quaternion.identity, relative), Is.LessThan(0.01f));
        }

        [Test]
        public void RelativeHeadInvertsWhenAttitudesSwap()
        {
            var first = Quaternion.Euler(10f, 20f, 5f);
            var second = Quaternion.Euler(-15f, 70f, 12f);
            var forward = VrLookController.RelativeHead(second, first, 90f);
            var backward = VrLookController.RelativeHead(first, second, 90f);
            Assert.That(Quaternion.Angle(Quaternion.identity, forward * backward), Is.LessThan(0.01f));
        }
    }
}
