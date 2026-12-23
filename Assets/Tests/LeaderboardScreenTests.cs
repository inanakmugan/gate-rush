using System.Collections.Generic;
using System.Linq;
using GateRush.Platform;
using GateRush.Runtime;
using GateRush.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="LeaderboardScreen"/> and <see cref="LeaderboardRow"/>
    /// (Modules 39 and 50), driven through <see cref="StubLeaderboardService"/>
    /// as a real backend would drive them: Loading hides the podium, the list
    /// and Retry; a failed fetch shows its line and Retry; a simulated table
    /// shows the note and one row per entry from the fourth, without the
    /// player, and one that is not simulated hides the note; the player is
    /// shown only in the fixed row below the list, wherever they rank, under
    /// "You" while the name is the default; a table without the player hides
    /// the fixed row and runs the list to the tray's foot; and the list's
    /// ranks carry no medal.
    /// </summary>
    /// <remarks>
    /// The screen is built from code with the fields the builder wires, so
    /// these tests read no asset. Each shows one table only: replacing rows
    /// destroys them, which Edit Mode allows only immediately.
    /// </remarks>
    public class LeaderboardScreenTests
    {
        private const int DemoCount = 20;
        // Between two demo scores, so the player's rank is not a tie.
        private const int PlayerScore = 775;
        private const int TopScore = 100000;
        private const string PlayerName = "Hızlı Kaplumbağa";
        private const float FootWithPlayer = 184f;
        private const float FootAlone = 14f;

        private GameObject root;
        private GameObject rowTemplate;
        private UiConfig config;
        private AvatarCatalog catalog;
        private StubLeaderboardService service;
        private LeaderboardScreen screen;
        private ScrollRect scrollRect;
        private TMP_Text noteLabel;
        private TMP_Text statusLabel;
        private Button retryButton;
        private RectTransform rows;
        private LeaderboardPodium podium;
        private LeaderboardRow playerRow;
        private Texture2D medalTexture;
        private Sprite[] medalSprites;
        private Sprite rowSprite;
        private Sprite highlightSprite;

        [SetUp]
        public void SetUp()
        {
            medalTexture = new Texture2D(1, 1);
            medalSprites = Enumerable.Range(0, LeaderboardPodium.PlaceCount)
                .Select(_ => Sprite.Create(medalTexture, new Rect(0f, 0f, 1f, 1f), Vector2.zero))
                .ToArray();
            rowSprite = Sprite.Create(medalTexture, new Rect(0f, 0f, 1f, 1f), Vector2.zero);
            highlightSprite = Sprite.Create(medalTexture, new Rect(0f, 0f, 1f, 1f), Vector2.zero);
            config = ScriptableObject.CreateInstance<UiConfig>();
            catalog = ScriptableObject.CreateInstance<AvatarCatalog>();
            service = new StubLeaderboardService();

            root = new GameObject("Leaderboard Page", typeof(RectTransform));
            var scroll = UiBuilder.CreateRect("Scroll View", root.transform);
            var viewport = UiBuilder.CreateRect("Viewport", scroll);
            rows = UiBuilder.CreateRect("Content", viewport);
            rows.gameObject.AddComponent<VerticalLayoutGroup>();
            scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.viewport = viewport;
            scrollRect.content = rows;
            noteLabel = AddText(root.transform, "Note");
            statusLabel = AddText(root.transform, "Status");
            var retry = UiBuilder.CreateRect("Retry", root.transform);
            retryButton = retry.gameObject.AddComponent<Button>();
            var retryLabel = AddText(retry, "Label");
            podium = BuildPodium(root.transform);
            playerRow = BuildRow(UiBuilder.CreateRect("Player Row", root.transform).gameObject);

            screen = root.AddComponent<LeaderboardScreen>();
            SetReferences(
                screen,
                ("scrollRect", scrollRect),
                ("noteLabel", noteLabel),
                ("statusLabel", statusLabel),
                ("retryButton", retryButton),
                ("retryLabel", retryLabel),
                ("rows", rows),
                ("rowPrefab", BuildRowTemplate()),
                ("podium", podium),
                ("playerRow", playerRow));
            using (var serialized = new SerializedObject(screen))
            {
                serialized.FindProperty("listFootWithPlayer").floatValue = FootWithPlayer;
                serialized.FindProperty("listFootAlone").floatValue = FootAlone;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(rowTemplate);
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(catalog);
            foreach (var sprite in medalSprites)
            {
                Object.DestroyImmediate(sprite);
            }

            Object.DestroyImmediate(rowSprite);
            Object.DestroyImmediate(highlightSprite);
            Object.DestroyImmediate(medalTexture);
        }

        [Test]
        public void ShowLoading_WhileAFetchIsPending_ShowsLoadingAlone()
        {
            Request(PlayerScore, false);

            Assert.IsTrue(service.IsBusy, "the stub holds the fetch");
            Assert.IsTrue(statusLabel.gameObject.activeSelf);
            Assert.AreEqual(config.LeaderboardLoadingText, statusLabel.text);
            Assert.IsFalse(scrollRect.gameObject.activeSelf, "the list is hidden");
            Assert.IsFalse(podium.gameObject.activeSelf, "the podium is hidden");
            Assert.IsFalse(playerRow.gameObject.activeSelf, "the fixed row is hidden");
            Assert.IsFalse(retryButton.gameObject.activeSelf, "Retry is hidden");
        }

        [Test]
        public void Show_FailedResult_ShowsTheFailureLineAndRetry()
        {
            Request(PlayerScore, false);

            service.Answer(LeaderboardResult.Failed(false));

            Assert.IsTrue(statusLabel.gameObject.activeSelf);
            Assert.AreEqual(config.LeaderboardFailedText, statusLabel.text);
            Assert.IsTrue(retryButton.gameObject.activeSelf);
            Assert.IsFalse(scrollRect.gameObject.activeSelf, "the list is hidden");
            Assert.IsFalse(podium.gameObject.activeSelf, "the podium is hidden");
        }

        [Test]
        public void Show_SimulatedTable_ShowsTheNoteAndOneRowPerEntryPastThePodiumButThePlayers()
        {
            Request(PlayerScore, false);

            service.Answer(LeaderboardResult.Loaded(Table(PlayerScore), true));

            Assert.IsTrue(noteLabel.gameObject.activeSelf);
            Assert.AreEqual(config.LeaderboardSimulatedNote, noteLabel.text);
            Assert.AreEqual(DemoCount + 1 - LeaderboardPodium.PlaceCount - 1, rows.childCount);
            Assert.IsTrue(scrollRect.gameObject.activeSelf);
            Assert.IsTrue(podium.gameObject.activeSelf);
            Assert.IsFalse(statusLabel.gameObject.activeSelf, "no status over a table");
            Assert.IsFalse(retryButton.gameObject.activeSelf, "no Retry over a table");
        }

        [Test]
        public void Show_TableNotSimulated_HidesTheNote()
        {
            Request(PlayerScore, false);

            service.Answer(LeaderboardResult.Loaded(Table(PlayerScore), false));

            Assert.IsFalse(noteLabel.gameObject.activeSelf);
        }

        [Test]
        public void Show_PlayerBelowThePodium_IsOnlyInTheFixedRowAndTheListSkipsTheirRank()
        {
            var table = Table(PlayerScore);
            var player = table.Single(entry => entry.IsPlayer);
            Request(PlayerScore, false);

            service.Answer(LeaderboardResult.Loaded(table, true));

            var listedRanks = ShownRows().Select(row => Part<TMP_Text>(row, "rankLabel").text).ToList();
            CollectionAssert.DoesNotContain(listedRanks, LeaderboardTexts.Rank(player.Rank, config), "a gap where the player ranks");
            Assert.IsFalse(ShownRows().Any(row => Part<TMP_Text>(row, "nameLabel").text == PlayerName), "the list never shows the player");
            Assert.IsTrue(playerRow.gameObject.activeSelf);
            Assert.AreEqual(PlayerName, Part<TMP_Text>(playerRow, "nameLabel").text);
            Assert.AreEqual(LeaderboardTexts.Rank(player.Rank, config), Part<TMP_Text>(playerRow, "rankLabel").text);
        }

        [Test]
        public void Show_PlayerOnThePodium_IsOnThePodiumInTheHighlightAndInTheFixedRow()
        {
            Request(TopScore, false);

            service.Answer(LeaderboardResult.Loaded(Table(TopScore), true));

            var first = Place(podium, "firstPlace");
            Assert.AreEqual(PlayerName, PlacePart<TMP_Text>(first, "nameLabel").text);
            Assert.AreEqual(config.LeaderboardHighlightColor, PlacePart<TMP_Text>(first, "nameLabel").color, "the player's name in gold");
            Assert.AreNotEqual(
                config.LeaderboardHighlightColor,
                PlacePart<TMP_Text>(Place(podium, "secondPlace"), "nameLabel").color,
                "another place's name keeps its own colour");
            Assert.IsTrue(playerRow.gameObject.activeSelf, "the fixed row shows the player on the podium too");
            Assert.AreEqual(DemoCount + 1 - LeaderboardPodium.PlaceCount, rows.childCount, "the list holds no row of the player's");
        }

        [Test]
        public void Show_DefaultName_ShowsYouOnTheFixedRow()
        {
            Request(PlayerScore, true);

            service.Answer(LeaderboardResult.Loaded(Table(PlayerScore), true));

            Assert.AreEqual(config.YouLabel, Part<TMP_Text>(playerRow, "nameLabel").text);
        }

        [Test]
        public void Show_TableWithoutThePlayer_HidesTheFixedRowAndRunsTheListToTheTraysFoot()
        {
            Request(PlayerScore, false);

            service.Answer(LeaderboardResult.Loaded(DemoOnly(), true));

            Assert.IsFalse(playerRow.gameObject.activeSelf);
            Assert.AreEqual(FootAlone, ((RectTransform)scrollRect.transform).offsetMin.y);
            Assert.AreEqual(DemoCount - LeaderboardPodium.PlaceCount, rows.childCount);
        }

        [Test]
        public void Show_TableWithThePlayer_LiftsTheListOverTheFixedRow()
        {
            Request(PlayerScore, false);

            service.Answer(LeaderboardResult.Loaded(Table(PlayerScore), true));

            Assert.AreEqual(FootWithPlayer, ((RectTransform)scrollRect.transform).offsetMin.y);
        }

        [Test]
        public void Show_FewerEntriesThanPlaces_HidesThePlacesWithNoEntry()
        {
            var two = DemoOnly().Take(2).ToArray();
            Request(PlayerScore, false);

            service.Answer(LeaderboardResult.Loaded(two, true));

            Assert.IsTrue(Place(podium, "firstPlace").gameObject.activeSelf);
            Assert.IsTrue(Place(podium, "secondPlace").gameObject.activeSelf);
            Assert.IsFalse(Place(podium, "thirdPlace").gameObject.activeSelf);
            Assert.AreEqual(0, rows.childCount);
        }

        [Test]
        public void Show_Table_ListRowsCarryNoMedalAndOnlyTheFixedRowIsHighlighted()
        {
            Request(PlayerScore, false);

            service.Answer(LeaderboardResult.Loaded(Table(PlayerScore), true));

            foreach (var row in ShownRows())
            {
                Assert.IsFalse(Part<Image>(row, "medal").gameObject.activeSelf, "ranks from the fourth have no medal");
                var listBackground = Part<Image>(row, "background");
                Assert.AreEqual(rowSprite, listBackground.sprite, "no gold row in the list");
                Assert.AreEqual(config.LeaderboardRowColor, listBackground.color, "the list's row colour");
            }

            var playerBackground = Part<Image>(playerRow, "background");
            Assert.AreEqual(highlightSprite, playerBackground.sprite, "the fixed row's gold gradient");
            Assert.AreEqual(Color.white, playerBackground.color, "the gradient keeps its own colours");
        }

        [Test]
        public void ListWithoutPlayer_PlayerAnywhere_ListsEveryOtherEntryPastThePodiumAndReturnsThePlayer()
        {
            var table = Table(PlayerScore);
            var listed = new List<LeaderboardEntry>();

            var player = LeaderboardScreen.ListWithoutPlayer(table, listed);

            Assert.IsTrue(player.HasValue);
            Assert.IsTrue(player.Value.IsPlayer);
            CollectionAssert.AreEqual(
                table.Skip(LeaderboardPodium.PlaceCount).Where(entry => !entry.IsPlayer).Select(entry => entry.Rank),
                listed.Select(entry => entry.Rank));
        }

        [Test]
        public void ListWithoutPlayer_NoPlayer_ReturnsNull()
        {
            var listed = new List<LeaderboardEntry>();

            var player = LeaderboardScreen.ListWithoutPlayer(DemoOnly(), listed);

            Assert.IsFalse(player.HasValue);
            Assert.AreEqual(DemoCount - LeaderboardPodium.PlaceCount, listed.Count);
        }

        /// <summary>What the front end does on a selection: Loading, then a fetch whose answer is shown.</summary>
        private void Request(int score, bool isDefaultName)
        {
            screen.ShowLoading(config);
            service.Fetch(
                new LeaderboardPlayer(PlayerName, "bear", score),
                result => screen.Show(result, config, catalog, isDefaultName, null));
        }

        private static LeaderboardEntry[] Table(int playerScore) =>
            LeaderboardRanking.Rank(DemoPlayers(), new LeaderboardPlayer(PlayerName, "bear", playerScore)).ToArray();

        private static LeaderboardEntry[] DemoOnly() =>
            DemoPlayers()
                .OrderByDescending(player => player.Score)
                .Select((player, i) => new LeaderboardEntry(i + 1, player.Name, player.AvatarId, player.Score, false))
                .ToArray();

        private static LeaderboardPlayer[] DemoPlayers() =>
            Enumerable.Range(0, DemoCount)
                .Select(i => new LeaderboardPlayer($"Demo {i}", "cow", (i + 1) * 50))
                .ToArray();

        private LeaderboardRow[] ShownRows() =>
            Enumerable.Range(0, rows.childCount).Select(i => rows.GetChild(i).GetComponent<LeaderboardRow>()).ToArray();

        /// <summary>A row with every part the builder gives it, outside the page, to instantiate from.</summary>
        private LeaderboardRow BuildRowTemplate()
        {
            rowTemplate = new GameObject("Leaderboard Row", typeof(RectTransform));
            return BuildRow(rowTemplate);
        }

        private LeaderboardRow BuildRow(GameObject owner)
        {
            var background = owner.AddComponent<Image>();
            var medal = UiBuilder.CreateRect("Medal", owner.transform).gameObject.AddComponent<Image>();
            var avatar = UiBuilder.CreateRect("Avatar", owner.transform).gameObject.AddComponent<Image>();
            var row = owner.AddComponent<LeaderboardRow>();
            SetReferences(
                row,
                ("background", background),
                ("rowSprite", rowSprite),
                ("highlightSprite", highlightSprite),
                ("rankLabel", AddText(owner.transform, "Rank")),
                ("medal", medal),
                ("goldMedal", medalSprites[0]),
                ("silverMedal", medalSprites[1]),
                ("bronzeMedal", medalSprites[2]),
                ("avatar", avatar),
                ("nameLabel", AddText(owner.transform, "Name")),
                ("scoreLabel", AddText(owner.transform, "Score")));
            return row;
        }

        private static LeaderboardPodium BuildPodium(Transform parent)
        {
            var owner = UiBuilder.CreateRect("Podium", parent).gameObject;
            var result = owner.AddComponent<LeaderboardPodium>();
            SetReferences(
                result,
                ("firstPlace", BuildPlace(owner.transform, "First")),
                ("secondPlace", BuildPlace(owner.transform, "Second")),
                ("thirdPlace", BuildPlace(owner.transform, "Third")));
            return result;
        }

        private static LeaderboardPlace BuildPlace(Transform parent, string name)
        {
            var owner = UiBuilder.CreateRect(name, parent).gameObject;
            var avatar = UiBuilder.CreateRect("Avatar", owner.transform).gameObject.AddComponent<Image>();
            var place = owner.AddComponent<LeaderboardPlace>();
            SetReferences(
                place,
                ("avatar", avatar),
                ("nameLabel", AddText(owner.transform, "Name")),
                ("scoreLabel", AddText(owner.transform, "Score")));
            return place;
        }

        private static TMP_Text AddText(Transform parent, string name) =>
            UiBuilder.CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();

        private static LeaderboardPlace Place(LeaderboardPodium owner, string field) => Field<LeaderboardPlace>(owner, field);

        private static T Part<T>(LeaderboardRow row, string field) where T : Object => Field<T>(row, field);

        private static T PlacePart<T>(LeaderboardPlace place, string field) where T : Object => Field<T>(place, field);

        private static T Field<T>(Object component, string field) where T : Object
        {
            using (var serialized = new SerializedObject(component))
            {
                return (T)serialized.FindProperty(field).objectReferenceValue;
            }
        }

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
