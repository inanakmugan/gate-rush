using System;
using System.Collections.Generic;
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
    /// Covers <see cref="LeaderboardPodium"/> and <see cref="LeaderboardPlace"/>
    /// (Module 50): the first entry on the first place, the second and the
    /// third on theirs; a table shorter than the podium hides the places it
    /// has no entry for; the player among the three shows under the name
    /// given, in the highlight colour, and a later show of another table
    /// gives a place back its own colour; and missing parts are reported.
    /// </summary>
    /// <remarks>
    /// The podium is built from code with the fields the builder wires, so
    /// these tests read no asset.
    /// </remarks>
    public class LeaderboardPodiumTests
    {
        private const string ShownPlayerName = "You";

        private GameObject root;
        private UiConfig config;
        private AvatarCatalog catalog;
        private LeaderboardPodium podium;
        private readonly Dictionary<string, (LeaderboardPlace place, TMP_Text name, TMP_Text score)> places =
            new Dictionary<string, (LeaderboardPlace, TMP_Text, TMP_Text)>();

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<UiConfig>();
            catalog = ScriptableObject.CreateInstance<AvatarCatalog>();
            root = new GameObject("Podium", typeof(RectTransform));
            places.Clear();
            podium = root.AddComponent<LeaderboardPodium>();
            SetReferences(
                podium,
                ("firstPlace", BuildPlace("First")),
                ("secondPlace", BuildPlace("Second")),
                ("thirdPlace", BuildPlace("Third")));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void Show_ThreeOrMore_PutsTheFirstThreeOnTheirPlacesInRankOrder()
        {
            var entries = Entries(5, -1);

            podium.Show(entries, ShownPlayerName, catalog, config);

            Assert.AreEqual(entries[0].Name, places["First"].name.text);
            Assert.AreEqual(entries[1].Name, places["Second"].name.text);
            Assert.AreEqual(entries[2].Name, places["Third"].name.text);
            Assert.AreEqual(LeaderboardTexts.Score(entries[0].Score, config), places["First"].score.text);
        }

        [Test]
        public void Show_FewerThanThree_HidesThePlacesWithNoEntry()
        {
            var entries = Entries(1, -1);

            podium.Show(entries, ShownPlayerName, catalog, config);

            Assert.IsTrue(places["First"].place.gameObject.activeSelf);
            Assert.IsFalse(places["Second"].place.gameObject.activeSelf);
            Assert.IsFalse(places["Third"].place.gameObject.activeSelf);
        }

        [Test]
        public void Show_PlayerSecond_ShowsTheGivenNameInTheHighlightColour()
        {
            var restColor = places["Second"].name.color;

            podium.Show(Entries(3, 1), ShownPlayerName, catalog, config);

            Assert.AreEqual(ShownPlayerName, places["Second"].name.text);
            Assert.AreEqual(config.LeaderboardHighlightColor, places["Second"].name.color);
            Assert.AreEqual(restColor, places["First"].name.color, "another place keeps its own colour");
        }

        [Test]
        public void Show_AgainWithoutThePlayer_GivesThePlaceBackItsOwnColour()
        {
            var restColor = places["Second"].name.color;
            podium.Show(Entries(3, 1), ShownPlayerName, catalog, config);

            podium.Show(Entries(3, -1), ShownPlayerName, catalog, config);

            Assert.AreEqual(restColor, places["Second"].name.color);
        }

        [Test]
        public void Show_NullEntries_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => podium.Show(null, ShownPlayerName, catalog, config));
        }

        [Test]
        public void AddMissing_PlaceUnassigned_ReportsIt()
        {
            SetReferences(podium, ("thirdPlace", (Object)null));
            var missing = new List<string>();

            podium.AddMissing(missing);

            Assert.That(missing, Has.Some.EqualTo("LeaderboardPodium.thirdPlace"), string.Join(" | ", missing));
        }

        [Test]
        public void AddMissing_PlacesNameLabelUnassigned_ReportsItByThePlacesName()
        {
            SetReferences(places["First"].place, ("nameLabel", (Object)null));
            var missing = new List<string>();

            podium.AddMissing(missing);

            Assert.That(missing, Has.Some.EqualTo("LeaderboardPlace 'First'.nameLabel"), string.Join(" | ", missing));
        }

        /// <summary><paramref name="count"/> ranked entries, scores falling; the one at <paramref name="playerIndex"/> is the player's, none when negative.</summary>
        private static LeaderboardEntry[] Entries(int count, int playerIndex)
        {
            var entries = new LeaderboardEntry[count];
            for (var i = 0; i < count; i++)
            {
                entries[i] = new LeaderboardEntry(i + 1, $"Demo {i}", "cow", (count - i) * 100, i == playerIndex);
            }

            return entries;
        }

        private LeaderboardPlace BuildPlace(string name)
        {
            var owner = UiBuilder.CreateRect(name, root.transform).gameObject;
            var avatar = UiBuilder.CreateRect("Avatar", owner.transform).gameObject.AddComponent<Image>();
            var nameLabel = AddText(owner.transform, "Name");
            var scoreLabel = AddText(owner.transform, "Score");
            var place = owner.AddComponent<LeaderboardPlace>();
            SetReferences(place, ("avatar", avatar), ("nameLabel", nameLabel), ("scoreLabel", scoreLabel));
            places[name] = (place, nameLabel, scoreLabel);
            return place;
        }

        private static TMP_Text AddText(Transform parent, string name) =>
            UiBuilder.CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();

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
