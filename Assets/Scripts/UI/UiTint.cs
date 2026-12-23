using System;
using System.Collections.Generic;
using GateRush.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// Gives one graphic its colour from <see cref="UiConfig"/> (D69) or, for
    /// a theme role, from the theme of its screen (Module 50): the white
    /// icons, the background, the plain highlight and ring, and the tinted
    /// white shapes; never a sprite drawn in its own colours (Module 45). Put
    /// it beside the Image it tints; <see cref="FrontEnd"/> and
    /// <see cref="LevelUi"/> apply every one under them when they open, and
    /// the level grid applies those of the buttons it creates.
    /// </summary>
    public sealed class UiTint : MonoBehaviour
    {
        [Tooltip("Which colour the graphic takes: a UI Config colour, or from Deep on a colour of the screen's theme.")]
        [SerializeField] private UiColorRole role;

        [Tooltip("The graphic to tint; filled with the Image beside this component when it is added.")]
        [SerializeField] private Graphic target;

        /// <summary>The role this tint gives its graphic.</summary>
        public UiColorRole Role => role;

        /// <summary>True for the roles a theme gives (Module 50): the scrim, and every role from <see cref="UiColorRole.Deep"/> on.</summary>
        public static bool IsThemeRole(UiColorRole role) => ThemeColorOf(role).HasValue;

        /// <summary>
        /// Tints the target with its role's colour: <paramref name="config"/>'s,
        /// or <paramref name="theme"/>'s for a theme role. Does nothing without
        /// a target, nor for a theme role when <paramref name="theme"/> is
        /// null.
        /// </summary>
        public void Apply(UiConfig config, Theme theme)
        {
            if (target == null || (theme == null && IsThemeRole(role)))
            {
                return;
            }

            target.color = ColorFor(role, config, theme);
        }

        /// <summary>
        /// The colour <paramref name="role"/> stands for: <paramref name="config"/>'s,
        /// or <paramref name="theme"/>'s for a theme role. The scrim is the
        /// theme's ink at <paramref name="config"/>'s
        /// <see cref="UiConfig.ScrimAlpha"/>.
        /// </summary>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="role"/> is a theme role and <paramref name="theme"/> is null.
        /// </exception>
        public static Color ColorFor(UiColorRole role, UiConfig config, Theme theme)
        {
            var themeColor = ThemeColorOf(role);
            if (!themeColor.HasValue)
            {
                return config.ColorOf(role);
            }

            if (theme == null)
            {
                throw new ArgumentNullException(nameof(theme), $"{role} is a theme colour, so it needs a theme.");
            }

            var color = theme.ColorOf(themeColor.Value);
            if (role == UiColorRole.Scrim)
            {
                color.a = config.ScrimAlpha;
            }

            return color;
        }

        /// <summary>
        /// Adds this tint's path to <paramref name="missing"/> when it has no
        /// target, and when its role is no longer declared — a tint left with
        /// a role that is gone (<see cref="UiColorRole"/>), which would throw on apply.
        /// </summary>
        public void AddMissing(List<string> missing)
        {
            UiParts.AddIfMissing(missing, target, $"UiTint on '{name}'", nameof(target));
            if (!Enum.IsDefined(typeof(UiColorRole), role))
            {
                missing.Add($"UiTint on '{name}' has the role {(int)role}, which is no longer a colour role; remove the tint");
            }
        }

        /// <summary>Applies every tint under <paramref name="root"/>, inactive ones included; theme roles take <paramref name="theme"/>'s colours.</summary>
        public static void ApplyAll(Component root, UiConfig config, Theme theme)
        {
            var tints = root.GetComponentsInChildren<UiTint>(true);
            for (var i = 0; i < tints.Length; i++)
            {
                tints[i].Apply(config, theme);
            }
        }

        /// <summary>
        /// Applies every tint under <paramref name="root"/> with no theme: for
        /// parts made at runtime inside a screen. Their theme roles keep the
        /// colours they were built with.
        /// </summary>
        public static void ApplyAll(Component root, UiConfig config) => ApplyAll(root, config, null);

        /// <summary>The theme colour <paramref name="role"/> stands for; null for a UI Config role.</summary>
        private static ThemeColor? ThemeColorOf(UiColorRole role)
        {
            switch (role)
            {
                case UiColorRole.Deep:
                    return ThemeColor.Deep;
                case UiColorRole.Scrim:
                case UiColorRole.Ink:
                    return ThemeColor.Ink;
                case UiColorRole.High:
                    return ThemeColor.High;
                default:
                    return null;
            }
        }

        private void Reset()
        {
            target = GetComponent<Graphic>();
        }
    }
}
