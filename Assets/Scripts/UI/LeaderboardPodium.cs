using System;
using System.Collections.Generic;
using GateRush.Platform;
using GateRush.Runtime;
using UnityEngine;

namespace GateRush.UI
{
    /// <summary>
    /// The Ranks page's podium (Module 50): the first three entries on three
    /// columns, the first in the middle and highest, the second on the left,
    /// the third on the right. A table of fewer than three hides the places
    /// it has no entry for. The player, when among the three, is shown here
    /// with the name in gold, and also in the page's fixed row.
    /// </summary>
    public sealed class LeaderboardPodium : MonoBehaviour
    {
        /// <summary>How many places the podium has: the first three ranks.</summary>
        public const int PlaceCount = 3;

        [Tooltip("The middle, highest column: the first entry.")]
        [SerializeField] private LeaderboardPlace firstPlace;

        [Tooltip("The left column: the second entry.")]
        [SerializeField] private LeaderboardPlace secondPlace;

        [Tooltip("The right column: the third entry.")]
        [SerializeField] private LeaderboardPlace thirdPlace;

        /// <summary>
        /// Shows the first <see cref="PlaceCount"/> of <paramref name="entries"/>,
        /// avatars from <paramref name="catalog"/>, the player's entry under
        /// <paramref name="playerName"/>; hides each place past the table's end.
        /// </summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public void Show(IReadOnlyList<LeaderboardEntry> entries, string playerName, AvatarCatalog catalog, UiConfig config)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            ShowPlace(firstPlace, 0, entries, playerName, catalog, config);
            ShowPlace(secondPlace, 1, entries, playerName, catalog, config);
            ShowPlace(thirdPlace, 2, entries, playerName, catalog, config);
        }

        /// <summary>Adds each unassigned part, the places' own included, to <paramref name="missing"/>.</summary>
        public void AddMissing(List<string> missing)
        {
            AddPlaceMissing(missing, firstPlace, nameof(firstPlace));
            AddPlaceMissing(missing, secondPlace, nameof(secondPlace));
            AddPlaceMissing(missing, thirdPlace, nameof(thirdPlace));
        }

        private static void ShowPlace(
            LeaderboardPlace place, int index, IReadOnlyList<LeaderboardEntry> entries, string playerName, AvatarCatalog catalog, UiConfig config)
        {
            var hasEntry = index < entries.Count;
            place.gameObject.SetActive(hasEntry);
            if (!hasEntry)
            {
                return;
            }

            var entry = entries[index];
            place.Show(entry, entry.IsPlayer ? playerName : entry.Name, catalog.IconOf(entry.AvatarId), config);
        }

        private static void AddPlaceMissing(List<string> missing, LeaderboardPlace place, string field)
        {
            UiParts.AddIfMissing(missing, place, nameof(LeaderboardPodium), field);
            if (place != null)
            {
                place.AddMissing(missing);
            }
        }
    }
}
