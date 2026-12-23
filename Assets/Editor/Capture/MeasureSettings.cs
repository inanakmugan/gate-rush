using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Every tunable of Gate Rush > Dev > Measure Performance and Build Web And
    /// Save Sizes (Module 52): the repeats, the frame counts, the waits and
    /// the folders. Kept at <see cref="AssetPath"/>, created with these
    /// defaults on first use, as <see cref="CaptureSettings"/> are.
    /// </summary>
    public sealed class MeasureSettings : ScriptableObject
    {
        /// <summary>Where the settings are kept; Unity writes the asset and its .meta on first use.</summary>
        public const string AssetPath = "Assets/Editor/Capture/MeasureSettings.asset";

        [Header("Output")]
        [Tooltip("The folder both commands write their files into, relative to the project folder.")]
        [SerializeField] private string outputFolder = "Claude outputs/performance";

        [Header("Measure Performance")]
        [Tooltip("How often each situation is measured and counted. One more run comes first and is not counted.")]
        [SerializeField] private int countedRepeats = 5;

        [Tooltip("Frames counted in one repeat of a situation in which nothing is done: Home and the level standing still.")]
        [SerializeField] private int stillFrames = 300;

        [Tooltip("Frames counted in one repeat of dragging a block to and fro.")]
        [SerializeField] private int dragFrames = 180;

        [Tooltip("Frames the dragged block takes from its place to the next cell, and as many back.")]
        [SerializeField] private int dragSweepFrames = 30;

        [Tooltip("Frames that pass before the first counted one, so that nothing the run itself did is counted.")]
        [SerializeField] private int leadInFrames = 5;

        [Tooltip("The most frames one repeat can count; an action that lasts longer is not available. Room for this many is set aside before counting.")]
        [SerializeField] private int maxCountedFrames = 20000;

        [Tooltip("Seconds a dragged block is held over the next cell before it is released, so it has caught up with the pointer.")]
        [SerializeField] private float dragHoldSeconds = 0.4f;

        [Tooltip("How far, in cells, a block that clears where it stands is pushed toward its gate.")]
        [SerializeField] private float pushCells = 1f;

        [Tooltip("The most clearing moves played first when the level starts with no move that clears nothing.")]
        [SerializeField] private int maxSetupMoves = 20;

        [Tooltip("The most repeats of one situation thrown away and run again because the Game view lost focus or the game made another move, before it is given up.")]
        [SerializeField] private int maxDiscardedRepeats = 10;

        [Tooltip("How many lives below the cap the save of 'Home while lives refill' holds.")]
        [SerializeField] private int livesMissing = 1;

        [Tooltip("How long a state is waited for before the situation is given up. Only time with the Editor in front counts.")]
        [SerializeField] private float timeoutSeconds = 20f;

        [Tooltip("Frames waited after every motion.")]
        [SerializeField] private int settleFrames = 3;

        [Header("Build Web And Save Sizes")]
        [Tooltip("The folder the web build goes into, relative to the project folder. Git must ignore it.")]
        [SerializeField] private string webBuildFolder = "Builds/Web";

        [Tooltip("How many of the largest assets are listed.")]
        [SerializeField] private int largestAssets = 30;

        /// <summary>The folder both commands write into, relative to the project folder.</summary>
        public string OutputFolder => outputFolder;

        /// <summary>How often each situation is counted.</summary>
        public int CountedRepeats => countedRepeats;

        /// <summary>Frames counted in one repeat of a situation standing still.</summary>
        public int StillFrames => stillFrames;

        /// <summary>Frames counted in one repeat of dragging.</summary>
        public int DragFrames => dragFrames;

        /// <summary>Frames from the block's place to the next cell while dragging.</summary>
        public int DragSweepFrames => dragSweepFrames;

        /// <summary>Frames that pass before the first counted one.</summary>
        public int LeadInFrames => leadInFrames;

        /// <summary>The most frames one repeat can count.</summary>
        public int MaxCountedFrames => maxCountedFrames;

        /// <summary>Seconds a block is held over the next cell before its release.</summary>
        public float DragHoldSeconds => dragHoldSeconds;

        /// <summary>How far a block is pushed toward its gate, in cells.</summary>
        public float PushCells => pushCells;

        /// <summary>The most clearing moves played first.</summary>
        public int MaxSetupMoves => maxSetupMoves;

        /// <summary>The most repeats of one situation that are thrown away.</summary>
        public int MaxDiscardedRepeats => maxDiscardedRepeats;

        /// <summary>Lives below the cap while lives refill.</summary>
        public int LivesMissing => livesMissing;

        /// <summary>How long a state is waited for, in seconds with the Editor in front.</summary>
        public float TimeoutSeconds => timeoutSeconds;

        /// <summary>Frames waited after every motion.</summary>
        public int SettleFrames => settleFrames;

        /// <summary>The folder of the web build, relative to the project folder.</summary>
        public string WebBuildFolder => webBuildFolder;

        /// <summary>How many of the largest assets are listed.</summary>
        public int LargestAssets => largestAssets;

        /// <summary>What makes these settings unusable, each naming its field; empty when there is nothing.</summary>
        public IReadOnlyList<string> Problems()
        {
            var problems = new List<string>();
            RequireText(problems, outputFolder, "Output Folder");
            RequireText(problems, webBuildFolder, "Web Build Folder");
            RequirePositive(problems, countedRepeats, "Counted Repeats");
            RequirePositive(problems, stillFrames, "Still Frames");
            RequirePositive(problems, dragFrames, "Drag Frames");
            RequirePositive(problems, dragSweepFrames, "Drag Sweep Frames");
            RequirePositive(problems, leadInFrames, "Lead In Frames");
            RequirePositive(problems, maxCountedFrames, "Max Counted Frames");
            RequirePositive(problems, dragHoldSeconds, "Drag Hold Seconds");
            RequirePositive(problems, pushCells, "Push Cells");
            RequirePositive(problems, maxDiscardedRepeats, "Max Discarded Repeats");
            RequirePositive(problems, livesMissing, "Lives Missing");
            RequirePositive(problems, timeoutSeconds, "Timeout Seconds");
            RequirePositive(problems, settleFrames, "Settle Frames");
            RequirePositive(problems, largestAssets, "Largest Assets");
            if (maxSetupMoves < 0)
            {
                problems.Add($"Max Setup Moves is {maxSetupMoves}; it may not be negative.");
            }

            if (stillFrames >= maxCountedFrames || dragFrames >= maxCountedFrames)
            {
                problems.Add("Max Counted Frames must be above Still Frames and Drag Frames.");
            }

            return problems;
        }

        /// <summary>The settings at <see cref="AssetPath"/>, created with the defaults when missing.</summary>
        public static MeasureSettings GetOrCreate()
        {
            var existing = Load();
            if (existing != null)
            {
                return existing;
            }

            var created = CreateInstance<MeasureSettings>();
            AssetDatabase.CreateAsset(created, AssetPath);
            AssetDatabase.SaveAssets();
            return created;
        }

        /// <summary>The settings at <see cref="AssetPath"/>; null when they do not exist.</summary>
        public static MeasureSettings Load() => AssetDatabase.LoadAssetAtPath<MeasureSettings>(AssetPath);

        private static void RequireText(List<string> problems, string value, string field)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                problems.Add($"{field} is empty.");
            }
        }

        private static void RequirePositive(List<string> problems, float value, string field)
        {
            if (!(value > 0f))
            {
                problems.Add($"{field} is {value.ToString(CultureInfo.InvariantCulture)}; it must be above 0.");
            }
        }
    }
}
