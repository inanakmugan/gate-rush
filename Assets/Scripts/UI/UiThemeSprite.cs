using System.Collections.Generic;
using GateRush.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// Gives one Image the sprite its theme bakes for a surface (Module 50,
    /// D84): the square icon button or the round joker button, in the colours
    /// of the screen's theme. Put it beside the Image; <see cref="LevelUi"/>
    /// and <see cref="FrontEnd"/> apply every one under them, with the tints,
    /// when their theme changes (<see cref="UiTheme.Apply"/>).
    /// </summary>
    public sealed class UiThemeSprite : MonoBehaviour
    {
        [Tooltip("Which surface the Image shows.")]
        [SerializeField] private ThemeSurface surface;

        [Tooltip("The Image whose sprite is set; filled with the Image beside this component when it is added.")]
        [SerializeField] private Image target;

        /// <summary>The surface this component shows.</summary>
        public ThemeSurface Surface => surface;

        /// <summary>Sets the target's sprite to <paramref name="theme"/>'s for its surface. Does nothing without a target or a theme.</summary>
        public void Apply(Theme theme)
        {
            if (target != null && theme != null)
            {
                target.sprite = theme.SurfaceOf(surface);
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
        /// opens later already wears its screen's theme.
        /// </summary>
        public static void Apply(Component root, UiConfig config, Theme theme)
        {
            UiTint.ApplyAll(root, config, theme);
            var sprites = root.GetComponentsInChildren<UiThemeSprite>(true);
            for (var i = 0; i < sprites.Length; i++)
            {
                sprites[i].Apply(theme);
            }
        }
    }
}
