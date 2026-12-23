using System;
using System.Collections.Generic;
using GateRush.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// One gold pack on the Store (Module 36, D72; Module 50): a picture of
    /// coins by the pack's place in the list, the amount, a tag where the
    /// pack has one, and a button with the price text of the purchase
    /// service. Created by <see cref="StoreScreen"/> and the level's gold
    /// packs from the Gold Pack Card prefab, one per offer. A press raises
    /// <see cref="BuyRequested"/> with the pack's product id.
    /// </summary>
    public sealed class GoldPackCard : MonoBehaviour
    {
        [Tooltip("The pictures by the pack's place in the list, from the first: one coin, a pile, three piles. A place past the last shows the last.")]
        [SerializeField] private GameObject[] pictures;

        [Tooltip("The gold, as '1,500'.")]
        [SerializeField] private TMP_Text amountLabel;

        [Tooltip("The ribbon; hidden for a pack without one.")]
        [SerializeField] private GameObject ribbon;

        [SerializeField] private TMP_Text ribbonLabel;

        [SerializeField] private Button buyButton;

        [Tooltip("The buy button's label: the price as the purchase service shows it.")]
        [SerializeField] private TMP_Text priceLabel;

        private string productId;

        /// <summary>Raised when the price button is pressed, with the product id last shown.</summary>
        public event Action<string> BuyRequested;

        /// <summary>The product id last shown; null before the first <see cref="Show"/>.</summary>
        public string ProductId => productId;

        /// <summary>
        /// Shows <paramref name="offer"/>, the picture of its
        /// <paramref name="place"/> in the list, counted from 0, and
        /// <paramref name="ribbonText"/> on the tag, or no tag when it is null
        /// or empty.
        /// </summary>
        public void Show(GoldOffer offer, int place, string ribbonText, UiConfig config)
        {
            productId = offer.ProductId;
            var shown = PictureOf(place, pictures.Length);
            for (var i = 0; i < pictures.Length; i++)
            {
                pictures[i].SetActive(i == shown);
            }

            amountLabel.text = StoreTexts.GoldAmount(offer.Gold, config);
            priceLabel.text = offer.PriceText;
            var hasRibbon = !string.IsNullOrEmpty(ribbonText);
            ribbon.SetActive(hasRibbon);
            ribbonLabel.text = hasRibbon ? ribbonText : string.Empty;
        }

        /// <summary>
        /// The index of the picture a pack at <paramref name="place"/>, counted
        /// from 0, shows among <paramref name="pictureCount"/>: its own, or the
        /// last for a place past it.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="place"/> is negative or <paramref name="pictureCount"/> is not positive.</exception>
        public static int PictureOf(int place, int pictureCount)
        {
            if (place < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(place), place, "A place in the list is never negative.");
            }

            if (pictureCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(pictureCount), pictureCount, "A card holds at least one picture.");
            }

            return Math.Min(place, pictureCount - 1);
        }

        /// <summary>Adds each unassigned part to <paramref name="missing"/>.</summary>
        public void AddMissing(List<string> missing)
        {
            if (pictures == null || pictures.Length == 0)
            {
                missing.Add($"{nameof(GoldPackCard)}.{nameof(pictures)}");
            }
            else
            {
                for (var i = 0; i < pictures.Length; i++)
                {
                    UiParts.AddIfMissing(missing, pictures[i], nameof(GoldPackCard), $"{nameof(pictures)}[{i}]");
                }
            }

            UiParts.AddIfMissing(missing, amountLabel, nameof(GoldPackCard), nameof(amountLabel));
            UiParts.AddIfMissing(missing, ribbon, nameof(GoldPackCard), nameof(ribbon));
            UiParts.AddIfMissing(missing, ribbonLabel, nameof(GoldPackCard), nameof(ribbonLabel));
            UiParts.AddIfMissing(missing, buyButton, nameof(GoldPackCard), nameof(buyButton));
            UiParts.AddIfMissing(missing, priceLabel, nameof(GoldPackCard), nameof(priceLabel));
        }

        private void OnEnable()
        {
            UiParts.Listen(buyButton, OnBuyClicked);
        }

        private void OnDisable()
        {
            UiParts.Unlisten(buyButton, OnBuyClicked);
        }

        private void OnBuyClicked()
        {
            // Not shown yet: nothing to buy.
            if (productId != null)
            {
                BuyRequested?.Invoke(productId);
            }
        }
    }
}
