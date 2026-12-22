using System;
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

        /// <summary>The sprite of <paramref name="surface"/> in this theme.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="surface"/> is not a themed surface.</exception>
        public Sprite SurfaceOf(ThemeSurface surface)
        {
            switch (surface)
            {
                case ThemeSurface.IconButton:
                    return iconButton;
                case ThemeSurface.JokerButton:
                    return jokerButton;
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
    /// The interface surfaces baked once per theme (Module 50). The numbers
    /// are saved in prefabs, so each keeps its own.
    /// </summary>
    public enum ThemeSurface
    {
        /// <summary>The square icon button, 128 by 128.</summary>
        IconButton = 0,

        /// <summary>The round joker button, 148 across, its lip below.</summary>
        JokerButton = 1
    }
}
