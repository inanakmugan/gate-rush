using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// One card of the Store bought for gold (Modules 36 and 43, D62, D76;
    /// Module 50): a joker, or the lives refill. Its picture and name are
    /// fixed on the prefab; the rest is shown from what the Store gives it,
    /// in one of three looks. Buyable: the green button with the coin and the
    /// price, centred together, and for a joker the count held in a badge at
    /// the picture's top right. Locked (a joker the campaign has not reached):
    /// the padlock at the picture's top right, the picture dimmed, and a deep
    /// pill saying the level it unlocks at in place of the button. A status
    /// (the lives full): the deep pill alone. Only the button raises
    /// <see cref="Pressed"/>; what is bought is the Store's business.
    /// </summary>
    public sealed class StoreItemCard : MonoBehaviour
    {
        // The icon's opacity on a card that is not locked: not a tunable.
        private const float OpaqueAlpha = 1f;

        [Tooltip("The card's picture: drawn at the UI Config's Locked Icon Alpha while locked, opaque otherwise.")]
        [SerializeField] private Image icon;

        [Tooltip("The padlock at the picture's top right, shown while the joker is locked (D76). The lives card has one too, never shown.")]
        [SerializeField] private GameObject lockIcon;

        [Tooltip("The badge at the picture's top right with the count held; shown on a buyable joker.")]
        [SerializeField] private GameObject countBadge;

        [Tooltip("The badge's count.")]
        [SerializeField] private TMP_Text countLabel;

        [Tooltip("The green buy button, with the coin and the price centred together on its face.")]
        [SerializeField] private Button buyButton;

        [Tooltip("The buy button's price.")]
        [SerializeField] private TMP_Text priceLabel;

        [Tooltip("The deep pill shown in place of the button: the level a locked joker unlocks at, or the lives' status.")]
        [SerializeField] private GameObject statusPill;

        [Tooltip("The deep pill's text.")]
        [SerializeField] private TMP_Text statusLabel;

        /// <summary>Raised when the buy button is pressed.</summary>
        public event Action Pressed;

        /// <summary>
        /// Shows a buyable card: <paramref name="priceText"/> beside the coin
        /// on the button, and <paramref name="countText"/> in the badge, or no
        /// badge when it is null or empty. The picture is opaque, the lock and
        /// the pill hidden.
        /// </summary>
        public void Show(string countText, string priceText, UiConfig config)
        {
            var hasCount = !string.IsNullOrEmpty(countText);
            SetLook(false, hasCount ? countText : null, priceText, null, config);
        }

        /// <summary>
        /// Shows a locked joker's card (D76): the padlock, the picture dimmed,
        /// and <paramref name="unlocksAtText"/> on the pill; no button and no
        /// count, so the count held is never shown.
        /// </summary>
        public void ShowLocked(string unlocksAtText, UiConfig config)
        {
            SetLook(true, null, null, unlocksAtText, config);
        }

        /// <summary>Shows <paramref name="statusText"/> on the pill in place of the button: the lives card while the lives are full.</summary>
        public void ShowStatus(string statusText, UiConfig config)
        {
            SetLook(false, null, null, statusText, config);
        }

        /// <summary>Adds each unassigned part to <paramref name="missing"/>, named after this card.</summary>
        public void AddMissing(List<string> missing)
        {
            var owner = $"{nameof(StoreItemCard)} '{name}'";
            UiParts.AddIfMissing(missing, icon, owner, nameof(icon));
            UiParts.AddIfMissing(missing, lockIcon, owner, nameof(lockIcon));
            UiParts.AddIfMissing(missing, countBadge, owner, nameof(countBadge));
            UiParts.AddIfMissing(missing, countLabel, owner, nameof(countLabel));
            UiParts.AddIfMissing(missing, buyButton, owner, nameof(buyButton));
            UiParts.AddIfMissing(missing, priceLabel, owner, nameof(priceLabel));
            UiParts.AddIfMissing(missing, statusPill, owner, nameof(statusPill));
            UiParts.AddIfMissing(missing, statusLabel, owner, nameof(statusLabel));
        }

        /// <summary>
        /// The one place a look is set: the lock and the dimmed picture when
        /// <paramref name="isLocked"/>; the badge with <paramref name="countText"/>
        /// unless it is null; the button with <paramref name="priceText"/>
        /// unless it is null, otherwise the pill with <paramref name="pillText"/>.
        /// </summary>
        private void SetLook(bool isLocked, string countText, string priceText, string pillText, UiConfig config)
        {
            lockIcon.SetActive(isLocked);
            var color = icon.color;
            color.a = isLocked ? config.LockedIconAlpha : OpaqueAlpha;
            icon.color = color;

            countBadge.SetActive(countText != null);
            countLabel.text = countText ?? string.Empty;

            var hasButton = priceText != null;
            buyButton.gameObject.SetActive(hasButton);
            priceLabel.text = priceText ?? string.Empty;
            statusPill.SetActive(!hasButton);
            statusLabel.text = hasButton ? string.Empty : pillText ?? string.Empty;
        }

        private void OnEnable()
        {
            UiParts.Listen(buyButton, OnBuyClicked);
        }

        private void OnDisable()
        {
            UiParts.Unlisten(buyButton, OnBuyClicked);
        }

        private void OnBuyClicked() => Pressed?.Invoke();
    }
}
