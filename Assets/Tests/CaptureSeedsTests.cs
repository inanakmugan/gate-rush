using System;
using System.Linq;
using GateRush.Capture.Editor;
using GateRush.Meta;
using GateRush.Runtime;
using GateRush.Serialization;
using GateRush.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// The saves Capture All Screens starts its scenarios from: built from
    /// the real Meta Config and level files, each round-trips through the
    /// game's own <see cref="JsonSaveCodec"/> with every section equal, and
    /// each holds what its scenario relies on.
    /// </summary>
    public sealed class CaptureSeedsTests
    {
        private const string MetaConfigPath = "Assets/Config/MetaConfig.asset";
        private const string ThemeConfigPath = "Assets/Config/ThemeConfig.asset";

        private static readonly DateTime Now = new DateTime(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

        private MetaRules rules;
        private CaptureGameData data;
        private CaptureSeedBook book;
        private CaptureSettings settings;

        [SetUp]
        public void SetUp()
        {
            rules = AssetDatabase.LoadAssetAtPath<MetaConfig>(MetaConfigPath).ToRules();
            CaptureGameData.TryReadPaintings(AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath), out var paintings, out var paintingError);
            Assert.IsNotNull(paintings, paintingError);
            Assert.IsTrue(CaptureGameData.TryFromResources(rules, paintings, out data, out var error), error);
            settings = ScriptableObject.CreateInstance<CaptureSettings>();
            book = new CaptureSeedBook(settings.ToChoices(), data, rules);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(settings);
        }

        [Test]
        public void Encode_EverySeed_RoundTripsWithEverySectionEqual()
        {
            var codec = new JsonSaveCodec();

            foreach (var seed in book.All())
            {
                var expected = book.ToSaveData(seed, Now);
                var text = book.Encode(seed, Now);
                var isDecoded = codec.TryDecode(text, rules, out var actual, out var problem, out var resets);

                Assert.IsTrue(isDecoded, $"{seed.Name}: {problem}");
                Assert.IsEmpty(resets, seed.Name);
                CollectionAssert.AreEqual(expected.Completed.Ids, actual.Completed.Ids, seed.Name);
                Assert.AreEqual(expected.Sound.IsOn, actual.Sound.IsOn, seed.Name);
                Assert.AreEqual(expected.Wallet.Balance, actual.Wallet.Balance, seed.Name);
                Assert.AreEqual(expected.Wallet.LifetimeEarned, actual.Wallet.LifetimeEarned, seed.Name);
                Assert.AreEqual(expected.Lives.StoredCount, actual.Lives.StoredCount, seed.Name);
                Assert.AreEqual(expected.Lives.RegenStartUtc, actual.Lives.RegenStartUtc, seed.Name);
                foreach (var kind in CaptureGameData.JokerKinds)
                {
                    Assert.AreEqual(expected.Jokers.CountOf(kind), actual.Jokers.CountOf(kind), $"{seed.Name}: {kind}");
                }

                Assert.AreEqual(expected.Streak.Current, actual.Streak.Current, seed.Name);
                Assert.AreEqual(expected.Streak.Best, actual.Streak.Best, seed.Name);
                Assert.AreEqual(expected.Campaign.Position, actual.Campaign.Position, seed.Name);
                Assert.AreEqual(expected.Profile.Name, actual.Profile.Name, seed.Name);
                Assert.AreEqual(expected.Profile.AvatarId, actual.Profile.AvatarId, seed.Name);
                Assert.AreEqual(expected.Haptics.IsOn, actual.Haptics.IsOn, seed.Name);
            }
        }

        [Test]
        public void CampaignAt_Level_CompletesEveryEarlierLevel()
        {
            var level = data.LevelCount;

            var save = book.ToSaveData(book.CampaignAt(level), Now);

            Assert.AreEqual(level - 1, save.Campaign.Position);
            Assert.AreEqual(level - 1, save.Completed.Ids.Count);
        }

        [Test]
        public void Finished_IsPastTheLastLevel()
        {
            var save = book.ToSaveData(book.Finished, Now);

            Assert.AreEqual(data.LevelCount, save.Campaign.Position);
        }

        [Test]
        public void NoLives_HoldsNoLife()
        {
            var save = book.ToSaveData(book.NoLives, Now);

            Assert.AreEqual(0, save.Lives.CountAt(Now));
        }

        [Test]
        public void LivesNotFull_IsBelowTheCap()
        {
            var save = book.ToSaveData(book.LivesNotFull, Now);

            Assert.Less(save.Lives.CountAt(Now), rules.LifeCap);
            Assert.Greater(save.Lives.CountAt(Now), 0);
        }

        [Test]
        public void JokersPriced_HoldsNoJokerAndGoldForEach()
        {
            var save = book.ToSaveData(book.JokersPriced, Now);

            foreach (var kind in CaptureGameData.JokerKinds)
            {
                Assert.AreEqual(0, save.Jokers.CountOf(kind), kind.ToString());
                Assert.GreaterOrEqual(save.Wallet.Balance, rules.JokerPrice(kind), kind.ToString());
            }
        }

        [Test]
        public void StreakAllCollected_ReachesTheLastRewardAndNoFurther()
        {
            var save = book.ToSaveData(book.StreakAllCollected, Now);

            var progress = StreakProgress.Of(save.Streak.Current, rules.StreakRewards);

            Assert.That(rules.StreakRewards.Count, Is.GreaterThan(0), "the shipped table has rewards");
            Assert.AreEqual(rules.StreakRewards.Max(reward => reward.Wins), save.Streak.Current, "exactly the last reward's wins");
            Assert.That(progress.States, Has.All.EqualTo(StreakRewardState.Collected), "every reward collected, so the fill reaches the last marker");
            Assert.IsNull(progress.NextReward, "no reward left");
        }

        [Test]
        public void StreakPastLast_IsOneWinPastTheLastReward()
        {
            var save = book.ToSaveData(book.StreakPastLast, Now);

            Assert.AreEqual(rules.StreakRewards.Max(reward => reward.Wins) + 1, save.Streak.Current);
        }

        [Test]
        public void NoGold_IsShortOfEveryJoker()
        {
            var save = book.ToSaveData(book.NoGold, Now);

            foreach (var kind in CaptureGameData.JokerKinds)
            {
                Assert.Less(save.Wallet.Balance, rules.JokerPrice(kind), kind.ToString());
                Assert.AreEqual(0, save.Jokers.CountOf(kind), kind.ToString());
            }
        }
    }
}
