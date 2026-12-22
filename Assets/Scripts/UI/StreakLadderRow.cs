using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// One row of the Win Streak overlay's ladder (Module 37): a reward's
    /// wins, its joker's icon, name and count, and its state, on a flat
    /// rounded row; the next reward's row is drawn in the tag's gold
    /// (Module 50). The overlay creates one per reward in the table.
    /// </summary>
    public sealed class StreakLadderRow : MonoBehaviour
    {
        [Tooltip("The flat rounded row behind the texts.")]
        [SerializeField] private Image background;

        [Tooltip("The row's colour. Written by the UI builder.")]
        [SerializeField] private Color rowColor = Color.white;

        [Tooltip("The next reward's row colour: the tag's gold, translucent. Written by the UI builder.")]
        [SerializeField] private Color nextRowColor = Color.white;

        [Tooltip("'3 wins'.")]
        [SerializeField] private TMP_Text winsLabel;

        [SerializeField] private Image icon;

        [Tooltip("'Clock x1'.")]
        [SerializeField] private TMP_Text rewardLabel;

        [Tooltip("Collected, Next, or empty.")]
        [SerializeField] private TMP_Text stateLabel;

        /// <summary>
        /// Shows <paramref name="iconSprite"/> and the three texts, on the
        /// next reward's colour when <paramref name="isNext"/> and on the
        /// row's own otherwise.
        /// </summary>
        public void Show(Sprite iconSprite, string wins, string reward, string state, bool isNext)
        {
            icon.sprite = iconSprite;
            winsLabel.text = wins;
            rewardLabel.text = reward;
            stateLabel.text = state;
            background.color = isNext ? nextRowColor : rowColor;
        }

        /// <summary>Adds each unassigned part to <paramref name="missing"/>.</summary>
        public void AddMissing(List<string> missing)
        {
            UiParts.AddIfMissing(missing, background, nameof(StreakLadderRow), nameof(background));
            UiParts.AddIfMissing(missing, winsLabel, nameof(StreakLadderRow), nameof(winsLabel));
            UiParts.AddIfMissing(missing, icon, nameof(StreakLadderRow), nameof(icon));
            UiParts.AddIfMissing(missing, rewardLabel, nameof(StreakLadderRow), nameof(rewardLabel));
            UiParts.AddIfMissing(missing, stateLabel, nameof(StreakLadderRow), nameof(stateLabel));
        }
    }
}
