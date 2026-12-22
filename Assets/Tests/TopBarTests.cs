using System;
using System.Collections.Generic;
using GateRush.Meta;
using GateRush.Platform;
using GateRush.Runtime;
using GateRush.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="TopBar"/> (Modules 35 and 50): Show writes the lives
    /// count and their status, a later Show replaces them as a refresh does,
    /// and an unassigned part is reported as missing. The player's name is
    /// shown in Profile only, so the bar holds no name label.
    /// </summary>
    /// <remarks>
    /// The bar is built from code with the fields the UI builder wires, so
    /// these tests read no asset. The states come from
    /// <see cref="SaveFixture"/>: a save with every field set, and a new
    /// player's, with full lives.
    /// </remarks>
    public class TopBarTests
    {
        private static readonly DateTime Noon = new DateTime(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);

        private GameObject root;
        private UiConfig config;
        private AvatarCatalog catalog;
        private TopBar topBar;
        private TMP_Text livesCount;
        private TMP_Text livesStatus;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<UiConfig>();
            catalog = ScriptableObject.CreateInstance<AvatarCatalog>();
            root = new GameObject("Top Bar", typeof(RectTransform));
            topBar = BuildTopBar(root, out livesCount, out livesStatus);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void Show_State_ShowsItsLivesCountAndStatus()
        {
            var state = StateOf(SaveFixture.EveryField());

            topBar.Show(state, config, catalog);

            Assert.AreEqual(HomeTexts.LivesCount(state.Lives, config), livesCount.text);
            Assert.AreEqual(HomeTexts.LivesStatus(state.UntilNextLife, config), livesStatus.text);
        }

        [Test]
        public void Show_AgainWithFullLives_ShowsTheFullStatus()
        {
            topBar.Show(StateOf(SaveFixture.EveryField()), config, catalog);
            var full = StateOf(SaveFixture.NewPlayerSave(CompletedLevels.Of(Array.Empty<int>()), new SoundSetting()));

            topBar.Show(full, config, catalog);

            Assert.AreEqual(HomeTexts.LivesCount(full.Lives, config), livesCount.text);
            Assert.AreEqual(HomeTexts.LivesStatus(full.UntilNextLife, config), livesStatus.text, "the refresh replaced the earlier status");
        }

        [Test]
        public void AddMissing_SettingsButtonUnassigned_ReportsIt()
        {
            SetReferences(topBar, ("settingsButton", (Object)null));
            var missing = new List<string>();

            topBar.AddMissing(missing);

            Assert.That(missing, Has.Some.EqualTo("TopBar.settingsButton"), string.Join(" | ", missing));
        }

        [Test]
        public void AddMissing_EveryPartAssigned_ReportsNothing()
        {
            var missing = new List<string>();

            topBar.AddMissing(missing);

            Assert.IsEmpty(missing, string.Join(" | ", missing));
        }

        /// <summary>The front end's state of <paramref name="save"/> at noon, with no levels and no gold packs.</summary>
        private static FrontEndState StateOf(SaveData save)
        {
            var meta = new MetaGame(save, SaveFixture.Rules, new ManualClock(Noon));
            return FrontEndState.Of(
                meta, SaveFixture.Rules, Noon, new LevelCatalog(Array.Empty<(string, int)>()), true, Array.Empty<StoreProduct>());
        }

        /// <summary>A Top Bar with every field the UI builder wires, its lives labels returned.</summary>
        private static TopBar BuildTopBar(GameObject owner, out TMP_Text count, out TMP_Text status)
        {
            var avatar = UiBuilder.CreateRect("Avatar", owner.transform);
            var avatarImage = avatar.gameObject.AddComponent<Image>();
            var avatarButton = avatar.gameObject.AddComponent<Button>();
            count = AddText(owner.transform, "Lives Count");
            status = AddText(owner.transform, "Lives Status");

            var bar = owner.AddComponent<TopBar>();
            SetReferences(
                bar,
                ("avatarButton", avatarButton),
                ("avatarImage", avatarImage),
                ("goldLabel", AddText(owner.transform, "Gold Label")),
                ("goldPlusButton", AddButton(owner.transform, "Gold Plus")),
                ("livesCountLabel", count),
                ("livesStatusLabel", status),
                ("livesPlusButton", AddButton(owner.transform, "Lives Plus")),
                ("settingsButton", AddButton(owner.transform, "Settings")));
            return bar;
        }

        private static TMP_Text AddText(Transform parent, string name) =>
            UiBuilder.CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();

        private static Button AddButton(Transform parent, string name) =>
            UiBuilder.CreateRect(name, parent).gameObject.AddComponent<Button>();

        private static void SetReferences(Object component, params (string field, Object value)[] fields)
        {
            using (var serialized = new SerializedObject(component))
            {
                foreach (var (field, value) in fields)
                {
                    var property = serialized.FindProperty(field);
                    Assert.IsNotNull(property, $"{component.GetType().Name} has no serialized field '{field}'.");
                    property.objectReferenceValue = value;
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
