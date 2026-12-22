using System;
using System.Collections.Generic;
using System.Linq;
using GateRush.Editor;
using GateRush.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// The heights the interface draws its baked shapes at (Module 50), and
    /// the pass that gives each built Image the sprite baked for its height.
    /// </summary>
    /// <remarks>
    /// A card, a main or secondary button, the gold tag, the streak's fill
    /// and the fixed row are each baked once for every height they are drawn
    /// at, so the gradient runs over the whole face at each
    /// (<see cref="UiArtPainter"/>). Build UI Art bakes the heights listed
    /// here; the builder places each shape at one of them, and a shape placed
    /// at any other height is refused when the prefab is built.
    /// </remarks>
    public static partial class UiPrefabBuilder
    {
        /// <summary>
        /// How far each podium block runs on under the tray's top edge: the
        /// tray's top edge drops round its corner where the outer blocks
        /// stand, and the block's foot — its rounded corners and its lip —
        /// must lie below that, so the block meets the tray with straight
        /// sides. Rounded up to a whole unit, so the blocks' heights are whole.
        /// </summary>
        public static readonly float PodiumTuck = PodiumFootTuck();

        /// <summary>The heights the main button is drawn at, each its face and lip: Play, the hand-made Button Primary, a popup's button, a gold card's price and the lives card's.</summary>
        public static IReadOnlyList<int> MainButtonHeights => Whole(
            PlayHeight, HandMadePrefabSettings.ButtonHeight, PopupButtonHeight, CardButtonHeight, LivesButtonHeight);

        /// <summary>The heights the secondary button is drawn at: the hand-made Button Secondary, and a popup's button.</summary>
        public static IReadOnlyList<int> SecondaryButtonHeights => Whole(HandMadePrefabSettings.ButtonHeight, PopupButtonHeight);

        /// <summary>The red destructive button's one height: the confirmation's Leave or Restart.</summary>
        public static int RedButtonHeight => Whole(PopupRedButtonHeight)[0];

        /// <summary>The level button's one height: the hand-made Level Button's side.</summary>
        public static int LevelButtonHeight => Whole(HandMadePrefabSettings.LevelButtonSize)[0];

        /// <summary>
        /// The heights the card is drawn at, each its face and lip without
        /// its shadow margin: a Store card, the lives card, the streak panel,
        /// the selected tab's tile and the three podium blocks.
        /// </summary>
        public static IReadOnlyList<int> CardHeights => Whole(
            new[] { StoreCardHeight, LivesCardHeight, StreakPanelHeight, TabTileHeight }.Concat(PodiumPlaceTops.Select(PodiumBlockHeight)).ToArray());

        /// <summary>The gold tag's one height.</summary>
        public static int GoldTagHeight => Whole(TagHeight)[0];

        /// <summary>The streak track's fill's one height: the track's.</summary>
        public static int GoldFillHeight => Whole(StreakTrackHeight)[0];

        /// <summary>The player's fixed row's one height: a Ranks row's.</summary>
        public static int HighlightRowHeight => Whole(RanksRowHeight)[0];

        /// <summary>The podium places' tops, first, second and third.</summary>
        private static IReadOnlyList<float> PodiumPlaceTops => new[] { FirstPlaceTop, SecondPlaceTop, ThirdPlaceTop };

        /// <summary>A podium block's height from its place's <paramref name="top"/>: down to the tray's top edge and on under it by <see cref="PodiumTuck"/>.</summary>
        private static float PodiumBlockHeight(float top) => RanksTrayTop + PodiumTuck - top;

        private static float PodiumFootTuck()
        {
            // The outer blocks stand nearest the tray's sides; how far in from
            // them, and how far the tray's rounded corner drops its top edge
            // there.
            var trayLeft = BarSideInset;
            var trayRight = ColumnWidth - BarSideInset;
            var inset = Mathf.Min(SecondPlaceLeft - trayLeft, trayRight - (ThirdPlaceLeft + PodiumWidth));
            float corner = UiArtRecipe.TrayCornerPixels;
            var across = Mathf.Max(0f, corner - inset);
            var drop = corner - Mathf.Sqrt(Mathf.Max(0f, corner * corner - across * across));
            return Mathf.Ceil(drop + UiArtRecipe.CardCornerPixels + UiArtRecipe.CardLipPixels);
        }

        /// <summary>The <paramref name="heights"/> as whole units, refusing one that is not.</summary>
        /// <exception cref="InvalidOperationException">A height is not a whole number of units, so no sprite can be baked for it.</exception>
        private static int[] Whole(params float[] heights)
        {
            var whole = new int[heights.Length];
            for (var i = 0; i < heights.Length; i++)
            {
                whole[i] = Mathf.RoundToInt(heights[i]);
                if (!Mathf.Approximately(whole[i], heights[i]))
                {
                    throw new InvalidOperationException($"A baked shape's height of {heights[i]} is not a whole number of units.");
                }
            }

            return whole.Distinct().ToArray();
        }

        /// <summary>
        /// Gives every main button, its disabled look included, and every
        /// sized theme surface under <paramref name="root"/> the sprite baked
        /// for the height it is drawn at (<see cref="FitThemeSprite"/> for the surfaces), keeping
        /// each change to a nested instance as its override. A resized nested
        /// Button Primary or Button Secondary takes its new height's sprite
        /// here, after the build has placed it.
        /// </summary>
        /// <exception cref="ArgumentException">A shape is drawn at a height Build UI Art does not bake.</exception>
        private static void FitBakedFaces(GameObject root, Sources sources)
        {
            var mainButtons = new HashSet<Sprite>(sources.Themes.MainButtons.Select(sized => sized.Sprite));
            var disabledButtons = new HashSet<Sprite>(sources.Themes.DisabledMainButtons.Select(sized => sized.Sprite));
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite == null || !mainButtons.Contains(image.sprite))
                {
                    continue;
                }

                var height = DrawnHeight(image);
                var sprite = sources.Themes.MainButtonOf(height);
                if (image.sprite != sprite)
                {
                    image.sprite = sprite;
                    RecordIfNested(image);
                }

                // Its disabled look, where it has one, is baked for the same height.
                var button = image.GetComponent<Button>();
                if (button != null && disabledButtons.Contains(button.spriteState.disabledSprite))
                {
                    var disabled = sources.Themes.DisabledMainButtonOf(height);
                    if (button.spriteState.disabledSprite != disabled)
                    {
                        var states = button.spriteState;
                        states.disabledSprite = disabled;
                        button.spriteState = states;
                        RecordIfNested(button);
                    }
                }
            }

            foreach (var themeSprite in root.GetComponentsInChildren<UiThemeSprite>(true))
            {
                if (Theme.IsSized(themeSprite.Surface))
                {
                    FitThemeSprite(themeSprite, sources);
                }
            }
        }

        /// <summary>
        /// Writes into <paramref name="themeSprite"/> the height its target is
        /// drawn at and gives the target the first theme's sprite baked for
        /// it, keeping each change to a nested instance as its override.
        /// </summary>
        /// <exception cref="ArgumentException">The first theme bakes no sprite of the surface at that height.</exception>
        private static void FitThemeSprite(UiThemeSprite themeSprite, Sources sources)
        {
            Image target;
            using (var serialized = new SerializedObject(themeSprite))
            {
                target = (Image)Property(serialized, ThemeSpriteTargetField).objectReferenceValue;
                if (target == null)
                {
                    throw new InvalidOperationException($"{themeSprite.name}'s UI Theme Sprite has no target.");
                }

                var height = Property(serialized, ThemeSpriteHeightField);
                var drawn = DrawnHeight(target);
                if (height.intValue != drawn)
                {
                    height.intValue = drawn;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    RecordIfNested(themeSprite);
                }
            }

            var sprite = sources.Theme.SurfaceOf(themeSprite.Surface, themeSprite.Height);
            if (target.sprite != sprite)
            {
                target.sprite = sprite;
                RecordIfNested(target);
            }
        }

        /// <summary>The height <paramref name="image"/> is drawn at, in whole canvas units.</summary>
        private static int DrawnHeight(Image image) => Mathf.RoundToInt(image.rectTransform.rect.height);

        private static void RecordIfNested(UnityEngine.Object instanceObject)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(instanceObject))
            {
                Record(instanceObject);
            }
        }
    }
}
