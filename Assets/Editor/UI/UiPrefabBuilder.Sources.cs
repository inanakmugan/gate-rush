using System;
using System.Collections.Generic;
using GateRush.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// The inputs of <i>Build UI Prefabs</i>: the paths of every asset it
    /// reads, and <see cref="Sources"/>, which loads and checks them all
    /// before anything is written.
    /// </summary>
    public static partial class UiPrefabBuilder
    {
        // Inputs.
        /// <summary>The UI Config every built screen and every press reads.</summary>
        public const string UiConfigPath = "Assets/Config/UiConfig.asset";
        private const string JokerIconsPath = "Assets/Config/JokerIcons.asset";
        private const string AvatarCatalogPath = "Assets/Config/AvatarCatalog.asset";

        // Module 45 (D77): the owner's generated interface art. Every sprite
        // here is drawn in its own colours, so it is drawn white and never
        // tinted.
        private const string CoinSpritePath = "Assets/Art/Sprites/UI/coin.png";
        private const string CoinStackSpritePath = "Assets/Art/Sprites/UI/coins.png";
        private const string HeartSpritePath = "Assets/Art/Sprites/UI/heart.png";
        private const string FireSpritePath = "Assets/Art/Sprites/UI/fire.png";
        private const string HourglassSpritePath = "Assets/Art/Sprites/UI/hourglass.png";
        private const string LockSpritePath = "Assets/Art/Sprites/UI/lock.png";
        private const string GoldMedalSpritePath = "Assets/Art/Sprites/UI/medal_gold.png";
        private const string SilverMedalSpritePath = "Assets/Art/Sprites/UI/medal_silver.png";
        private const string BronzeMedalSpritePath = "Assets/Art/Sprites/UI/medal_bronze.png";
        private const string RingSelectSpritePath = "Assets/Art/Sprites/UI/ring_select.png";

        // The tabs' icons (Module 50).
        private const string StoreTabSpritePath = "Assets/Art/Sprites/UI/shop.png";
        private const string HomeTabSpritePath = "Assets/Art/Sprites/UI/home.png";
        private const string RanksTabSpritePath = "Assets/Art/Sprites/UI/trophy.png";

        // The game's own round glow (Gate Rush > Art > Generate Art), white, opaque
        // in its middle and clear at its rim: behind a marked joker button.
        private const string RoundGlowSpritePath = "Assets/Art/Generated/RoundGlow.png";

        // The game's own round arrow (Gate Rush > Art > Generate Art), white:
        // the HUD's Restart, which a back arrow would make read as undo
        // (Module 50).
        private const string RestartSpritePath = "Assets/Art/Generated/Restart.png";

        // The white Kenney glyphs that stay on the new buttons (Module 45):
        // the marker's check, and the HUD's and the result panel's Menu
        // (home). Settings' tiles wear the Theme Config's own glyphs.
        private const string CheckSpritePath = "Assets/ThirdParty/Kenney/UIPack/Green/icon_checkmark.png";
        private const string HomeSpritePath = "Assets/ThirdParty/Kenney/GameIcons/home.png";

        // The plus on the top bar's green discs.
        private const string PlusSpritePath = "Assets/ThirdParty/Kenney/GameIcons/plus.png";

        /// <summary>Every asset the build reads, loaded and checked before anything is written.</summary>
        private sealed class Sources
        {
            public int Layer { get; private set; }

            /// <summary>The interface font (<see cref="InterfaceFont"/>), which every built text uses but the logo's.</summary>
            public TMP_FontAsset Font { get; private set; }
            public UiConfig Config { get; private set; }

            /// <summary>The outlined text material, written by <see cref="WriteOutlinedText"/> once every input has loaded.</summary>
            public Material OutlinedText { get; private set; }

            /// <summary>The game's own round glow, white, clear at its rim: a marked joker's glow (Module 43).</summary>
            public Sprite RoundGlow { get; private set; }

            public Sprite Heart { get; private set; }
            public Sprite Coin { get; private set; }
            public Sprite CoinStack { get; private set; }
            public Sprite Fire { get; private set; }
            public Sprite Check { get; private set; }
            public Sprite GoldMedal { get; private set; }
            public Sprite SilverMedal { get; private set; }
            public Sprite BronzeMedal { get; private set; }

            /// <summary>The gold ring over the chosen avatar's disc, drawn in its own colours.</summary>
            public Sprite RingSelect { get; private set; }

            public Sprite Home { get; private set; }

            /// <summary>The HUD's Restart glyph, the game's own round arrow (Module 50).</summary>
            public Sprite Restart { get; private set; }

            public Sprite Hourglass { get; private set; }

            /// <summary>
            /// The theme a prefab is saved in (Module 50): the first. Each
            /// screen applies its own at runtime (<see cref="UiTheme.Apply"/>).
            /// </summary>
            public Theme Theme { get; private set; }

            /// <summary>The white rounded shape, 9-sliced at its corner: the pills, tinted by the theme.</summary>
            public Sprite RoundedShape { get; private set; }

            /// <summary>The white disc: the count badge and the selected joker's ring.</summary>
            public Sprite CircleShape { get; private set; }

            /// <summary>The lock over a locked joker's icon (Module 43).</summary>
            public Sprite Lock { get; private set; }

            public JokerIcons JokerIcons { get; private set; }
            public AvatarCatalog AvatarCatalog { get; private set; }
            public GameObject ButtonClose { get; private set; }
            public GameObject ButtonPrimary { get; private set; }
            public GameObject ButtonRound { get; private set; }
            public GameObject ButtonSecondary { get; private set; }
            public LevelButton LevelButton { get; private set; }

            /// <summary>
            /// The Theme Config: the fixed-colour shapes (the main buttons, the
            /// gold tag and fill, the light panel, the fixed row, the plus
            /// disc, the cog) and their colours.
            /// </summary>
            public ThemeConfig Themes { get; private set; }

            public Sprite Plus { get; private set; }
            public Sprite StoreTabIcon { get; private set; }
            public Sprite HomeTabIcon { get; private set; }
            public Sprite RanksTabIcon { get; private set; }

            /// <summary>The logo's own font asset, with its outline and drop, written by Build UI Art.</summary>
            public TMP_FontAsset LogoFont { get; private set; }

            public static Sources Load()
            {
                var layer = LayerMask.NameToLayer(UiLayerName);
                if (layer < 0)
                {
                    throw new InvalidOperationException($"The project has no '{UiLayerName}' layer. Nothing was written.");
                }

                var buttonPrimary = LoadHandMade(ButtonPrimaryName);

                // The interface font is read from its own path, which Build
                // UI Art writes just before this step, never from a hand-made
                // label, so the first rebuild already draws every text in it.
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(InterfaceFont.AssetPath);
                if (font == null)
                {
                    throw new InvalidOperationException($"{InterfaceFont.AssetPath} is missing; run Gate Rush → UI → Build UI Art. Nothing was written.");
                }

                var config = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
                if (config == null)
                {
                    throw new InvalidOperationException($"{UiConfigPath} is missing. Nothing was written.");
                }

                // The texts written from the config are formatted here, so a
                // config that would throw is refused before anything is written.
                var problems = config.Problems();
                if (problems.Count > 0)
                {
                    throw new InvalidOperationException($"{UiConfigPath} has problems: {string.Join(" ", problems)} Nothing was written.");
                }

                var themes = AssetDatabase.LoadAssetAtPath<ThemeConfig>(ThemeDefaults.ConfigPath);
                if (themes == null)
                {
                    throw new InvalidOperationException(
                        $"{ThemeDefaults.ConfigPath} is missing; run Gate Rush → UI → Apply Theme Defaults. Nothing was written.");
                }

                var themeProblems = themes.Problems();
                if (themeProblems.Count > 0)
                {
                    throw new InvalidOperationException(
                        $"{ThemeDefaults.ConfigPath} has problems: {string.Join(" ", themeProblems)} Nothing was written.");
                }

                var sources = new Sources
                {
                    Theme = themes.Themes[0],
                    RoundedShape = RequireSliced(themes.RoundedShape, "the Theme Config's Rounded Shape"),
                    CircleShape = themes.CircleShape,
                    Layer = layer,
                    Font = font,
                    Config = config,
                    RoundGlow = LoadSprite(RoundGlowSpritePath),
                    Heart = LoadSprite(HeartSpritePath),
                    Coin = LoadSprite(CoinSpritePath),
                    CoinStack = LoadSprite(CoinStackSpritePath),
                    Fire = LoadSprite(FireSpritePath),
                    Check = LoadSprite(CheckSpritePath),
                    GoldMedal = LoadSprite(GoldMedalSpritePath),
                    SilverMedal = LoadSprite(SilverMedalSpritePath),
                    BronzeMedal = LoadSprite(BronzeMedalSpritePath),
                    RingSelect = LoadSprite(RingSelectSpritePath),
                    Home = LoadSprite(HomeSpritePath),
                    Restart = LoadSprite(RestartSpritePath),
                    Hourglass = LoadSprite(HourglassSpritePath),
                    Lock = LoadSprite(LockSpritePath),
                    JokerIcons = LoadJokerIcons(),
                    AvatarCatalog = LoadAvatarCatalog(),
                    ButtonClose = LoadHandMade(ButtonCloseName),
                    ButtonPrimary = buttonPrimary,
                    ButtonRound = LoadHandMade(ButtonRoundName),
                    ButtonSecondary = LoadHandMade(ButtonSecondaryName),
                    LevelButton = Single<LevelButton>(LoadHandMade(LevelButtonName), LevelButtonName),
                    Themes = themes,
                    Plus = LoadSprite(PlusSpritePath),
                    StoreTabIcon = LoadSprite(StoreTabSpritePath),
                    HomeTabIcon = LoadSprite(HomeTabSpritePath),
                    RanksTabIcon = LoadSprite(RanksTabSpritePath),
                    LogoFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(GateRush.UI.Editor.LogoFont.AssetPath)
                        ?? throw new InvalidOperationException(
                            $"{GateRush.UI.Editor.LogoFont.AssetPath} is missing; run Gate Rush → UI → Build UI Art. Nothing was written.")
                };

                foreach (var height in MainButtonHeights)
                {
                    RequireSliced(themes.MainButtonOf(height), $"the Theme Config's Main Button at {height}");
                }

                RequireSliced(themes.GoldTag, "the Theme Config's Gold Tag");
                RequireSliced(themes.GoldFill, "the Theme Config's Gold Fill");
                RequireSliced(themes.HighlightRow, "the Theme Config's Highlight Row");
                RequireSliced(themes.LightPanel, "the Theme Config's Light Panel");
                RequireSliced(themes.RedButton, "the Theme Config's Red Button");
                RequireSliced(themes.SwitchOnTrack, "the Theme Config's Switch On Track");
                RequireSliced(themes.SwitchOffTrack, "the Theme Config's Switch Off Track");
                RequireUsableTints(
                    sources.ButtonClose, sources.ButtonPrimary, sources.ButtonRound, sources.ButtonSecondary, sources.LevelButton.gameObject);
                RequireHandMadePresses(
                    sources.ButtonClose, sources.ButtonPrimary, sources.ButtonRound, sources.ButtonSecondary, sources.LevelButton.gameObject);
                return sources;
            }

            /// <summary>
            /// Refuses hand-made prefabs whose buttons have no press yet
            /// (Module 47), naming each prefab and button, before anything is
            /// written: Apply Hand-Made Prefab Settings adds them.
            /// </summary>
            private static void RequireHandMadePresses(params GameObject[] prefabs)
            {
                var missing = new List<string>();
                foreach (var prefab in prefabs)
                {
                    foreach (var button in ButtonsWithoutPress(prefab))
                    {
                        missing.Add($"{prefab.name}: {button}");
                    }
                }

                if (missing.Count > 0)
                {
                    throw new InvalidOperationException(
                        $"These hand-made Buttons have no Press Feedback with a UI Config: {string.Join("; ", missing)}. " +
                        "Run Gate Rush → UI → Apply Hand-Made Prefab Settings first. Nothing was written.");
                }
            }

            /// <summary>
            /// Creates or updates the outlined text material from the
            /// interface font: the build's first write, after every input has
            /// loaded and been checked.
            /// </summary>
            public void WriteOutlinedText()
            {
                OutlinedText = WriteOutlinedTextMaterial(Font);
            }

            /// <summary>
            /// Refuses a hand-made prefab holding a tint the build could not
            /// apply — one with no target, or a role removed by Module 45,
            /// such as a coin or heart tint the Top Bar still carries.
            /// </summary>
            private static void RequireUsableTints(params GameObject[] prefabs)
            {
                var missing = new List<string>();
                foreach (var prefab in prefabs)
                {
                    foreach (var tint in prefab.GetComponentsInChildren<UiTint>(true))
                    {
                        tint.AddMissing(missing);
                    }
                }

                if (missing.Count > 0)
                {
                    throw new InvalidOperationException(
                        $"The hand-made prefabs hold tints the build cannot apply: {string.Join("; ", missing)}. Nothing was written.");
                }
            }
        }
    }
}
