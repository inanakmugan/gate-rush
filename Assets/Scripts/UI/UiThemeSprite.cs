using System.Collections.Generic;
using GateRush.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// Gives one Image the sprite its theme bakes for a surface (Module 50,
    /// D84): a button, a card or a band, in the colours of the screen's
    /// theme, and for a surface baked per height the one baked at
    /// <see cref="Height"/>. Put it beside the Image; <see cref="LevelUi"/>
    /// and <see cref="FrontEnd"/> apply every one under them, with the tints,
    /// when their theme changes (<see cref="UiTheme.Apply"/>).
    /// </summary>
    public sealed class UiThemeSprite : MonoBehaviour
    {
        [Tooltip("Which surface the Image shows.")]
        [SerializeField] private ThemeSurface surface;

        [Tooltip("For a card or a secondary button, the height the Image is drawn at in canvas units, its shadow margin included, which picks the sprite baked for it; written by the UI builder and Apply Hand-Made Prefab Settings. Unused by the other surfaces.")]
        [SerializeField] private int height;

        [Tooltip("The Image whose sprite is set; filled with the Image beside this component when it is added.")]
        [SerializeField] private Image target;

        /// <summary>The surface this component shows.</summary>
        public ThemeSurface Surface => surface;

        /// <summary>The height whose baked sprite a sized surface shows (<see cref="Theme.IsSized"/>).</summary>
        public int Height => height;

        /// <summary>
        /// Sets the target's sprite to <paramref name="theme"/>'s for its
        /// surface and height. Does nothing without a target or a theme.
        /// </summary>
        /// <exception cref="System.ArgumentException">The theme bakes no sprite of a sized surface at <see cref="Height"/>.</exception>
        public void Apply(Theme theme)
        {
            if (target != null && theme != null)
            {
                target.sprite = theme.SurfaceOf(surface, height);
            }
        }

        /// <summary>Adds this component's path to <paramref name="missing"/> when it has no target.</summary>
        public void AddMissing(List<string> missing) =>
            UiParts.AddIfMissing(missing, target, $"UiThemeSprite on '{name}'", nameof(target));

        private void Reset()
        {
            target = GetComponent<Image>();
        }
    }

    /// <summary>Applies a theme to everything under a screen: its tints and its theme sprites.</summary>
    public static class UiTheme
    {
        /// <summary>
        /// Applies <paramref name="theme"/> and <paramref name="config"/> to
        /// every <see cref="UiTint"/> and <see cref="UiThemeSprite"/> under
        /// <paramref name="root"/>, inactive ones included, so a popup that
        /// opens later already wears its screen's theme. A disabled
        /// <see cref="UiThemeSprite"/> is skipped: Button Close, a variant of
        /// Button Round, turns off the theme face it inherits so its red face
        /// stays.
        /// </summary>
        public static void Apply(Component root, UiConfig config, Theme theme)
        {
            UiTint.ApplyAll(root, config, theme);
            var sprites = root.GetComponentsInChildren<UiThemeSprite>(true);
            for (var i = 0; i < sprites.Length; i++)
            {
                if (sprites[i].enabled)
                {
                    sprites[i].Apply(theme);
                }
            }
        }
    }
}
