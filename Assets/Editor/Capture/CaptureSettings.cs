using UnityEditor;
using UnityEngine;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Every tunable of Gate Rush > Dev > Capture All Screens: the image size, the
    /// waits, the output folder and the levels and saves the scenarios use.
    /// Kept at <see cref="AssetPath"/>, created with these defaults on first
    /// use, as the Level Editor's settings are. Everything else the run shows
    /// is derived from the game's own data (<see cref="CaptureGameData"/>).
    /// </summary>
    public sealed class CaptureSettings : ScriptableObject
    {
        /// <summary>Where the settings are kept; Unity writes the asset and its .meta on first use.</summary>
        public const string AssetPath = "Assets/Editor/Capture/CaptureSettings.asset";

        [Header("Images")]
        [Tooltip("The Game view's width in pixels during the run, and every image's.")]
        [SerializeField] private int width = 1080;

        [Tooltip("The Game view's height in pixels during the run, and every image's.")]
        [SerializeField] private int height = 1920;

        [Tooltip("The name of the custom resolution entry the run adds to the Game view, or updates. The Game view stays on it after the run: Unity's API cannot select the earlier size again.")]
        [SerializeField] private string gameViewEntryName = "Gate Rush Capture";

        [Tooltip("The folder latest/ and previous/ are kept in, relative to the project folder.")]
        [SerializeField] private string screensFolder = "Claude outputs/screens";

        [Header("Waits")]
        [Tooltip("How long a state is waited for before the rest of its scenario is skipped. Only time with the Editor in front counts.")]
        [SerializeField] private float timeoutSeconds = 10f;

        [Tooltip("Frames waited after every motion, before a shot.")]
        [SerializeField] private int settleFrames = 3;

        [Tooltip("How far into the Clock's rising \"+N\" beside the timer its shot is taken, as a fraction of the rise's duration.")]
        [SerializeField] private float timeBonusShotFraction = 0.25f;

        [Tooltip("How far into a Rocket's flight its shot is taken, as a fraction of the flight's duration.")]
        [SerializeField] private float rocketFlightShotFraction = 0.5f;

        [Tooltip("How far into the ring of a Rocket's impact its shot is taken, as a fraction of the ring's duration.")]
        [SerializeField] private float rocketImpactShotFraction = 0.27f;

        [Tooltip("How far into a Broom's sweep its shot is taken, as a fraction of the sweep's duration.")]
        [SerializeField] private float broomShotFraction = 0.5f;

        [Header("Levels")]
        [Tooltip("The campaign levels whose board is shot at the start, cards closed.")]
        [SerializeField] private int[] boardLevels = { 1, 12, 20, 25, 29, 30 };

        [Tooltip("The level shot in free play, entered through Settings > Levels, with the held block and the timer warning.")]
        [SerializeField] private int freePlayLevel = 12;

        [Tooltip("The campaign level of Home mid-campaign and of the level's panels and confirmations. At least one joker must be unlocked there.")]
        [SerializeField] private int midCampaignLevel = 12;

        [Tooltip("A campaign level at which every joker is unlocked: the joker bar's shots.")]
        [SerializeField] private int jokerBarLevel = 20;

        [Header("Saves")]
        [Tooltip("The win streak of Home mid-campaign and of the confirmations with a streak at risk.")]
        [SerializeField] private int midCampaignStreak = 4;

        [Tooltip("How many of each joker the joker bar's \"with counts\" save holds.")]
        [SerializeField] private int heldJokers = 2;

        [Tooltip("How many lives below the cap the \"lives not full\" saves hold.")]
        [SerializeField] private int livesMissing = 1;

        [Tooltip("A name the name rule refuses, typed into Profile for its refusal line.")]
        [SerializeField] private string refusedName = "Player#1";

        /// <summary>These settings as plain values.</summary>
        public CaptureChoices ToChoices() =>
            new CaptureChoices(
                width,
                height,
                gameViewEntryName,
                timeoutSeconds,
                settleFrames,
                screensFolder,
                (int[])(boardLevels ?? new int[0]).Clone(),
                freePlayLevel,
                midCampaignLevel,
                midCampaignStreak,
                jokerBarLevel,
                heldJokers,
                livesMissing,
                refusedName,
                timeBonusShotFraction,
                rocketFlightShotFraction,
                rocketImpactShotFraction,
                broomShotFraction);

        /// <summary>The settings at <see cref="AssetPath"/>, created with the defaults when missing.</summary>
        public static CaptureSettings GetOrCreate()
        {
            var existing = AssetDatabase.LoadAssetAtPath<CaptureSettings>(AssetPath);
            if (existing != null)
            {
                return existing;
            }

            var created = CreateInstance<CaptureSettings>();
            AssetDatabase.CreateAsset(created, AssetPath);
            AssetDatabase.SaveAssets();
            return created;
        }

        /// <summary>The settings at <see cref="AssetPath"/>; null when they do not exist.</summary>
        public static CaptureSettings Load() => AssetDatabase.LoadAssetAtPath<CaptureSettings>(AssetPath);
    }
}
