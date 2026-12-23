using System;
using GateRush.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 51's <see cref="JokerFlight"/>: the Rocket leaves and
    /// arrives exactly, bends upward by its share of the distance, turns with
    /// its way, grows, leaves evenly spaced puffs that fade, and its impact's
    /// shake ends exactly at rest.
    /// </summary>
    public class JokerFlightTests
    {
        private const float Tolerance = 1e-3f;
        private const float Seconds = 0.5f;
        private const float GrowSeconds = 0.2f;
        private const float PuffSeconds = 0.3f;
        private const float StartScale = 0.5f;
        private const int Puffs = 4;

        private static readonly Vector2 Start = new Vector2(1f, -6f);
        private static readonly Vector2 Target = new Vector2(3f, 2f);

        private static JokerFlight Flight(
            Vector2? start = null, Vector2? target = null, float curveHeight = 0.2f, float seconds = Seconds,
            Func<float, float> ease = null) =>
            new JokerFlight(
                start ?? Start, target ?? Target, curveHeight, seconds, ease ?? (share => share), StartScale, GrowSeconds, Puffs, PuffSeconds);

        [Test]
        public void PositionAt_BeforeAndAfter_IsExactlyTheStartAndTheTarget()
        {
            var flight = Flight();

            Assert.AreEqual(Start, flight.PositionAt(-1f));
            Assert.AreEqual(Start, flight.PositionAt(0f));
            Assert.AreEqual(Target, flight.PositionAt(Seconds));
            Assert.AreEqual(Target, flight.PositionAt(Seconds * 2f));
        }

        [TestCase(-3f, 5f)]
        [TestCase(3f, 5f)]
        [TestCase(4f, 0f)]
        [TestCase(-4f, 0f)]
        public void PositionAt_Halfway_IsTheHeightsShareOfTheDistanceOffTheStraightLineAndNeverBelowIt(float x, float y)
        {
            const float height = 0.2f;
            var target = new Vector2(x, y);
            var flight = Flight(Vector2.zero, target, height);

            var off = flight.PositionAt(Seconds * 0.5f) - target * 0.5f;

            Assert.AreEqual(target.magnitude * height, off.magnitude, Tolerance);
            Assert.Greater(off.y, 0f, "bent upward");
            Assert.AreEqual(0f, Vector2.Dot(off, target.normalized), Tolerance, "straight off the line");
        }

        [Test]
        public void PositionAt_EasedIn_IsBehindALinearFlightHalfway()
        {
            var linear = Flight(curveHeight: 0f);
            var eased = Flight(curveHeight: 0f, ease: share => share * share);

            var ahead = Vector2.Distance(Start, linear.PositionAt(Seconds * 0.5f));
            var behind = Vector2.Distance(Start, eased.PositionAt(Seconds * 0.5f));

            Assert.Less(behind, ahead);
        }

        [Test]
        public void AngleAt_AlongTheCurve_IsTheWayItMoves()
        {
            const float step = 1e-3f;
            var flight = Flight();

            foreach (var time in new[] { 0.1f, 0.25f, 0.4f })
            {
                var way = flight.PositionAt(time + step) - flight.PositionAt(time - step);
                var expected = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;

                Assert.AreEqual(0f, Mathf.DeltaAngle(expected, flight.AngleAt(time)), 1f, $"at {time} s");
            }
        }

        [Test]
        public void Flight_NoDistanceOrNoTime_IsAtTheTargetAndFacesUpWithoutAWay()
        {
            var still = Flight(Target, Target);
            var instant = Flight(seconds: 0f);

            Assert.AreEqual(Target, still.PositionAt(Seconds * 0.5f));
            Assert.AreEqual(90f, still.AngleAt(Seconds * 0.5f), Tolerance);
            Assert.AreEqual(Target, instant.PositionAt(0f));
        }

        [Test]
        public void ScaleAt_GrowsFromTheStartScaleToFull()
        {
            var flight = Flight();

            Assert.AreEqual(StartScale, flight.ScaleAt(0f), Tolerance);
            Assert.That(flight.ScaleAt(GrowSeconds * 0.5f), Is.GreaterThan(StartScale).And.LessThan(1f));
            Assert.AreEqual(1f, flight.ScaleAt(GrowSeconds), Tolerance);
            Assert.AreEqual(1f, flight.ScaleAt(Seconds), Tolerance);
        }

        [Test]
        public void Puffs_EasedFlight_AreEvenlySpacedOnTheWayAndLiveTheirTimeOnce()
        {
            var flight = Flight(curveHeight: 0f, ease: share => share * share);
            var length = Vector2.Distance(Start, Target);

            for (var i = 0; i < flight.PuffCount; i++)
            {
                var along = Vector2.Distance(Start, flight.PuffPosition(i)) / length;
                Assert.AreEqual((i + 0.5f) / Puffs, along, Tolerance, $"puff {i}'s place, whatever the ease");
                Assert.Less(flight.PuffAge(i, 0f), 0f, $"puff {i} is not born at the start");
                Assert.AreEqual(1f, flight.PuffAge(i, Seconds + PuffSeconds), Tolerance, $"puff {i} has faded a puff's time after the arrival");
            }

            Assert.AreEqual(Puffs, flight.PuffCount);
        }

        [Test]
        public void ShakeAt_OverItsTime_LeavesRestAndEndsExactlyThere()
        {
            const float seconds = 0.2f;
            const int swings = 3;
            var reach = new Vector2(0.04f, 0.03f);
            var furthest = 0f;

            for (var time = 0f; time < seconds; time += 0.002f)
            {
                furthest = Mathf.Max(furthest, JokerFlight.ShakeAt(time, seconds, swings, reach).magnitude);
            }

            Assert.That(furthest, Is.GreaterThan(0f).And.LessThanOrEqualTo(reach.magnitude));
            Assert.AreEqual(Vector2.zero, JokerFlight.ShakeAt(-0.1f, seconds, swings, reach));
            Assert.AreEqual(Vector2.zero, JokerFlight.ShakeAt(0f, seconds, swings, reach));
            Assert.AreEqual(Vector2.zero, JokerFlight.ShakeAt(seconds, seconds, swings, reach));
        }

        [Test]
        public void Constructor_NoEaseNegativeTimeOrPuffs_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new JokerFlight(Start, Target, 0f, 1f, null, 1f, 0f, 0, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new JokerFlight(Start, Target, 0f, -1f, share => share, 1f, 0f, 0, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new JokerFlight(Start, Target, 0f, 1f, share => share, 1f, 0f, -1, 0f));
        }
    }
}
