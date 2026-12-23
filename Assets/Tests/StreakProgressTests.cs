using System;
using System.Linq;
using GateRush.Meta;
using GateRush.UI;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 37's <see cref="StreakProgress"/> as Module 50 draws it:
    /// for each streak of the default table of D61, the next reward, the wins
    /// left to it, each reward's state and how far the fill runs between the
    /// design's marker places; an empty table and a table of one reward; a
    /// threshold reached turns Collected and the following reward Next; a
    /// reward is Collected exactly when the fill reaches its marker; the
    /// markers' places for the design's three, for more, and for too many to
    /// keep apart; and the argument checks.
    /// </summary>
    /// <remarks>
    /// States are written as one letter each: C for Collected, N for Next, A
    /// for Ahead. The track is the Home streak panel's: 650 units from its
    /// start to the last marker, the first at 160, a pitch of 200 and a
    /// clearance of 116, so the design's three markers stand at 160, 360 and
    /// 650 (the panel's 400, 600 and 890).
    /// </remarks>
    public class StreakProgressTests
    {
        private const float Tolerance = 1e-3f;
        private const float Length = 650f;
        private const float FirstPlace = 160f;
        private const float Pitch = 200f;
        private const float Clearance = 116f;

        // No next reward.
        private const int None = 0;

        [TestCase(0, 3, 3, 0f, "NAA")]
        [TestCase(2, 3, 1, 106.6667f, "NAA")]
        [TestCase(3, 5, 2, 160f, "CNA")]
        [TestCase(4, 5, 1, 260f, "CNA")]
        [TestCase(5, 10, 5, 360f, "CCN")]
        [TestCase(9, 10, 1, 592f, "CCN")]
        [TestCase(10, None, 0, 650f, "CCC")]
        [TestCase(12, None, 0, 650f, "CCC")]
        public void Of_DefaultTable_ShowsTheStreak(int streak, int nextWins, int winsToNext, float fill, string states)
        {
            var progress = StreakProgress.Of(streak, DefaultTable());
            var places = DesignPlaces(DefaultTable().Length);

            var filled = progress.FillLength(places);

            Assert.AreEqual(nextWins, progress.NextReward?.Wins ?? None, "the next reward's wins");
            Assert.AreEqual(winsToNext, progress.WinsToNext, "the wins left");
            Assert.AreEqual(fill, filled, Tolerance, "the fill, even between neighbouring stops");
            Assert.AreEqual(states, Letters(progress), "the states");
        }

        [Test]
        public void Of_EmptyTable_NoNextRewardAndAnEmptyBar()
        {
            var progress = StreakProgress.Of(4, Array.Empty<StreakReward>());

            var filled = progress.FillLength(Array.Empty<float>());

            Assert.IsNull(progress.NextReward);
            Assert.AreEqual(0, progress.WinsToNext);
            Assert.AreEqual(0f, filled);
            Assert.IsEmpty(progress.States);
        }

        [TestCase(1, 2, 325f, "N", TestName = "Of_OneRewardBelowIt_IsNextAndHalfFilled")]
        [TestCase(2, None, 650f, "C", TestName = "Of_OneRewardReached_IsCollectedAndFull")]
        public void Of_OneReward_ShowsIt(int streak, int nextWins, float fill, string states)
        {
            var table = new[] { new StreakReward(2, JokerKind.Rocket, 1) };
            var progress = StreakProgress.Of(streak, table);

            var filled = progress.FillLength(DesignPlaces(table.Length));

            Assert.AreEqual(nextWins, progress.NextReward?.Wins ?? None);
            Assert.AreEqual(fill, filled, Tolerance);
            Assert.AreEqual(states, Letters(progress));
        }

        [Test]
        public void Of_ReachingAThreshold_MakesItCollectedAndTheFollowingNext()
        {
            var before = StreakProgress.Of(4, DefaultTable());
            var after = StreakProgress.Of(5, DefaultTable());

            Assert.AreEqual(StreakRewardState.Next, before.States[1]);
            Assert.AreEqual(StreakRewardState.Collected, after.States[1]);
            Assert.AreEqual(StreakRewardState.Next, after.States[2]);
            Assert.AreEqual(JokerKind.Broom, after.NextReward?.Joker);
        }

        [Test]
        public void FillLength_EveryStreak_ReachesAMarkerExactlyWhenItsRewardIsCollected()
        {
            var places = DesignPlaces(DefaultTable().Length);

            for (var streak = 0; streak <= 12; streak++)
            {
                var progress = StreakProgress.Of(streak, DefaultTable());
                var filled = progress.FillLength(places);

                for (var i = 0; i < places.Count; i++)
                {
                    var isReached = filled >= places[i] - Tolerance;
                    var isCollected = progress.States[i] == StreakRewardState.Collected;
                    Assert.AreEqual(isCollected, isReached, $"streak {streak}, marker {i}");
                }
            }
        }

        [Test]
        public void FillLength_PlacesNotOnePerReward_Throws()
        {
            var progress = StreakProgress.Of(4, DefaultTable());

            Assert.Throws<ArgumentException>(() => progress.FillLength(new[] { Length }));
        }

        [Test]
        public void Places_DesignsThreeMarkers_AreAtTheDesignsPlaces()
        {
            var places = DesignPlaces(3);

            Assert.That(places, Is.EqualTo(new[] { 160f, 360f, 650f }).Within(Tolerance));
        }

        [Test]
        public void Places_FourMarkers_RunEvenlyFromTheFirstToTheLast()
        {
            var places = DesignPlaces(4);

            Assert.That(places, Is.EqualTo(new[] { 160f, 323.3333f, 486.6667f, 650f }).Within(Tolerance));
        }

        [Test]
        public void Places_SixMarkers_MoveTheFirstBackToKeepTheClearance()
        {
            var places = DesignPlaces(6);

            Assert.That(places, Is.EqualTo(new[] { 70f, 186f, 302f, 418f, 534f, 650f }).Within(Tolerance));
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void Places_WhileTheTrackHasRoom_NeighboursKeepTheClearanceAndTheLastIsAtTheEnd(int count)
        {
            var places = DesignPlaces(count);

            Assert.AreEqual(Length, places[count - 1], Tolerance, "the last at the track's end");
            Assert.That(places[0], Is.GreaterThanOrEqualTo(0f), "the first on the track");
            for (var i = 1; i < count; i++)
            {
                Assert.That(places[i] - places[i - 1], Is.GreaterThanOrEqualTo(Clearance - Tolerance), $"markers {i - 1} and {i}");
            }
        }

        [Test]
        public void Places_TooManyToKeepApart_SpreadEvenlyFromTheTracksStart()
        {
            var places = DesignPlaces(7);

            Assert.AreEqual(0f, places[0], Tolerance, "the first at the track's start");
            Assert.AreEqual(Length / 6f, places[1] - places[0], Tolerance, "evenly");
            Assert.AreEqual(Length, places[6], Tolerance);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void Places_NoneOrOne_IsEmptyOrAtTheEnd(int count)
        {
            var places = DesignPlaces(count);

            Assert.That(places, Is.EqualTo(Enumerable.Repeat(Length, count).ToArray()));
        }

        [Test]
        public void Places_NegativeCount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StreakProgress.Places(-1, Length, FirstPlace, Pitch, Clearance));
        }

        [Test]
        public void Of_NegativeStreak_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StreakProgress.Of(-1, DefaultTable()));
        }

        [Test]
        public void Of_NullTable_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => StreakProgress.Of(0, null));
        }

        private static System.Collections.Generic.IReadOnlyList<float> DesignPlaces(int count) =>
            StreakProgress.Places(count, Length, FirstPlace, Pitch, Clearance);

        /// <summary>The reward table of D61: 1 Clock at 3 wins, 1 Rocket at 5, 1 Broom at 10.</summary>
        private static StreakReward[] DefaultTable() => new[]
        {
            new StreakReward(3, JokerKind.Clock, 1),
            new StreakReward(5, JokerKind.Rocket, 1),
            new StreakReward(10, JokerKind.Broom, 1)
        };

        private static string Letters(StreakProgress progress) =>
            new string(progress.States.Select(Letter).ToArray());

        private static char Letter(StreakRewardState state)
        {
            switch (state)
            {
                case StreakRewardState.Collected:
                    return 'C';
                case StreakRewardState.Next:
                    return 'N';
                default:
                    return 'A';
            }
        }
    }
}
