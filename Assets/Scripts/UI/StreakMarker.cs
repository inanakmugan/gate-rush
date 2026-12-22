using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// One reward's marker on Home's streak bar (Modules 37 and 50): the
    /// joker's icon on a disc whose look follows the reward's state, and the
    /// reward's wins under it. Collected: a green disc with a tick badge at
    /// its top right. Next: a gold disc in a white ring. Ahead: a deep disc.
    /// <see cref="StreakBar"/> creates one per reward and places it.
    /// </summary>
    public sealed class StreakMarker : MonoBehaviour
    {
        [SerializeField] private Image icon;

        [Tooltip("The reward's wins, under the disc.")]
        [SerializeField] private TMP_Text winsLabel;

        [Tooltip("Shown when the reward was reached in the current streak: the green disc and the tick badge.")]
        [SerializeField] private GameObject collectedLook;

        [Tooltip("Shown on the next reward: the white ring and the gold disc.")]
        [SerializeField] private GameObject nextLook;

        [Tooltip("Shown on a reward further ahead: the deep disc.")]
        [SerializeField] private GameObject aheadLook;

        /// <summary>Shows <paramref name="iconSprite"/> and <paramref name="winsText"/> in the look of <paramref name="state"/>.</summary>
        public void Show(Sprite iconSprite, string winsText, StreakRewardState state)
        {
            icon.sprite = iconSprite;
            winsLabel.text = winsText;
            collectedLook.SetActive(state == StreakRewardState.Collected);
            nextLook.SetActive(state == StreakRewardState.Next);
            aheadLook.SetActive(state == StreakRewardState.Ahead);
        }

        /// <summary>Adds each unassigned part to <paramref name="missing"/>.</summary>
        public void AddMissing(List<string> missing)
        {
            UiParts.AddIfMissing(missing, icon, nameof(StreakMarker), nameof(icon));
            UiParts.AddIfMissing(missing, winsLabel, nameof(StreakMarker), nameof(winsLabel));
            UiParts.AddIfMissing(missing, collectedLook, nameof(StreakMarker), nameof(collectedLook));
            UiParts.AddIfMissing(missing, nextLook, nameof(StreakMarker), nameof(nextLook));
            UiParts.AddIfMissing(missing, aheadLook, nameof(StreakMarker), nameof(aheadLook));
        }
    }
}
