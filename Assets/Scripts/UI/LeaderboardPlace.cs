using System.Collections.Generic;
using GateRush.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// One place of the Ranks page's podium (Module 50): the avatar with its
    /// medal on the column, the name and the score beside the coin. The
    /// player's name is drawn in <see cref="UiConfig.LeaderboardHighlightColor"/>,
    /// every other in the colour the prefab gives it. <see cref="LeaderboardPodium"/>
    /// shows it; it raises nothing.
    /// </summary>
    public sealed class LeaderboardPlace : MonoBehaviour
    {
        [SerializeField] private Image avatar;

        [Tooltip("The name; shrinks to fit, then ends in an ellipsis.")]
        [SerializeField] private TMP_Text nameLabel;

        [Tooltip("The lifetime gold, as '1,250'.")]
        [SerializeField] private TMP_Text scoreLabel;

        private Color restNameColor;
        private bool hasRestNameColor;

        /// <summary>
        /// Shows <paramref name="entry"/> under <paramref name="shownName"/>
        /// with <paramref name="avatarSprite"/>; the name in the highlight
        /// colour when the entry is the player's.
        /// </summary>
        public void Show(LeaderboardEntry entry, string shownName, Sprite avatarSprite, UiConfig config)
        {
            if (!hasRestNameColor)
            {
                restNameColor = nameLabel.color;
                hasRestNameColor = true;
            }

            avatar.sprite = avatarSprite;
            nameLabel.text = shownName ?? string.Empty;
            nameLabel.color = entry.IsPlayer ? config.LeaderboardHighlightColor : restNameColor;
            scoreLabel.text = LeaderboardTexts.Score(entry.Score, config);
        }

        /// <summary>Adds each unassigned part to <paramref name="missing"/>, named after this place.</summary>
        public void AddMissing(List<string> missing)
        {
            var owner = $"{nameof(LeaderboardPlace)} '{name}'";
            UiParts.AddIfMissing(missing, avatar, owner, nameof(avatar));
            UiParts.AddIfMissing(missing, nameLabel, owner, nameof(nameLabel));
            UiParts.AddIfMissing(missing, scoreLabel, owner, nameof(scoreLabel));
        }
    }
}
