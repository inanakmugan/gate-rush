using System;
using System.Collections.Generic;
using GateRush.Meta;
using GateRush.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Finds the views and buttons of the loaded Level scene the capture run
    /// presses and waits on: from the <see cref="LevelBootstrap"/>'s own
    /// serialized references through each view's serialized fields, read with
    /// <see cref="SerializedObject"/>. Nothing is added to the game for it. A
    /// path is field names joined by '/', such as
    /// <c>frontEnd/topBar/settingsButton</c>; every path the run reads is a
    /// named constant here, so a test can check them against the prefabs.
    /// </summary>
    public sealed class CaptureParts
    {
        /// <summary>The path separator.</summary>
        public const char Separator = '/';

        /// <summary>The bootstrap's front end.</summary>
        public const string FrontEndField = "frontEnd";

        /// <summary>The bootstrap's level interface.</summary>
        public const string LevelUiField = "levelUi";

        /// <summary>The bootstrap's introduction card.</summary>
        public const string IntroductionCardField = "introductionCard";

        /// <summary>The bootstrap's board view.</summary>
        public const string BoardViewField = "boardView";

        /// <summary>The bootstrap's camera, which draws the board.</summary>
        public const string BoardCameraField = "boardCamera";

        /// <summary>The bootstrap's input controller, whose moves Measure Performance listens to.</summary>
        public const string InputControllerField = "inputController";

        /// <summary>The bootstrap's runtime config.</summary>
        public const string RuntimeConfigField = "config";

        /// <summary>The bootstrap's meta config.</summary>
        public const string MetaConfigField = "metaConfig";

        /// <summary>The button field of an instantiated LevelButton.</summary>
        public const string LevelButtonButton = "button";

        /// <summary>The buy button field of an instantiated GoldPackCard.</summary>
        public const string GoldPackBuyButton = "buyButton";

        private readonly LevelBootstrap bootstrap;

        /// <summary>The parts of the scene <paramref name="bootstrap"/> belongs to.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="bootstrap"/> is null.</exception>
        public CaptureParts(LevelBootstrap bootstrap)
        {
            this.bootstrap = bootstrap ? bootstrap : throw new ArgumentNullException(nameof(bootstrap));
        }

        /// <summary>The bootstrap's fields every path starts from.</summary>
        public static IReadOnlyList<string> BootstrapFields { get; } = Array.AsReadOnly(new[]
        {
            FrontEndField, LevelUiField, IntroductionCardField, BoardViewField, BoardCameraField, InputControllerField,
            RuntimeConfigField, MetaConfigField
        });

        /// <summary>The scene's bootstrap.</summary>
        public LevelBootstrap Bootstrap => bootstrap;

        /// <summary>
        /// The introduction card's Got it button on <paramref name="cardTransform"/>,
        /// active and interactable: the button named
        /// <see cref="IntroductionCard.ButtonName"/>, found only under the
        /// child the card builds for itself (<see cref="IntroductionCard.RootName"/>).
        /// The card's component sits on the level's canvas, so a search of its
        /// whole transform would find the HUD's, the joker bar's or a panel's
        /// buttons first; and the backdrop, which closes a card too, is not
        /// the button a player is shown.
        /// </summary>
        public static bool TryFindCardButton(Transform cardTransform, out Button button, out string error)
        {
            button = null;
            if (cardTransform == null)
            {
                error = "there is no introduction card";
                return false;
            }

            var root = cardTransform.Find(IntroductionCard.RootName);
            if (root == null)
            {
                error = $"the introduction card has no '{IntroductionCard.RootName}' child";
                return false;
            }

            foreach (var candidate in root.GetComponentsInChildren<Button>())
            {
                if (candidate.name == IntroductionCard.ButtonName && candidate.gameObject.activeInHierarchy
                    && candidate.IsInteractable())
                {
                    button = candidate;
                    error = null;
                    return true;
                }
            }

            error = $"the introduction card has no '{IntroductionCard.ButtonName}' button on screen";
            return false;
        }

        /// <summary>The part at <paramref name="path"/> from the bootstrap; skips the scenario, naming the path, when it is missing.</summary>
        /// <exception cref="CaptureSkipException">The part is missing or of another type.</exception>
        public T Find<T>(string path) where T : Object
        {
            if (!TryWalk(bootstrap, path, out var found, out var error))
            {
                throw new CaptureSkipException(error);
            }

            var part = As<T>(found);
            if (part == null)
            {
                throw new CaptureSkipException($"'{path}' is a {found.GetType().Name}, not a {typeof(T).Name}");
            }

            return part;
        }

        /// <summary>The front end's part at <paramref name="path"/> (<see cref="FrontEndPaths"/>).</summary>
        public T FrontEnd<T>(string path) where T : Object => Find<T>(Join(FrontEndField, path));

        /// <summary>The level interface's part at <paramref name="path"/> (<see cref="LevelUiPaths"/>).</summary>
        public T LevelUi<T>(string path) where T : Object => Find<T>(Join(LevelUiField, path));

        /// <summary>
        /// Walks <paramref name="path"/> from <paramref name="root"/> through
        /// serialized object references. False with the reason, naming the
        /// field, when one is missing or unassigned.
        /// </summary>
        public static bool TryWalk(Object root, string path, out Object found, out string error)
        {
            found = null;
            if (root == null)
            {
                error = $"nothing to look up '{path}' on";
                return false;
            }

            if (string.IsNullOrEmpty(path))
            {
                error = "an empty part path";
                return false;
            }

            var current = root;
            foreach (var field in path.Split(Separator))
            {
                var property = new SerializedObject(current).FindProperty(field);
                if (property == null || property.propertyType != SerializedPropertyType.ObjectReference)
                {
                    error = $"{current.GetType().Name} on '{current.name}' has no object field '{field}' (path '{path}')";
                    return false;
                }

                var next = property.objectReferenceValue;
                if (next == null)
                {
                    error = $"'{field}' of {current.GetType().Name} on '{current.name}' is not assigned (path '{path}')";
                    return false;
                }

                current = next;
            }

            found = current;
            error = null;
            return true;
        }

        /// <summary><paramref name="found"/> as <typeparamref name="T"/>, or that component on its object; null when neither.</summary>
        public static T As<T>(Object found) where T : Object
        {
            if (found is T direct)
            {
                return direct;
            }

            if (found is UnityEngine.Component component && typeof(UnityEngine.Component).IsAssignableFrom(typeof(T)))
            {
                return component.GetComponent(typeof(T)) as T;
            }

            if (found is UnityEngine.GameObject gameObject && typeof(UnityEngine.Component).IsAssignableFrom(typeof(T)))
            {
                return gameObject.GetComponent(typeof(T)) as T;
            }

            return null;
        }

        /// <summary><paramref name="first"/> and <paramref name="rest"/> joined as one path.</summary>
        public static string Join(string first, string rest) => string.IsNullOrEmpty(rest) ? first : first + Separator + rest;

        /// <summary>A field name from a joker kind: "clock" for <see cref="JokerKind.Clock"/>.</summary>
        public static string FieldOf(JokerKind kind)
        {
            var name = kind.ToString();
            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }

        /// <summary>The paths from the FrontEnd component.</summary>
        public static class FrontEndPaths
        {
            /// <summary>The UiConfig.</summary>
            public const string Config = "config";

            /// <summary>The top bar's settings button.</summary>
            public const string SettingsButton = "topBar/settingsButton";

            /// <summary>The top bar's avatar button, which opens Profile.</summary>
            public const string AvatarButton = "topBar/avatarButton";

            /// <summary>The top bar's lives "+" button.</summary>
            public const string LivesPlusButton = "topBar/livesPlusButton";

            /// <summary>The tab bar's Store tab.</summary>
            public const string StoreTab = "tabBar/storeTab/button";

            /// <summary>The tab bar's Leaderboard tab.</summary>
            public const string LeaderboardTab = "tabBar/leaderboardTab/button";

            /// <summary>Home's page.</summary>
            public const string Home = "home";

            /// <summary>Home's Play button.</summary>
            public const string PlayButton = "home/playButton";

            /// <summary>The Store's page.</summary>
            public const string Store = "store";

            /// <summary>The Store's scroll view.</summary>
            public const string StoreScroll = "store/scrollRect";

            /// <summary>The Store's gold pack cards' parent.</summary>
            public const string StoreGoldPacks = "store/goldPacks";

            /// <summary>The Leaderboard's page.</summary>
            public const string Leaderboard = "leaderboard";

            /// <summary>The Leaderboard's scroll view.</summary>
            public const string LeaderboardScroll = "leaderboard/scrollRect";

            /// <summary>The Leaderboard's rows' parent.</summary>
            public const string LeaderboardRows = "leaderboard/rows";

            /// <summary>The Settings overlay.</summary>
            public const string Settings = "settings";

            /// <summary>The Settings overlay's Privacy row.</summary>
            public const string PrivacyButton = "settings/privacyButton";

            /// <summary>The Settings overlay's Levels row.</summary>
            public const string LevelsButton = "settings/levelsButton";

            /// <summary>The Settings overlay's haptics switch.</summary>
            public const string HapticsButton = "settings/hapticsButton";

            /// <summary>The Settings overlay's close button.</summary>
            public const string SettingsClose = "settings/closeButton";

            /// <summary>The Levels overlay.</summary>
            public const string Levels = "levels";

            /// <summary>The Levels overlay's grid of level buttons.</summary>
            public const string LevelsGrid = "levels/grid";

            /// <summary>The Levels overlay's close button.</summary>
            public const string LevelsClose = "levels/closeButton";

            /// <summary>The Lives overlay.</summary>
            public const string Lives = "lives";

            /// <summary>The Lives overlay's close button.</summary>
            public const string LivesClose = "lives/closeButton";

            /// <summary>The Not Enough Gold overlay.</summary>
            public const string NotEnoughGold = "notEnoughGold";

            /// <summary>The Not Enough Gold overlay's close button.</summary>
            public const string NotEnoughGoldClose = "notEnoughGold/closeButton";

            /// <summary>The message overlay: privacy text and purchase failed.</summary>
            public const string Message = "message";

            /// <summary>The message overlay's OK button.</summary>
            public const string MessageOk = "message/okButton";

            /// <summary>The test purchase sheet.</summary>
            public const string TestPurchase = "testPurchase";

            /// <summary>The test purchase sheet's Cancel button.</summary>
            public const string TestPurchaseCancel = "testPurchase/cancelButton";

            /// <summary>The Win Streak overlay.</summary>
            public const string WinStreak = "winStreak";

            /// <summary>The Win Streak overlay's close button.</summary>
            public const string WinStreakClose = "winStreak/closeButton";

            /// <summary>The Streak Reward overlay.</summary>
            public const string StreakReward = "streakReward";

            /// <summary>The Profile overlay.</summary>
            public const string Profile = "profile";

            /// <summary>The Profile overlay's name field.</summary>
            public const string NameField = "profile/nameField";

            /// <summary>The Profile overlay's close button.</summary>
            public const string ProfileClose = "profile/closeButton";

            /// <summary>The End of Content overlay.</summary>
            public const string EndOfContent = "endOfContent";

            /// <summary>The streak bar's button, which opens Win Streak.</summary>
            public const string StreakBarButton = "streakBar/button";

            /// <summary>The Store's buy button of <paramref name="kind"/>.</summary>
            public static string JokerBuyButton(JokerKind kind) => "store/" + FieldOf(kind) + "Card/buyButton";

            /// <summary>Every path the run reads, for the test that checks them against the prefab.</summary>
            public static IReadOnlyList<string> All()
            {
                var all = new List<string>
                {
                    Config, SettingsButton, AvatarButton, LivesPlusButton, StoreTab, LeaderboardTab, Home, PlayButton, Store,
                    StoreScroll, StoreGoldPacks, Leaderboard, LeaderboardScroll, LeaderboardRows, Settings, PrivacyButton,
                    LevelsButton, HapticsButton, SettingsClose, Levels, LevelsGrid, LevelsClose, Lives, LivesClose, NotEnoughGold,
                    NotEnoughGoldClose, Message, MessageOk, TestPurchase, TestPurchaseCancel, WinStreak, WinStreakClose,
                    StreakReward, Profile, NameField, ProfileClose, EndOfContent, StreakBarButton
                };
                foreach (var kind in CaptureGameData.JokerKinds)
                {
                    all.Add(JokerBuyButton(kind));
                }

                return all;
            }
        }

        /// <summary>The paths from the LevelUi component.</summary>
        public static class LevelUiPaths
        {
            /// <summary>The HUD's Menu button.</summary>
            public const string MenuButton = "hud/menuButton";

            /// <summary>The HUD's Restart button.</summary>
            public const string RestartButton = "hud/restartButton";

            /// <summary>The level's Not Enough Gold overlay.</summary>
            public const string NotEnoughGold = "notEnoughGold";

            /// <summary>The level's Not Enough Gold overlay's Get Gold button.</summary>
            public const string GetGoldButton = "notEnoughGold/getGoldButton";

            /// <summary>The level's gold packs overlay.</summary>
            public const string GoldPacks = "goldPacks";

            /// <summary>The level's gold pack cards' parent.</summary>
            public const string GoldPackCards = "goldPacks/packs";

            /// <summary>The level's gold packs overlay's close button.</summary>
            public const string GoldPacksClose = "goldPacks/closeButton";

            /// <summary>The level's test purchase sheet.</summary>
            public const string TestPurchase = "testPurchase";

            /// <summary>The level's test purchase sheet's Cancel button.</summary>
            public const string TestPurchaseCancel = "testPurchase/cancelButton";

            /// <summary>The level's message overlay.</summary>
            public const string Message = "message";

            /// <summary>The level's message overlay's OK button.</summary>
            public const string MessageOk = "message/okButton";

            /// <summary>The result panel.</summary>
            public const string Result = "resultOverlay";

            /// <summary>The confirmation before a lost life.</summary>
            public const string Confirm = "confirmOverlay";

            /// <summary>The confirmation's Keep Playing button.</summary>
            public const string KeepPlayingButton = "confirmOverlay/keepPlayingButton";

            /// <summary>The joker bar's button of <paramref name="kind"/>.</summary>
            public static string JokerButton(JokerKind kind) => "jokerBar/" + FieldOf(kind) + "/button";

            /// <summary>Every path the run reads, for the test that checks them against the prefab.</summary>
            public static IReadOnlyList<string> All()
            {
                var all = new List<string>
                {
                    MenuButton, RestartButton, NotEnoughGold, GetGoldButton, GoldPacks, GoldPackCards, GoldPacksClose,
                    TestPurchase, TestPurchaseCancel, Message, MessageOk, Result, Confirm, KeepPlayingButton
                };
                foreach (var kind in CaptureGameData.JokerKinds)
                {
                    all.Add(JokerButton(kind));
                }

                return all;
            }
        }
    }

    /// <summary>A state the run cannot reach; the rest of its scenario is skipped with the message.</summary>
    public sealed class CaptureSkipException : Exception
    {
        /// <summary>A skip with its reason.</summary>
        public CaptureSkipException(string message) : base(message)
        {
        }
    }
}
