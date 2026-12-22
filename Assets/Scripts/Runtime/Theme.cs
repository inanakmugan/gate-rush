using System;
using System.Collections.Generic;
using UnityEngine;

namespace GateRush.Runtime
{
    /// <summary>
    /// One theme of the interface (Module 50, D84): the campaign level it
    /// starts at, the front end's painting, the level's blurred sky, the seven
    /// colours of its colour family, and the surfaces baked in those colours.
    /// The start level and the painting share this entry, so the paintings and
    /// the themes can never follow two lists.
    /// </summary>
    /// <remarks>
    /// Every value is written by <i>Gate Rush → UI → Apply Theme Defaults</i>
    /// (the colours, the start level and the painting) and <i>Gate Rush → UI →
    /// Build UI Art</i> (the sky and the baked surfaces). A colour is tuned in
    /// <c>ThemeDefaults.cs</c>, not here: the next run writes the defaults
    /// back.
    /// </remarks>
    [Serializable]
    public sealed class Theme
    {
        private const string TunedInDefaults = " Written by Apply Theme Defaults; tune it in ThemeDefaults.cs, not here.";

        [Tooltip("The campaign level this theme starts at: the first theme at 1, the starts rising." + TunedInDefaults)]
        [SerializeField] private int startLevel;

        [Tooltip("The painting behind the front end while this theme shows." + TunedInDefaults)]
        [SerializeField] private Sprite painting;

        [Tooltip("The level's background: the top of the painting, enlarged and blurred by Build UI Art.")]
        [SerializeField] private Sprite sky;

        [Tooltip("The thin light line along the top of a surface." + TunedInDefaults)]
        [SerializeField] private Color rim;

        [Tooltip("The top of a surface's gradient." + TunedInDefaults)]
        [SerializeField] private Color high;

        [Tooltip("The foot of a surface's gradient." + TunedInDefaults)]
        [SerializeField] private Color body;

        [Tooltip("A surface's lip, the pills and the gate slots." + TunedInDefaults)]
        [SerializeField] private Color deep;

        [Tooltip("The board's floor, between its cells." + TunedInDefaults)]
        [SerializeField] private Color floor;

        [Tooltip("One floor cell's tile." + TunedInDefaults)]
        [SerializeField] private Color cell;

        [Tooltip("Dark text, labels, badges and the scrim." + TunedInDefaults)]
        [SerializeField] private Color ink;

        [Tooltip("The board's tray in this theme's colours, 9-sliced, drawn by Build UI Art.")]
        [SerializeField] private Sprite tray;

        [Tooltip("The square icon button in this theme's colours, drawn by Build UI Art.")]
        [SerializeField] private Sprite iconButton;

        [Tooltip("The round joker button in this theme's colours, drawn by Build UI Art.")]
        [SerializeField] private Sprite jokerButton;

        [Tooltip("The card in this theme's colours, one per height it is drawn at, each with its gradient over the whole face and its shadow margin, drawn by Build UI Art: the Store's cards, the streak panel, the podium's blocks and the selected tab's tile.")]
        [SerializeField] private SizedSprite[] cards = Array.Empty<SizedSprite>();

        [Tooltip("The secondary button in this theme's colours, one per height it is drawn at, drawn by Build UI Art.")]
        [SerializeField] private SizedSprite[] secondaryButtons = Array.Empty<SizedSprite>();

        [Tooltip("The tab bar's band in this theme's colours, drawn by Build UI Art.")]
        [SerializeField] private Sprite tabBand;

        [Tooltip("A level's button in the Levels grid in this theme's colours: the square button's shape at the Level Button's size, sliced side to side, drawn by Build UI Art.")]
        [SerializeField] private Sprite levelButton;

        /// <summary>The campaign level this theme starts at.</summary>
        public int StartLevel => startLevel;

        /// <summary>The front end's painting.</summary>
        public Sprite Painting => painting;

        /// <summary>The level's blurred sky.</summary>
        public Sprite Sky => sky;

        /// <summary>The thin light line along a surface's top.</summary>
        public Color Rim => rim;

        /// <summary>The top of a surface's gradient.</summary>
        public Color High => high;

        /// <summary>The foot of a surface's gradient.</summary>
        public Color Body => body;

        /// <summary>A surface's lip, the pills and the gate slots.</summary>
        public Color Deep => deep;

        /// <summary>The board's floor between its cells.</summary>
        public Color Floor => floor;

        /// <summary>One floor cell's tile.</summary>
        public Color Cell => cell;

        /// <summary>Dark text, labels, badges and the scrim.</summary>
        public Color Ink => ink;

        /// <summary>The board's tray, 9-sliced.</summary>
        public Sprite Tray => tray;

        /// <summary>The square icon button.</summary>
        public Sprite IconButton => iconButton;

        /// <summary>The round joker button.</summary>
        public Sprite JokerButton => jokerButton;

        /// <summary>The cards, one per height they are drawn at.</summary>
        public IReadOnlyList<SizedSprite> Cards => cards ?? Array.Empty<SizedSprite>();

        /// <summary>The secondary buttons, one per height they are drawn at.</summary>
        public IReadOnlyList<SizedSprite> SecondaryButtons => secondaryButtons ?? Array.Empty<SizedSprite>();

        /// <summary>The tab bar's band.</summary>
        public Sprite TabBand => tabBand;

        /// <summary>A level's button in the Levels grid, sliced side to side.</summary>
        public Sprite LevelButton => levelButton;

        /// <summary>
        /// True for a surface baked once per height it is drawn at, whose
        /// gradient runs over the whole face at each: the card and the
        /// secondary button. The others are drawn at one size or stretched.
        /// </summary>
        public static bool IsSized(ThemeSurface surface) => surface == ThemeSurface.Card || surface == ThemeSurface.SecondaryButton;

        /// <summary>
        /// The sprite of <paramref name="surface"/> in this theme: for a sized
        /// surface (<see cref="IsSized"/>) the one baked to be drawn
        /// <paramref name="height"/> high in canvas units, its shadow margin
        /// included; for the others their one sprite, whatever the height.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="surface"/> is not a themed surface.</exception>
        /// <exception cref="ArgumentException">A sized surface has no sprite at <paramref name="height"/>: Build UI Art does not bake it.</exception>
        public Sprite SurfaceOf(ThemeSurface surface, int height = 0)
        {
            switch (surface)
            {
                case ThemeSurface.IconButton:
                    return iconButton;
                case ThemeSurface.JokerButton:
                    return jokerButton;
                case ThemeSurface.Card:
                    return SizedSprite.Of(Cards, height, nameof(ThemeSurface.Card));
                case ThemeSurface.SecondaryButton:
                    return SizedSprite.Of(SecondaryButtons, height, nameof(ThemeSurface.SecondaryButton));
                case ThemeSurface.TabBand:
                    return tabBand;
                case ThemeSurface.Tray:
                    return tray;
                case ThemeSurface.LevelButton:
                    return levelButton;
                default:
                    throw new ArgumentOutOfRangeException(nameof(surface), surface, "Not a themed surface.");
            }
        }

        /// <summary>The colour of <paramref name="role"/> in this theme.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="role"/> is not a theme colour.</exception>
        public Color ColorOf(ThemeColor role)
        {
            switch (role)
            {
                case ThemeColor.Rim:
                    return rim;
                case ThemeColor.High:
                    return high;
                case ThemeColor.Body:
                    return body;
                case ThemeColor.Deep:
                    return deep;
                case ThemeColor.Floor:
                    return floor;
                case ThemeColor.Cell:
                    return cell;
                case ThemeColor.Ink:
                    return ink;
                default:
                    throw new ArgumentOutOfRangeException(nameof(role), role, "Not a theme colour.");
            }
        }
    }

    /// <summary>The seven colours of a theme's family (Module 50).</summary>
    public enum ThemeColor
    {
        /// <summary>The thin light line along a surface's top.</summary>
        Rim,

        /// <summary>The top of a surface's gradient.</summary>
        High,

        /// <summary>The foot of a surface's gradient.</summary>
        Body,

        /// <summary>A surface's lip, the pills and the gate slots.</summary>
        Deep,

        /// <summary>The board's floor between its cells.</summary>
        Floor,

        /// <summary>One floor cell's tile.</summary>
        Cell,

        /// <summary>Dark text, labels, badges and the scrim.</summary>
        Ink
    }

    /// <summary>
    /// One sprite of a surface baked at one height (Module 50): the height
    /// its Image is drawn at in canvas units, its shadow margin included, and
    /// the sprite, whose gradient runs over the whole face at that height. It
    /// is sliced side to side only, so it is drawn at exactly that height.
    /// </summary>
    [Serializable]
    public struct SizedSprite
    {
        [Tooltip("The height its Image is drawn at in canvas units, its shadow margin included.")]
        [SerializeField] private int height;

        [Tooltip("The sprite baked at that height.")]
        [SerializeField] private Sprite sprite;

        /// <summary>Pairs <paramref name="sprite"/> with the <paramref name="height"/> it was baked at.</summary>
        public SizedSprite(int height, Sprite sprite)
        {
            this.height = height;
            this.sprite = sprite;
        }

        /// <summary>The height its Image is drawn at in canvas units, its shadow margin included.</summary>
        public int Height => height;

        /// <summary>The sprite baked at <see cref="Height"/>.</summary>
        public Sprite Sprite => sprite;

        /// <summary>The sprite of <paramref name="sprites"/> baked at <paramref name="height"/>.</summary>
        /// <exception cref="ArgumentException">None is baked at that height; <paramref name="what"/> names the surface.</exception>
        public static Sprite Of(IReadOnlyList<SizedSprite> sprites, int height, string what)
        {
            for (var i = 0; i < sprites.Count; i++)
            {
                if (sprites[i].height == height && sprites[i].sprite != null)
                {
                    return sprites[i].sprite;
                }
            }

            throw new ArgumentException($"No {what} is baked at height {height}; run Gate Rush → UI → Build UI Art.", nameof(height));
        }
    }

    /// <summary>
    /// The interface surfaces baked per theme (Module 50). The numbers are
    /// saved in prefabs, so each keeps its own.
    /// </summary>
    public enum ThemeSurface
    {
        /// <summary>The square icon button, 128 by 128.</summary>
        IconButton = 0,

        /// <summary>The round joker button, 148 across, its lip below.</summary>
        JokerButton = 1,

        /// <summary>The card: corner 44, lip 11, high to body over the whole face, one sprite per height, with its shadow margin.</summary>
        Card = 2,

        /// <summary>The secondary button: corner 50, lip 11, one sprite per height.</summary>
        SecondaryButton = 3,

        /// <summary>The tab bar's band: a rim line over body to deep.</summary>
        TabBand = 4,

        /// <summary>The tray: the board's, the Ranks list's and every popup's body, 9-sliced with its shadow margin.</summary>
        Tray = 5,

        /// <summary>A level's button in the Levels grid: the square button's shape at the Level Button's size.</summary>
        LevelButton = 6
    }
}
