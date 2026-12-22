using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// The message prompt (Module 36): a title, a text and an OK button,
    /// which closes it, as Back does. Used for a purchase that failed, a short
    /// message, and for the privacy text (Module 49), a long one.
    /// </summary>
    /// <remarks>
    /// <b>Size.</b> The text stands in a slot of the popup's panel, which the
    /// popup's layout follows (Module 50). A short message takes the short
    /// height the UI builder wrote, and shrinks within the font sizes the
    /// builder set when it would not fit. A long one is shown at its largest
    /// size, and its slot is as tall as the text, up to the long height the
    /// builder wrote; past that the text scrolls in the slot. It is measured
    /// at the width the builder wrote, never at the slot's: the prompt is
    /// filled while it is still hidden, before any layout has run.
    /// </remarks>
    public sealed class MessageOverlay : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text textLabel;

        [Tooltip("The one button: closes the prompt.")]
        [SerializeField] private Button okButton;

        [Tooltip("The text's slot in the panel: its preferred height is the slot's height.")]
        [SerializeField] private LayoutElement textSlot;

        [Tooltip("The scroll view in the slot, which the long text scrolls in.")]
        [SerializeField] private ScrollRect scroll;

        [Tooltip("The slot's height for a short message, in canvas units; written by the UI builder.")]
        [SerializeField] private float shortTextHeight;

        [Tooltip("The slot's tallest height for a long message such as the privacy text, in canvas units; written by the UI builder. A longer text scrolls.")]
        [SerializeField] private float longTextHeight;

        [Tooltip("The text's width in its slot, in canvas units; written by the UI builder. A long text is measured at this width: the slot's own width comes from the panel's layout, which a prefab does not save, so it reads 0 until the popup has been laid out once.")]
        [SerializeField] private float textWidth;

        /// <summary>Raised when OK is pressed.</summary>
        public event Action CloseRequested;

        /// <summary>Shows <paramref name="title"/> and <paramref name="text"/>, a short message, in the short slot.</summary>
        public void Show(string title, string text)
        {
            titleLabel.text = title;
            textLabel.text = text;
            textLabel.enableAutoSizing = true;
            SetTextHeight(shortTextHeight, shortTextHeight);
        }

        /// <summary>Shows <paramref name="title"/> and <paramref name="text"/>, a long message, as tall as it is up to the long height.</summary>
        public void ShowLong(string title, string text)
        {
            titleLabel.text = title;
            textLabel.text = text;
            textLabel.enableAutoSizing = false;
            textLabel.fontSize = textLabel.fontSizeMax;
            var height = Mathf.Ceil(textLabel.GetPreferredValues(text, textWidth, 0f).y);
            SetTextHeight(Mathf.Min(height, longTextHeight), height);
        }

        /// <summary>Adds each unassigned part, and each height the builder has not written, to <paramref name="missing"/>.</summary>
        public void AddMissing(List<string> missing)
        {
            UiParts.AddIfMissing(missing, titleLabel, nameof(MessageOverlay), nameof(titleLabel));
            UiParts.AddIfMissing(missing, textLabel, nameof(MessageOverlay), nameof(textLabel));
            UiParts.AddIfMissing(missing, okButton, nameof(MessageOverlay), nameof(okButton));
            UiParts.AddIfMissing(missing, textSlot, nameof(MessageOverlay), nameof(textSlot));
            UiParts.AddIfMissing(missing, scroll, nameof(MessageOverlay), nameof(scroll));

            // A measure the builder has not written yet: a prefab built before
            // it existed would otherwise open with no room for the text, or
            // measure a long one at no width.
            if (!(shortTextHeight > 0f && longTextHeight > 0f && textWidth > 0f))
            {
                missing.Add($"{nameof(MessageOverlay)}.{nameof(shortTextHeight)}, {nameof(longTextHeight)} and {nameof(textWidth)}");
            }
        }

        // The slot at slotHeight, the text's own rect at textHeight inside
        // the scroll view, and the scroll back at the top.
        private void SetTextHeight(float slotHeight, float textHeight)
        {
            textSlot.preferredHeight = slotHeight;
            var textRect = textLabel.rectTransform;
            textRect.sizeDelta = new Vector2(textRect.sizeDelta.x, textHeight);
            scroll.verticalNormalizedPosition = 1f;
        }

        private void OnEnable()
        {
            UiParts.Listen(okButton, OnOkClicked);
        }

        private void OnDisable()
        {
            UiParts.Unlisten(okButton, OnOkClicked);
        }

        private void OnOkClicked() => CloseRequested?.Invoke();
    }
}
