using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// One prize of the Streak Reward overlay (Module 37): a joker's icon,
    /// its name, "+1 Rocket", and for a joker still locked a smaller, lighter
    /// line under the name with the level it opens at (Module 50). The
    /// overlay creates one per joker kind given.
    /// </summary>
    public sealed class StreakPrize : MonoBehaviour
    {
        [SerializeField] private Image icon;

        [Tooltip("'+1 Rocket'.")]
        [SerializeField] private TMP_Text label;

        [Tooltip("'Opens at Level 5', under the name; shown only for a joker still locked.")]
        [SerializeField] private TMP_Text unlockLabel;

        /// <summary>
        /// Shows <paramref name="iconSprite"/> and <paramref name="prizeName"/>,
        /// with <paramref name="unlock"/> under it; with no unlock line
        /// (null or empty) the line is hidden.
        /// </summary>
        public void Show(Sprite iconSprite, string prizeName, string unlock)
        {
            icon.sprite = iconSprite;
            label.text = prizeName;
            var hasUnlock = !string.IsNullOrEmpty(unlock);
            unlockLabel.gameObject.SetActive(hasUnlock);
            unlockLabel.text = hasUnlock ? unlock : string.Empty;
        }

        /// <summary>Adds each unassigned part to <paramref name="missing"/>.</summary>
        public void AddMissing(List<string> missing)
        {
            UiParts.AddIfMissing(missing, icon, nameof(StreakPrize), nameof(icon));
            UiParts.AddIfMissing(missing, label, nameof(StreakPrize), nameof(label));
            UiParts.AddIfMissing(missing, unlockLabel, nameof(StreakPrize), nameof(unlockLabel));
        }
    }
}
