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

        [Tooltip("The main button's foot." + WrittenByDefaults)]
        [SerializeField] private Color greenFoot;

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

        [Header("White shapes, tinted at runtime (Build UI Art)")]
        [Tooltip("A white rounded rectangle, 9-sliced: the board's gate slots, floor and cell tiles, and the pills.")]
        [SerializeField] private Sprite roundedShape;

        [Tooltip("A white disc: the count badges.")]
        [SerializeField] private Sprite circleShape;

        /// <summary>The themes, in the order their start levels rise.</summary>
        public IReadOnlyList<Theme> Themes => themes ?? Array.Empty<Theme>();

        /// <summary>The main button's top.</summary>
        public Color GreenTop => greenTop;

        /// <summary>The main button's foot.</summary>
        public Color GreenFoot => greenFoot;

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

        /// <summary>The white rounded rectangle, 9-sliced.</summary>
        public Sprite RoundedShape => roundedShape;

        /// <summary>The white disc.</summary>
        public Sprite CircleShape => circleShape;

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
                (greenTop, "Green Top"), (greenFoot, "Green Foot"), (greenLip, "Green Lip"), (redTop, "Red Top"),
                (redFoot, "Red Foot"), (redLip, "Red Lip"), (goldTop, "Gold Top"), (goldFoot, "Gold Foot"),
                (goldLip, "Gold Lip"), (panelTop, "Panel Top"), (panelFoot, "Panel Foot"), (tagText, "Tag Text"),
                (lossText, "Loss Text"),
            };
            foreach (var (colour, field) in fixedColours)
            {
                AddIfNotOpaque(problems, name, colour, field);
            }

            AddIfMissing(problems, name, roundedShape, "Rounded Shape", "Build UI Art");
            AddIfMissing(problems, name, circleShape, "Circle Shape", "Build UI Art");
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
