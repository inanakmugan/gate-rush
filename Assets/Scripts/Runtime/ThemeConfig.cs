using System;
using System.Collections.Generic;
using UnityEngine;

namespace GateRush.Runtime
{
    /// <summary>
    /// The interface's themes (Module 50, D84): one entry per theme, each with
    /// the campaign level it starts at, its painting, its sky, its seven
    /// colours and its baked surfaces; the colours that are the same in every
    /// theme; and the white shapes tinted at runtime. Prefabs, code and the
    /// art commands all read the colours from here.
    /// </summary>
    /// <remarks>
    /// <para>Every value is written by commands, never tuned in the
    /// Inspector: <i>Gate Rush → UI → Apply Theme Defaults</i> writes the
    /// start levels, paintings and colours from <c>ThemeDefaults.cs</c> each
    /// time it runs, and <i>Gate Rush → UI → Build UI Art</i> the sprites it
    /// draws.</para>
    /// <para>The start levels and the paintings share one entry, so the
    /// themes can never follow a second list. Which theme shows is
    /// <see cref="ThemePick"/>'s.</para>
    /// </remarks>
    [CreateAssetMenu(fileName = "ThemeConfig", menuName = "Gate Rush/Theme Config")]
    public sealed class ThemeConfig : ScriptableObject
    {
        /// <summary>The campaign's first level, where the first theme must start.</summary>
        public const int FirstCampaignLevel = 1;

        /// <summary>The least contrast white text needs on a theme's body and deep (Module 50; WCAG's large text).</summary>
        public const double MinWhiteTextContrast = 3.0;

        /// <summary>The least contrast ink needs on the light inner panel (Module 50; WCAG's body text).</summary>
        public const double MinInkContrast = 4.5;

        // WCAG's flare term in the contrast ratio and its relative luminance
        // weights and sRGB transfer constants: a standard, not tunables.
        private const double ContrastFlare = 0.05;
        private const double LuminanceRed = 0.2126;
        private const double LuminanceGreen = 0.7152;
        private const double LuminanceBlue = 0.0722;
        private const double SrgbLinearLimit = 0.04045;
        private const double SrgbLinearSlope = 12.92;
        private const double SrgbOffset = 0.055;
        private const double SrgbScale = 1.055;
        private const double SrgbGamma = 2.4;

        private const string WrittenByDefaults = " Written by Apply Theme Defaults each time it runs; tune it in ThemeDefaults.cs, not here.";

        [Tooltip("The themes, the first starting at level 1 and the starts rising. Apply Theme Defaults writes the start levels, paintings and colours each time it runs, so a value is tuned in ThemeDefaults.cs, not here; Build UI Art writes the sprites.")]
        [SerializeField] private Theme[] themes = Array.Empty<Theme>();

        [Header("The same in every theme")]
        [Tooltip("The main button's top." + WrittenByDefaults)]
        [SerializeField] private Color greenTop;

        [Tooltip("The main button's colour at its middle stop, the share of the face the art recipe names." + WrittenByDefaults)]
        [SerializeField] private Color greenMiddle;

        [Tooltip("The main button's foot." + WrittenByDefaults)]
        [SerializeField] private Color greenFoot;

        [Tooltip("The main button's light line along its top, drawn at the strength the art recipe names." + WrittenByDefaults)]
        [SerializeField] private Color greenRim;

        [Tooltip("The main button's lip." + WrittenByDefaults)]
        [SerializeField] private Color greenLip;

        [Tooltip("The destructive and close buttons' top." + WrittenByDefaults)]
        [SerializeField] private Color redTop;

        [Tooltip("The destructive and close buttons' foot." + WrittenByDefaults)]
        [SerializeField] private Color redFoot;

        [Tooltip("The destructive and close buttons' lip." + WrittenByDefaults)]
        [SerializeField] private Color redLip;

        [Tooltip("A tag's and the active streak marker's top." + WrittenByDefaults)]
        [SerializeField] private Color goldTop;

        [Tooltip("A tag's and the active streak marker's foot." + WrittenByDefaults)]
        [SerializeField] private Color goldFoot;

        [Tooltip("A tag's and the active streak marker's lip." + WrittenByDefaults)]
        [SerializeField] private Color goldLip;

        [Tooltip("The light inner panel's top." + WrittenByDefaults)]
        [SerializeField] private Color panelTop;

        [Tooltip("The light inner panel's foot." + WrittenByDefaults)]
        [SerializeField] private Color panelFoot;

        [Tooltip("A tag's text." + WrittenByDefaults)]
        [SerializeField] private Color tagText;

        [Tooltip("A \"-1\" on the light panel." + WrittenByDefaults)]
        [SerializeField] private Color lossText;

        [Tooltip("The top of the player's fixed row on Ranks." + WrittenByDefaults)]
        [SerializeField] private Color highlightTop;

        [Tooltip("The foot of the player's fixed row on Ranks." + WrittenByDefaults)]
        [SerializeField] private Color highlightFoot;

        [Tooltip("The ring round the first place's avatar on the Ranks podium." + WrittenByDefaults)]
        [SerializeField] private Color firstPlaceRing;

        [Tooltip("The ring round the second place's avatar on the Ranks podium." + WrittenByDefaults)]
        [SerializeField] private Color secondPlaceRing;

        [Tooltip("The ring round the third place's avatar on the Ranks podium." + WrittenByDefaults)]
        [SerializeField] private Color thirdPlaceRing;

        [Tooltip("The top of a switch's track while it is on." + WrittenByDefaults)]
        [SerializeField] private Color switchOnTop;

        [Tooltip("The foot of a switch's track while it is on." + WrittenByDefaults)]
        [SerializeField] private Color switchOnFoot;

        [Tooltip("A switch's track while it is off." + WrittenByDefaults)]
        [SerializeField] private Color switchOff;

        [Tooltip("The disabled main button's face at its top." + WrittenByDefaults)]
        [SerializeField] private Color disabledTop;

        [Tooltip("The disabled main button's face at its foot." + WrittenByDefaults)]
        [SerializeField] private Color disabledFoot;

        [Tooltip("The disabled main button's lip." + WrittenByDefaults)]
        [SerializeField] private Color disabledLip;

        [Header("White shapes, tinted at runtime (Build UI Art)")]
        [Tooltip("A white rounded rectangle, 9-sliced: the board's gate slots, floor and cell tiles, and the pills.")]
        [SerializeField] private Sprite roundedShape;

        [Tooltip("A white disc: the count badges and the streak markers.")]
        [SerializeField] private Sprite circleShape;

        [Header("Fixed-colour shapes (Build UI Art)")]
        [Tooltip("The main button, green, one per height it is drawn at, its gradient over the whole face at each: Button Primary's face, Play and the Store's price buttons.")]
        [SerializeField] private SizedSprite[] mainButtons = Array.Empty<SizedSprite>();

        [Tooltip("The main button's disabled look in the same baked shape, grey, one per height as the main buttons: Button Primary's disabled sprite.")]
        [SerializeField] private SizedSprite[] disabledMainButtons = Array.Empty<SizedSprite>();

        [Tooltip("The gold tag at its one height, sliced side to side: the Store's \"Popular\" and \"Best value\".")]
        [SerializeField] private Sprite goldTag;

        [Tooltip("The streak track's fill at the track's height, gold, sliced side to side.")]
        [SerializeField] private Sprite goldFill;

        [Tooltip("The light inner panel, 9-sliced: a card's picture area and the Ranks rows.")]
        [SerializeField] private Sprite lightPanel;

        [Tooltip("The player's fixed row on Ranks: the light panel's shape at a row's height in the highlight's gradient, sliced side to side.")]
        [SerializeField] private Sprite highlightRow;

        [Tooltip("The round green plus button of the top bar's pills.")]
        [SerializeField] private Sprite plusDisc;

        [Tooltip("The white cog glyph on the top bar's settings button.")]
        [SerializeField] private Sprite cogGlyph;

        [Tooltip("The red destructive button at its one height, sliced side to side: the confirmation's Leave and Restart.")]
        [SerializeField] private Sprite redButton;

        [Tooltip("The red square close button, unsliced: Button Close's face, the X of every popup that has one.")]
        [SerializeField] private Sprite closeButton;

        [Tooltip("A switch's track while it is on, green, sliced side to side: the Settings rows.")]
        [SerializeField] private Sprite switchOnTrack;

        [Tooltip("A switch's track while it is off, sliced side to side.")]
        [SerializeField] private Sprite switchOffTrack;

        [Tooltip("The white chevron of the Privacy row, tinted the theme's ink.")]
        [SerializeField] private Sprite chevronGlyph;

        [Tooltip("The Sound tile's white glyph: a speaker with two waves. Build UI Art draws it.")]
        [SerializeField] private Sprite speakerGlyph;

        [Tooltip("The Haptics tile's white glyph: a phone with vibration marks. Build UI Art draws it.")]
        [SerializeField] private Sprite phoneGlyph;

        [Tooltip("The Privacy tile's white glyph: a shield. Build UI Art draws it.")]
        [SerializeField] private Sprite shieldGlyph;

        [Tooltip("The gold rays behind the coin of a campaign win.")]
        [SerializeField] private Sprite raysGlyph;

        [Tooltip("A played level's button in the Levels grid: the square button's shape in green, sliced side to side.")]
        [SerializeField] private Sprite levelButtonPlayed;

        /// <summary>The themes, in the order their start levels rise.</summary>
        public IReadOnlyList<Theme> Themes => themes ?? Array.Empty<Theme>();

        /// <summary>The main button's top.</summary>
        public Color GreenTop => greenTop;

        /// <summary>The main button's colour at its middle stop.</summary>
        public Color GreenMiddle => greenMiddle;

        /// <summary>The main button's foot.</summary>
        public Color GreenFoot => greenFoot;

        /// <summary>The main button's light line along its top.</summary>
        public Color GreenRim => greenRim;

        /// <summary>The main button's lip.</summary>
        public Color GreenLip => greenLip;

        /// <summary>The destructive and close buttons' top.</summary>
        public Color RedTop => redTop;

        /// <summary>The destructive and close buttons' foot.</summary>
        public Color RedFoot => redFoot;

        /// <summary>The destructive and close buttons' lip.</summary>
        public Color RedLip => redLip;

        /// <summary>A tag's top.</summary>
        public Color GoldTop => goldTop;

        /// <summary>A tag's foot.</summary>
        public Color GoldFoot => goldFoot;

        /// <summary>A tag's lip.</summary>
        public Color GoldLip => goldLip;

        /// <summary>The light inner panel's top.</summary>
        public Color PanelTop => panelTop;

        /// <summary>The light inner panel's foot.</summary>
        public Color PanelFoot => panelFoot;

        /// <summary>A tag's text.</summary>
        public Color TagText => tagText;

        /// <summary>A "-1" on the light panel.</summary>
        public Color LossText => lossText;

        /// <summary>The top of the player's fixed row on Ranks.</summary>
        public Color HighlightTop => highlightTop;

        /// <summary>The foot of the player's fixed row on Ranks.</summary>
        public Color HighlightFoot => highlightFoot;

        /// <summary>The top of a switch's track while it is on.</summary>
        public Color SwitchOnTop => switchOnTop;

        /// <summary>The foot of a switch's track while it is on.</summary>
        public Color SwitchOnFoot => switchOnFoot;

        /// <summary>A switch's track while it is off.</summary>
        public Color SwitchOff => switchOff;

        /// <summary>The disabled main button's face at its top, at its foot, and its lip.</summary>
        public Color DisabledTop => disabledTop;

        /// <inheritdoc cref="DisabledTop"/>
        public Color DisabledFoot => disabledFoot;

        /// <inheritdoc cref="DisabledTop"/>
        public Color DisabledLip => disabledLip;

        /// <summary>The red destructive button, sliced side to side.</summary>
        public Sprite RedButton => redButton;

        /// <summary>The red square close button, unsliced.</summary>
        public Sprite CloseButton => closeButton;

        /// <summary>A switch's track while it is on, sliced side to side.</summary>
        public Sprite SwitchOnTrack => switchOnTrack;

        /// <summary>A switch's track while it is off, sliced side to side.</summary>
        public Sprite SwitchOffTrack => switchOffTrack;

        /// <summary>The white chevron of the Privacy row.</summary>
        public Sprite ChevronGlyph => chevronGlyph;

        /// <summary>The Sound tile's white speaker.</summary>
        public Sprite SpeakerGlyph => speakerGlyph;

        /// <summary>The Haptics tile's white phone.</summary>
        public Sprite PhoneGlyph => phoneGlyph;

        /// <summary>The Privacy tile's white shield.</summary>
        public Sprite ShieldGlyph => shieldGlyph;

        /// <summary>The gold rays behind a campaign win's coin.</summary>
        public Sprite RaysGlyph => raysGlyph;

        /// <summary>A played level's green button, sliced side to side.</summary>
        public Sprite LevelButtonPlayed => levelButtonPlayed;

        /// <summary>The rings round the podium's avatars, first, second and third.</summary>
        public IReadOnlyList<Color> PlaceRings => Array.AsReadOnly(new[] { firstPlaceRing, secondPlaceRing, thirdPlaceRing });

        /// <summary>The white rounded rectangle, 9-sliced.</summary>
        public Sprite RoundedShape => roundedShape;

        /// <summary>The white disc.</summary>
        public Sprite CircleShape => circleShape;

        /// <summary>The main buttons, one per height they are drawn at.</summary>
        public IReadOnlyList<SizedSprite> MainButtons => mainButtons ?? Array.Empty<SizedSprite>();

        /// <summary>The main buttons' disabled look, one per height they are drawn at.</summary>
        public IReadOnlyList<SizedSprite> DisabledMainButtons => disabledMainButtons ?? Array.Empty<SizedSprite>();

        /// <summary>The gold tag, sliced side to side.</summary>
        public Sprite GoldTag => goldTag;

        /// <summary>The streak track's gold fill, sliced side to side.</summary>
        public Sprite GoldFill => goldFill;

        /// <summary>The light inner panel, 9-sliced.</summary>
        public Sprite LightPanel => lightPanel;

        /// <summary>The player's fixed row on Ranks, sliced side to side.</summary>
        public Sprite HighlightRow => highlightRow;

        /// <summary>The round green plus button.</summary>
        public Sprite PlusDisc => plusDisc;

        /// <summary>The white cog glyph.</summary>
        public Sprite CogGlyph => cogGlyph;

        /// <summary>The main button baked to be drawn <paramref name="height"/> high in canvas units: its face and lip, as it has no shadow margin.</summary>
        /// <exception cref="ArgumentException">None is baked at that height.</exception>
        public Sprite MainButtonOf(int height) => SizedSprite.Of(MainButtons, height, "main button");

        /// <summary>The main button's disabled look baked to be drawn <paramref name="height"/> high, as <see cref="MainButtonOf"/>.</summary>
        /// <exception cref="ArgumentException">None is baked at that height.</exception>
        public Sprite DisabledMainButtonOf(int height) => SizedSprite.Of(DisabledMainButtons, height, "disabled main button");

        /// <summary>The start levels of <see cref="Themes"/>, in order.</summary>
        public IReadOnlyList<int> StartLevels
        {
            get
            {
                var entries = Themes;
                var starts = new int[entries.Count];
                for (var i = 0; i < starts.Length; i++)
                {
                    starts[i] = entries[i]?.StartLevel ?? 0;
                }

                return starts;
            }
        }

        /// <summary>The front end's theme at <paramref name="campaignLevelNumber"/>; the last once the campaign is over (null).</summary>
        /// <exception cref="InvalidOperationException">There is no theme; <see cref="Problems"/> reports it.</exception>
        public Theme ForCampaignPosition(int? campaignLevelNumber) =>
            Themes[ThemePick.ForCampaignPosition(StartLevelsOrThrow(), campaignLevelNumber)];

        /// <summary>The theme of the level numbered <paramref name="levelNumber"/>; the first for a level outside the campaign (null).</summary>
        /// <exception cref="InvalidOperationException">There is no theme; <see cref="Problems"/> reports it.</exception>
        public Theme ForLevel(int? levelNumber) =>
            Themes[ThemePick.ForLevel(StartLevelsOrThrow(), levelNumber)];

        /// <summary>
        /// The contrast ratio between two colours, by WCAG 2's relative
        /// luminance: from 1 (the same) to 21 (black on white). Alpha is
        /// ignored.
        /// </summary>
        public static double ContrastRatio(Color a, Color b)
        {
            var la = RelativeLuminance(a);
            var lb = RelativeLuminance(b);
            var lighter = Math.Max(la, lb);
            var darker = Math.Min(la, lb);
            return (lighter + ContrastFlare) / (darker + ContrastFlare);
        }

        /// <summary>
        /// Everything that would leave a theme unusable, each naming its
        /// element and field: no theme; a first start that is not level 1;
        /// starts that do not rise; a missing painting, sky or baked sprite; a
        /// colour that is not opaque; white text on a body or deep, or ink on
        /// the light panel, below its contrast; and a missing white shape.
        /// Empty when the config is usable.
        /// </summary>
        public List<string> Problems()
        {
            var problems = new List<string>();
            var entries = Themes;
            if (entries.Count == 0)
            {
                problems.Add($"{name}: Themes is empty; run Gate Rush → UI → Apply Theme Defaults.");
                return problems;
            }

            for (var i = 0; i < entries.Count; i++)
            {
                var theme = entries[i];
                if (theme == null)
                {
                    problems.Add($"{name}: Themes element {i} is missing.");
                    continue;
                }

                var element = $"{name}: Themes element {i}";
                if (i == 0 && theme.StartLevel != FirstCampaignLevel)
                {
                    problems.Add($"{element}: Start Level must be {FirstCampaignLevel}, so every level has a theme.");
                }
                else if (i > 0 && theme.StartLevel <= (entries[i - 1]?.StartLevel ?? 0))
                {
                    problems.Add($"{element}: Start Level must be above element {i - 1}'s.");
                }

                AddIfMissing(problems, element, theme.Painting, "Painting", "Apply Theme Defaults");
                AddIfMissing(problems, element, theme.Sky, "Sky", "Build UI Art");
                AddIfMissing(problems, element, theme.Tray, "Tray", "Build UI Art");
                AddIfMissing(problems, element, theme.IconButton, "Icon Button", "Build UI Art");
                AddIfMissing(problems, element, theme.JokerButton, "Joker Button", "Build UI Art");
                AddIfMissing(problems, element, theme.Cards, "Cards");
                AddIfMissing(problems, element, theme.SecondaryButtons, "Secondary Buttons");
                AddIfMissing(problems, element, theme.TabBand, "Tab Band", "Build UI Art");
                AddIfMissing(problems, element, theme.LevelButton, "Level Button", "Build UI Art");

                foreach (ThemeColor role in Enum.GetValues(typeof(ThemeColor)))
                {
                    AddIfNotOpaque(problems, element, theme.ColorOf(role), role.ToString());
                }

                AddIfLowContrast(problems, element, Color.white, theme.Body, "white text on Body", MinWhiteTextContrast);
                AddIfLowContrast(problems, element, Color.white, theme.Deep, "white text on Deep", MinWhiteTextContrast);
                AddIfLowContrast(problems, element, theme.Ink, panelTop, "Ink on Panel Top", MinInkContrast);
                AddIfLowContrast(problems, element, theme.Ink, panelFoot, "Ink on Panel Foot", MinInkContrast);
            }

            var fixedColours = new (Color colour, string field)[]
            {
                (greenTop, "Green Top"), (greenMiddle, "Green Middle"), (greenFoot, "Green Foot"), (greenRim, "Green Rim"),
                (greenLip, "Green Lip"), (redTop, "Red Top"), (redFoot, "Red Foot"), (redLip, "Red Lip"), (goldTop, "Gold Top"),
                (goldFoot, "Gold Foot"), (goldLip, "Gold Lip"), (panelTop, "Panel Top"), (panelFoot, "Panel Foot"), (tagText, "Tag Text"),
                (lossText, "Loss Text"), (highlightTop, "Highlight Top"), (highlightFoot, "Highlight Foot"),
                (firstPlaceRing, "First Place Ring"), (secondPlaceRing, "Second Place Ring"), (thirdPlaceRing, "Third Place Ring"),
                (switchOnTop, "Switch On Top"), (switchOnFoot, "Switch On Foot"), (switchOff, "Switch Off"),
                (disabledTop, "Disabled Top"), (disabledFoot, "Disabled Foot"), (disabledLip, "Disabled Lip"),
            };
            foreach (var (colour, field) in fixedColours)
            {
                AddIfNotOpaque(problems, name, colour, field);
            }

            AddIfMissing(problems, name, roundedShape, "Rounded Shape", "Build UI Art");
            AddIfMissing(problems, name, circleShape, "Circle Shape", "Build UI Art");
            AddIfMissing(problems, name, MainButtons, "Main Buttons");
            AddIfMissing(problems, name, DisabledMainButtons, "Disabled Main Buttons");
            AddIfMissing(problems, name, goldTag, "Gold Tag", "Build UI Art");
            AddIfMissing(problems, name, goldFill, "Gold Fill", "Build UI Art");
            AddIfMissing(problems, name, lightPanel, "Light Panel", "Build UI Art");
            AddIfMissing(problems, name, highlightRow, "Highlight Row", "Build UI Art");
            AddIfMissing(problems, name, plusDisc, "Plus Disc", "Build UI Art");
            AddIfMissing(problems, name, cogGlyph, "Cog Glyph", "Build UI Art");
            AddIfMissing(problems, name, redButton, "Red Button", "Build UI Art");
            AddIfMissing(problems, name, closeButton, "Close Button", "Build UI Art");
            AddIfMissing(problems, name, switchOnTrack, "Switch On Track", "Build UI Art");
            AddIfMissing(problems, name, switchOffTrack, "Switch Off Track", "Build UI Art");
            AddIfMissing(problems, name, chevronGlyph, "Chevron Glyph", "Build UI Art");
            AddIfMissing(problems, name, speakerGlyph, "Speaker Glyph", "Build UI Art");
            AddIfMissing(problems, name, phoneGlyph, "Phone Glyph", "Build UI Art");
            AddIfMissing(problems, name, shieldGlyph, "Shield Glyph", "Build UI Art");
            AddIfMissing(problems, name, raysGlyph, "Rays Glyph", "Build UI Art");
            AddIfMissing(problems, name, levelButtonPlayed, "Level Button Played", "Build UI Art");
            return problems;
        }

        private IReadOnlyList<int> StartLevelsOrThrow()
        {
            if (Themes.Count == 0)
            {
                throw new InvalidOperationException($"{name} has no theme; run Gate Rush → UI → Apply Theme Defaults.");
            }

            return StartLevels;
        }

        private static double RelativeLuminance(Color colour) =>
            LuminanceRed * ToLinear(colour.r) + LuminanceGreen * ToLinear(colour.g) + LuminanceBlue * ToLinear(colour.b);

        private static double ToLinear(float channel)
        {
            double c = channel;
            return c <= SrgbLinearLimit ? c / SrgbLinearSlope : Math.Pow((c + SrgbOffset) / SrgbScale, SrgbGamma);
        }

        private static void AddIfMissing(List<string> problems, string element, Sprite sprite, string field, string command)
        {
            if (sprite == null)
            {
                problems.Add($"{element}: {field} is not assigned; run Gate Rush → UI → {command}.");
            }
        }

        /// <summary>Names <paramref name="field"/> when it holds no sprite, or an entry without one.</summary>
        private static void AddIfMissing(List<string> problems, string element, IReadOnlyList<SizedSprite> sprites, string field)
        {
            if (sprites.Count == 0)
            {
                problems.Add($"{element}: {field} is empty; run Gate Rush → UI → Build UI Art.");
                return;
            }

            for (var i = 0; i < sprites.Count; i++)
            {
                if (sprites[i].Sprite == null)
                {
                    problems.Add($"{element}: {field} element {i} has no sprite; run Gate Rush → UI → Build UI Art.");
                }
            }
        }

        private static void AddIfNotOpaque(List<string> problems, string element, Color colour, string field)
        {
            if (!(colour.a >= 1f))
            {
                problems.Add($"{element}: {field} must be opaque; run Gate Rush → UI → Apply Theme Defaults.");
            }
        }

        private static void AddIfLowContrast(List<string> problems, string element, Color text, Color surface, string what, double minimum)
        {
            var ratio = ContrastRatio(text, surface);
            if (!(ratio >= minimum))
            {
                problems.Add($"{element}: {what} has a contrast of {ratio:0.00}:1, below {minimum:0.0}:1.");
            }
        }
    }
}
