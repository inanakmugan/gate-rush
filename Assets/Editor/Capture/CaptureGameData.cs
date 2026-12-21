using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GateRush.Meta;
using GateRush.Runtime;
using GateRush.UI;
using UnityEditor;
using UnityEngine;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// The game's own data the capture run is derived from: the level order
    /// and what each level contains, read the way the bootstrap reads it
    /// (<see cref="LevelRoster.Read"/>), each joker's unlock level, and the
    /// campaign levels the front end's paintings start at.
    /// </summary>
    public sealed class CaptureGameData
    {
        private const string BackgroundsField = "backgrounds";
        private const string StartLevelField = "startLevel";

        /// <summary>Every joker, in kind order.</summary>
        public static readonly IReadOnlyList<JokerKind> JokerKinds =
            new ReadOnlyCollection<JokerKind>((JokerKind[])Enum.GetValues(typeof(JokerKind)));

        /// <summary>Every mechanic, in card order.</summary>
        public static IReadOnlyList<LevelMechanic> Mechanics => LevelMechanics.All;

        /// <summary>Data as given.</summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The level lists differ in length, or a joker has no unlock level.</exception>
        public CaptureGameData(
            IReadOnlyList<string> levelNames,
            IReadOnlyList<int> levelIds,
            IReadOnlyList<IReadOnlyCollection<LevelMechanic>> mechanicsInOrder,
            IReadOnlyDictionary<JokerKind, int> jokerUnlockLevels,
            IReadOnlyList<int> paintingStartLevels)
        {
            LevelNames = levelNames ?? throw new ArgumentNullException(nameof(levelNames));
            LevelIds = levelIds ?? throw new ArgumentNullException(nameof(levelIds));
            MechanicsInOrder = mechanicsInOrder ?? throw new ArgumentNullException(nameof(mechanicsInOrder));
            JokerUnlockLevels = jokerUnlockLevels ?? throw new ArgumentNullException(nameof(jokerUnlockLevels));
            PaintingStartLevels = paintingStartLevels ?? throw new ArgumentNullException(nameof(paintingStartLevels));
            if (levelIds.Count != levelNames.Count || mechanicsInOrder.Count != levelNames.Count)
            {
                throw new ArgumentException("The level names, ids and contents must hold one entry per level.", nameof(mechanicsInOrder));
            }

            foreach (var kind in JokerKinds)
            {
                if (!jokerUnlockLevels.ContainsKey(kind))
                {
                    throw new ArgumentException($"The {kind} has no unlock level.", nameof(jokerUnlockLevels));
                }
            }
        }

        /// <summary>The level files in campaign order: entry i is campaign level i + 1.</summary>
        public IReadOnlyList<string> LevelNames { get; }

        /// <summary>The level ids in campaign order.</summary>
        public IReadOnlyList<int> LevelIds { get; }

        /// <summary>What each level contains, in campaign order.</summary>
        public IReadOnlyList<IReadOnlyCollection<LevelMechanic>> MechanicsInOrder { get; }

        /// <summary>The campaign level each joker unlocks at, counted from 1.</summary>
        public IReadOnlyDictionary<JokerKind, int> JokerUnlockLevels { get; }

        /// <summary>The campaign level each of the front end's paintings starts at, as UiConfig lists them.</summary>
        public IReadOnlyList<int> PaintingStartLevels { get; }

        /// <summary>The number of campaign levels.</summary>
        public int LevelCount => LevelNames.Count;

        /// <summary>
        /// Reads the data of the Level scene's <paramref name="bootstrap"/>:
        /// its Meta Config's rules, its front end's UiConfig paintings and the
        /// level files in <c>Resources</c>. False with the reason when any of
        /// them cannot be read.
        /// </summary>
        public static bool TryRead(LevelBootstrap bootstrap, out CaptureGameData data, out MetaRules rules, out string error)
        {
            data = null;
            rules = null;
            if (bootstrap == null)
            {
                error = "The Level scene has no LevelBootstrap.";
                return false;
            }

            if (!CaptureParts.TryWalk(bootstrap, CaptureParts.MetaConfigField, out var metaObject, out error)
                || !(metaObject is MetaConfig metaConfig))
            {
                error = error ?? "The LevelBootstrap's Meta Config is not a MetaConfig.";
                return false;
            }

            var metaProblems = metaConfig.Problems();
            if (metaProblems.Count > 0)
            {
                error = "The Meta Config has problems: " + string.Join(" ", metaProblems);
                return false;
            }

            rules = metaConfig.ToRules();
            if (!CaptureParts.TryWalk(bootstrap, CaptureParts.FrontEndField + "/" + CaptureParts.FrontEndPaths.Config, out var uiObject, out error)
                || !(uiObject is UiConfig uiConfig))
            {
                error = error ?? "The front end's config is not a UiConfig.";
                return false;
            }

            if (!TryReadPaintings(uiConfig, out var paintings, out error))
            {
                return false;
            }

            return TryFromResources(rules, paintings, out data, out error);
        }

        /// <summary>
        /// The campaign levels <paramref name="uiConfig"/>'s paintings start
        /// at, in its order, read from its serialized list: UiConfig has no
        /// member that lists them, and none is added for this tool.
        /// </summary>
        public static bool TryReadPaintings(UiConfig uiConfig, out IReadOnlyList<int> startLevels, out string error)
        {
            startLevels = null;
            if (uiConfig == null)
            {
                error = "There is no UiConfig.";
                return false;
            }

            var backgrounds = new SerializedObject(uiConfig).FindProperty(BackgroundsField);
            if (backgrounds == null || !backgrounds.isArray)
            {
                error = $"UiConfig has no '{BackgroundsField}' list.";
                return false;
            }

            var paintings = new List<int>();
            for (var i = 0; i < backgrounds.arraySize; i++)
            {
                var startLevel = backgrounds.GetArrayElementAtIndex(i).FindPropertyRelative(StartLevelField);
                if (startLevel == null)
                {
                    error = $"UiConfig's '{BackgroundsField}' entry {i} has no '{StartLevelField}'.";
                    return false;
                }

                paintings.Add(startLevel.intValue);
            }

            startLevels = paintings;
            error = null;
            return true;
        }

        /// <summary>
        /// The data of the level files in <c>Resources</c>, read the way the
        /// bootstrap reads them, with <paramref name="rules"/>' joker unlock
        /// levels and the given paintings. False with the reason when the
        /// level order cannot be read.
        /// </summary>
        public static bool TryFromResources(
            MetaRules rules, IReadOnlyList<int> paintingStartLevels, out CaptureGameData data, out string error)
        {
            data = null;
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var files = new List<(string name, string json)>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var asset in Resources.LoadAll<TextAsset>(LevelBootstrap.LevelsResourcePath))
            {
                if (seen.Add(asset.name))
                {
                    files.Add((asset.name, asset.text));
                }
            }

            var roster = LevelRoster.Read(files);
            if (roster.Catalog == null || roster.Catalog.Names.Count == 0)
            {
                error = "The level order cannot be read: " + (roster.CatalogError ?? "there is no level.");
                return false;
            }

            var unlocks = new Dictionary<JokerKind, int>();
            foreach (var kind in JokerKinds)
            {
                unlocks[kind] = rules.JokerUnlockLevel(kind);
            }

            data = new CaptureGameData(
                roster.Catalog.Names, roster.Catalog.Ids, roster.MechanicsInOrder, unlocks, paintingStartLevels ?? Array.Empty<int>());
            error = null;
            return true;
        }

        /// <summary>The text of campaign level <paramref name="level"/>'s file, from <c>Resources</c>; null when it cannot be loaded.</summary>
        public string LevelText(int level)
        {
            if (level < 1 || level > LevelCount)
            {
                return null;
            }

            var asset = Resources.Load<TextAsset>(LevelBootstrap.LevelsResourcePath + "/" + LevelNames[level - 1]);
            return asset != null ? asset.text : null;
        }
    }
}
