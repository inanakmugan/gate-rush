using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GateRush.Capture.Editor;
using GateRush.Meta;
using GateRush.Runtime;
using GateRush.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// The image list of Capture All Screens: on the real data, names are
    /// unique and well formed, every level named is in the campaign, and
    /// there is exactly one card per mechanic and per joker; on small built
    /// data, the list follows the data; and the settings' problems name the
    /// field at fault.
    /// </summary>
    public sealed class CaptureShotListTests
    {
        private const string MetaConfigPath = "Assets/Config/MetaConfig.asset";
        private const string ThemeConfigPath = "Assets/Config/ThemeConfig.asset";

        private static readonly Regex NamePattern = new Regex("^[0-9]{2}_[0-9]{2}_[a-z0-9_]+$");

        private MetaRules rules;
        private CaptureGameData realData;
        private CaptureSettings settings;

        [SetUp]
        public void SetUp()
        {
            rules = AssetDatabase.LoadAssetAtPath<MetaConfig>(MetaConfigPath).ToRules();
            CaptureGameData.TryReadPaintings(AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeConfigPath), out var paintings, out var paintingError);
            Assert.IsNotNull(paintings, paintingError);
            Assert.IsTrue(CaptureGameData.TryFromResources(rules, paintings, out realData, out var error), error);
            settings = ScriptableObject.CreateInstance<CaptureSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(settings);
        }

        [Test]
        public void Problems_DefaultSettingsOnRealData_None()
        {
            var problems = settings.ToChoices().Problems(realData, rules);

            CollectionAssert.IsEmpty(problems);
        }

        [Test]
        public void Build_RealData_NamesUniqueAndWellFormed()
        {
            var list = CaptureShotList.Build(realData, settings.ToChoices());

            var names = list.Shots.Select(shot => shot.Name).Concat(list.Skipped.Select(entry => entry.Name)).ToList();
            CollectionAssert.AllItemsAreUnique(names);
            foreach (var name in names)
            {
                StringAssert.IsMatch(NamePattern.ToString(), name);
            }
        }

        [Test]
        public void Build_RealData_EveryLevelIsInTheCampaign()
        {
            var list = CaptureShotList.Build(realData, settings.ToChoices());

            foreach (var shot in list.Shots)
            {
                Assert.That(shot.Level, Is.InRange(0, realData.LevelCount), shot.Name);
            }

            foreach (var card in list.CardLevels)
            {
                Assert.That(card.Level, Is.InRange(1, realData.LevelCount));
            }
        }

        [Test]
        public void Build_RealData_OneCardPerMechanicAndPerJoker()
        {
            var list = CaptureShotList.Build(realData, settings.ToChoices());

            foreach (var mechanic in CaptureGameData.Mechanics)
            {
                Assert.AreEqual(1, Occurrences(list, CaptureShotList.MechanicCard(mechanic)), mechanic.ToString());
            }

            foreach (var kind in CaptureGameData.JokerKinds)
            {
                Assert.AreEqual(1, Occurrences(list, CaptureShotList.JokerCard(kind)), kind.ToString());
            }
        }

        [Test]
        public void Build_RealData_EveryCardIsShotAtExactlyOneLevel()
        {
            var list = CaptureShotList.Build(realData, settings.ToChoices());

            var cardShots = list.CardLevels.SelectMany(card => card.CardShots).ToList();
            CollectionAssert.AllItemsAreUnique(cardShots);
            foreach (var name in cardShots)
            {
                Assert.IsNotNull(list.Find(name), name);
            }
        }

        [Test]
        public void Build_BoardLevelThatIntroduces_TakesNoSecondBoardShot()
        {
            var data = SmallData(new[] { 1 }, Mechanics(3), Unlocks(2, 3, 3));
            var choices = Choices(new[] { 1, 2 });

            var list = CaptureShotList.Build(data, choices);

            Assert.IsNull(list.CardLevels.Single(card => card.Level == 1).BoardShot, "level 1 is a board level");
            Assert.IsNull(list.CardLevels.Single(card => card.Level == 2).BoardShot, "level 2 is a board level");
            Assert.IsNotNull(list.CardLevels.Single(card => card.Level == 3).BoardShot);
        }

        [Test]
        public void Build_AnotherPainting_AddsOneImageAndKeepsEveryName()
        {
            var before = CaptureShotList.Build(SmallData(new[] { 1 }, Mechanics(3), Unlocks(2, 3, 3)), Choices(new[] { 1 }));
            var after = CaptureShotList.Build(SmallData(new[] { 1, 2 }, Mechanics(3), Unlocks(2, 3, 3)), Choices(new[] { 1 }));

            var beforeNames = before.Shots.Select(shot => shot.Name).ToList();
            var afterNames = after.Shots.Select(shot => shot.Name).ToList();
            CollectionAssert.IsSubsetOf(beforeNames, afterNames);
            CollectionAssert.AreEquivalent(new[] { before.HomePainting(2) }, afterNames.Except(beforeNames));
        }

        [Test]
        public void Build_AMechanicInALevel_AddsItsCardAndThatLevelsBoard()
        {
            var plain = Mechanics(3);
            var withIce = Mechanics(3);
            withIce[2] = new[] { LevelMechanic.IceBlock };

            var before = CaptureShotList.Build(SmallData(new[] { 1 }, plain, Unlocks(2, 2, 2)), Choices(new[] { 1 }));
            var after = CaptureShotList.Build(SmallData(new[] { 1 }, withIce, Unlocks(2, 2, 2)), Choices(new[] { 1 }));

            var card = CaptureShotList.MechanicCard(LevelMechanic.IceBlock);
            Assert.IsNull(before.Find(card));
            Assert.IsTrue(before.Skipped.Any(entry => entry.Name == card));
            Assert.AreEqual(3, after.Find(card).Level);
            Assert.IsNotNull(after.Find(after.BoardIntroduction(3)));
            CollectionAssert.IsSubsetOf(before.Shots.Select(shot => shot.Name).ToList(), after.Shots.Select(shot => shot.Name).ToList());
        }

        [Test]
        public void Build_FirstJokerLevel_TakesTheMarkedJoker()
        {
            var list = CaptureShotList.Build(SmallData(new[] { 1 }, Mechanics(3), Unlocks(3, 2, 3)), Choices(new[] { 1 }));

            var marked = list.CardLevels.Single(card => card.IsMarkedJokerLevel);
            Assert.AreEqual(2, marked.Level);
            Assert.AreEqual(2, list.Find(CaptureShotList.JokerMarked).Level);
        }

        [Test]
        public void Build_JokerUnlockedFromTheStart_SkipsTheLockedBar()
        {
            var list = CaptureShotList.Build(SmallData(new[] { 1 }, Mechanics(3), Unlocks(1, 2, 3)), Choices(new[] { 1 }));

            Assert.IsNull(list.Find(CaptureShotList.JokersLocked));
            Assert.IsTrue(list.Skipped.Any(entry => entry.Name == CaptureShotList.JokersLocked));
        }

        [Test]
        public void Build_LevelNumbers_PaddedToTheCampaignsWidth()
        {
            var list = CaptureShotList.Build(realData, settings.ToChoices());

            var width = realData.LevelCount.ToString().Length;
            StringAssert.EndsWith("_" + 1.ToString().PadLeft(width, '0'), list.BoardCampaign(1));
        }

        [Test]
        public void Problems_JokerBarLevelBeforeAnUnlock_NamesTheField()
        {
            var choices = Choices(new[] { 1 }, jokerBarLevel: 1);

            var problems = choices.Problems(realData, rules);

            Assert.IsTrue(problems.Any(problem => problem.Contains("Joker Bar Level")));
        }

        [Test]
        public void Problems_BoardLevelOutsideTheCampaign_NamesTheField()
        {
            var choices = Choices(new[] { realData.LevelCount + 1 });

            var problems = choices.Problems(realData, rules);

            Assert.IsTrue(problems.Any(problem => problem.Contains("Board Levels")));
        }

        [Test]
        public void Problems_AcceptedRefusedName_NamesTheField()
        {
            var choices = Choices(new[] { 1 }, refusedName: "Player");

            var problems = choices.Problems(realData, rules);

            Assert.IsTrue(problems.Any(problem => problem.Contains("Refused Name")));
        }

        [Test]
        public void Problems_LivesMissingAboveTheCap_NamesTheField()
        {
            var choices = Choices(new[] { 1 }, livesMissing: rules.LifeCap + 1);

            var problems = choices.Problems(realData, rules);

            Assert.IsTrue(problems.Any(problem => problem.Contains("Lives Missing")));
        }

        [TestCase(-0.1f)]
        [TestCase(1f)]
        [TestCase(float.NaN)]
        public void Problems_ShotFractionOutsideTheEffect_NamesTheField(float fraction)
        {
            var choices = Choices(new[] { 1 }, rocketImpactShotFraction: fraction);

            var problems = choices.Problems(realData, rules);

            Assert.IsTrue(problems.Any(problem => problem.Contains("Rocket Impact Shot Fraction")));
        }

        [Test]
        public void Build_JokerEffects_AreShotAtTheLevelWhereEveryJokerIsUnlocked()
        {
            var choices = settings.ToChoices();

            var list = CaptureShotList.Build(realData, choices);

            foreach (var name in new[] { CaptureShotList.RocketInFlight, CaptureShotList.RocketImpact, CaptureShotList.BroomHalfway })
            {
                Assert.AreEqual(choices.JokerBarLevel, list.Find(name).Level, name);
            }
        }

        private static int Occurrences(CaptureShotList list, string name) =>
            list.Shots.Count(shot => shot.Name == name) + list.Skipped.Count(entry => entry.Name == name);

        private CaptureChoices Choices(
            int[] boardLevels, int jokerBarLevel = 0, string refusedName = "Player#1", int livesMissing = 1,
            float? rocketImpactShotFraction = null)
        {
            var defaults = settings.ToChoices();
            return new CaptureChoices(
                defaults.Width,
                defaults.Height,
                defaults.GameViewEntryName,
                defaults.TimeoutSeconds,
                defaults.SettleFrames,
                defaults.ScreensFolder,
                boardLevels,
                1,
                1,
                defaults.MidCampaignStreak,
                jokerBarLevel > 0 ? jokerBarLevel : defaults.JokerBarLevel,
                defaults.HeldJokers,
                livesMissing,
                refusedName,
                defaults.TimeBonusShotFraction,
                defaults.RocketFlightShotFraction,
                rocketImpactShotFraction ?? defaults.RocketImpactShotFraction,
                defaults.BroomShotFraction);
        }

        private static IReadOnlyCollection<LevelMechanic>[] Mechanics(int levels)
        {
            var mechanics = new IReadOnlyCollection<LevelMechanic>[levels];
            for (var i = 0; i < levels; i++)
            {
                mechanics[i] = Array.Empty<LevelMechanic>();
            }

            return mechanics;
        }

        private static Dictionary<JokerKind, int> Unlocks(int clock, int rocket, int broom) =>
            new Dictionary<JokerKind, int> { { JokerKind.Clock, clock }, { JokerKind.Rocket, rocket }, { JokerKind.Broom, broom } };

        private static CaptureGameData SmallData(int[] paintings, IReadOnlyCollection<LevelMechanic>[] mechanics, Dictionary<JokerKind, int> unlocks)
        {
            var names = new List<string>();
            var ids = new List<int>();
            for (var i = 0; i < mechanics.Length; i++)
            {
                names.Add("level-" + (i + 1));
                ids.Add(i + 1);
            }

            return new CaptureGameData(names, ids, mechanics, unlocks, paintings);
        }
    }
}
