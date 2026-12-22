using System;
using TMPro;
using UnityEngine;

namespace GateRush.UI
{
    /// <summary>
    /// An icon and a label centred together as one group on their pill
    /// (Module 50): the HUD's hourglass and timer, its coin and gold, and a
    /// joker's coin and price or its unlock level. The icon stands at the
    /// group's left, the label <see cref="gap"/> beside it; a hidden icon
    /// takes no room, so a label alone is centred alone. When
    /// <see cref="fitsPill"/>, the pill takes the group's width plus
    /// <see cref="padding"/> at each end, never narrower than it is high.
    /// </summary>
    /// <remarks>
    /// <para>When <see cref="holdsWidestDigits"/>, the label's width is
    /// measured with every digit replaced by the font's widest, so the group
    /// stands still while a timer or a counter ticks; it moves only when the
    /// number of characters changes.</para>
    /// <para>The group is laid out again only when the label's text or the
    /// icon's shown state changed since the last layout, checked once a
    /// frame, so a frame without a change measures nothing and moves nothing.
    /// The icon and the label are anchored at the pill's centre with their
    /// pivots at their left; the label is left aligned.</para>
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PillGroup : MonoBehaviour
    {
        // The digits a counter shows, from which the widest is measured once.
        private const string Digits = "0123456789";

        [Tooltip("The icon at the group's left; hidden, it takes no room.")]
        [SerializeField] private RectTransform icon;

        [Tooltip("The label beside the icon, left aligned.")]
        [SerializeField] private TMP_Text label;

        [Tooltip("The space between the icon and the label, in canvas units; written by the UI builder.")]
        [SerializeField] private float gap;

        [Tooltip("The space kept at each end of the pill when it fits the group, in canvas units; written by the UI builder.")]
        [SerializeField] private float padding;

        [Tooltip("When on, the pill takes the group's width plus the padding at each end.")]
        [SerializeField] private bool fitsPill;

        [Tooltip("When on, the label is measured with its digits at the font's widest, so the group stays still as they change.")]
        [SerializeField] private bool holdsWidestDigits;

        private string laidOutText;
        private bool laidOutIconShown;
        private bool isLaidOut;
        private char widestDigit;

        /// <summary>
        /// Lays the group out for the label's current text and the icon's
        /// current shown state, now. The UI builder calls it so a prefab is
        /// saved laid out for its placeholder.
        /// </summary>
        public void Fit()
        {
            var isIconShown = icon != null && icon.gameObject.activeSelf;
            var text = label.text ?? string.Empty;
            var measured = holdsWidestDigits ? WithWidestDigits(text, WidestDigit()) : text;
            var textWidth = text.Length == 0 ? 0f : label.GetPreferredValues(measured).x;
            var pill = (RectTransform)transform;
            var layout = Layout(isIconShown ? icon.sizeDelta.x : 0f, gap, textWidth, pill.rect.height, padding, fitsPill, pill.sizeDelta.x);

            if (isIconShown)
            {
                icon.anchoredPosition = new Vector2(layout.IconLeft, icon.anchoredPosition.y);
            }

            var labelRect = label.rectTransform;
            labelRect.anchoredPosition = new Vector2(layout.TextLeft, labelRect.anchoredPosition.y);
            labelRect.sizeDelta = new Vector2(textWidth, labelRect.sizeDelta.y);
            if (fitsPill)
            {
                pill.sizeDelta = new Vector2(layout.PillWidth, pill.sizeDelta.y);
            }

            laidOutText = text;
            laidOutIconShown = isIconShown;
            isLaidOut = true;
        }

        /// <summary>
        /// <paramref name="text"/> with every digit replaced by
        /// <paramref name="widest"/>: what the label is measured as, so its
        /// width depends only on how many characters it holds.
        /// </summary>
        public static string WithWidestDigits(string text, char widest)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var characters = text.ToCharArray();
            for (var i = 0; i < characters.Length; i++)
            {
                if (characters[i] >= '0' && characters[i] <= '9')
                {
                    characters[i] = widest;
                }
            }

            return new string(characters);
        }

        /// <summary>
        /// Where the group's parts stand on a pill <paramref name="pillHeight"/>
        /// high, measured from its centre: the icon
        /// <paramref name="iconWidth"/> wide (0 when hidden, which drops the
        /// gap too), then <paramref name="gap"/>, then the label
        /// <paramref name="textWidth"/> wide (0 when empty, which drops the
        /// gap too), centred together. The pill's width is the group's plus
        /// <paramref name="padding"/> at each end, at least its height, when
        /// <paramref name="fitsPill"/>; otherwise <paramref name="currentWidth"/>.
        /// </summary>
        public static PillGroupLayout Layout(
            float iconWidth, float gap, float textWidth, float pillHeight, float padding, bool fitsPill, float currentWidth)
        {
            var usedGap = iconWidth > 0f && textWidth > 0f ? gap : 0f;
            var groupWidth = iconWidth + usedGap + textWidth;
            var left = -groupWidth / 2f;
            var pillWidth = fitsPill ? Math.Max(pillHeight, groupWidth + 2f * padding) : currentWidth;
            return new PillGroupLayout(left, left + iconWidth + usedGap, groupWidth, pillWidth);
        }

        private void OnEnable()
        {
            isLaidOut = false;
        }

        private void LateUpdate()
        {
            if (label == null)
            {
                return;
            }

            var isIconShown = icon != null && icon.gameObject.activeSelf;
            if (!isLaidOut || isIconShown != laidOutIconShown || !string.Equals(label.text, laidOutText, StringComparison.Ordinal))
            {
                Fit();
            }
        }

        /// <summary>The digit the label's font draws widest, measured once.</summary>
        private char WidestDigit()
        {
            if (widestDigit != default)
            {
                return widestDigit;
            }

            var widest = Digits[0];
            var widestWidth = float.MinValue;
            foreach (var digit in Digits)
            {
                var width = label.GetPreferredValues(digit.ToString()).x;
                if (width > widestWidth)
                {
                    widest = digit;
                    widestWidth = width;
                }
            }

            widestDigit = widest;
            return widest;
        }
    }

    /// <summary>Where <see cref="PillGroup.Layout"/> puts a group's parts, from the pill's centre, in canvas units.</summary>
    public readonly struct PillGroupLayout
    {
        /// <summary>Builds a layout.</summary>
        public PillGroupLayout(float iconLeft, float textLeft, float groupWidth, float pillWidth)
        {
            IconLeft = iconLeft;
            TextLeft = textLeft;
            GroupWidth = groupWidth;
            PillWidth = pillWidth;
        }

        /// <summary>The icon's left edge.</summary>
        public float IconLeft { get; }

        /// <summary>The label's left edge.</summary>
        public float TextLeft { get; }

        /// <summary>The icon, the gap and the label together.</summary>
        public float GroupWidth { get; }

        /// <summary>The pill's width.</summary>
        public float PillWidth { get; }
    }
}
