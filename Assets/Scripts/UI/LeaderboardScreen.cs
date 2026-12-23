using System;
using System.Collections.Generic;
using GateRush.Platform;
using GateRush.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// The Ranks tab's page (Modules 39 and 50, D70, D73): under the title,
    /// the line saying the table is simulated, never hidden while it is; the
    /// podium with the first three; and on the tray a scrolling list of the
    /// ranks from the fourth, without the player, over the player's own row,
    /// fixed at the tray's foot. "Loading…" shows while a fetch is pending,
    /// and a failure line with Retry after one failed. It knows nothing of
    /// where the rows come from beyond <see cref="LeaderboardResult.IsSimulated"/>,
    /// and decides nothing: Retry only asks.
    /// </summary>
    /// <remarks>
    /// <para>The list leaves the player out wherever they rank, so a gap in
    /// the ranks is right; the fixed row is the only place below the podium
    /// that shows them. A table without the player hides the fixed row, and
    /// the list runs to the tray's foot. The list opens at its top.</para>
    /// <para>The rows are created from <c>rowPrefab</c> under <c>rows</c> the
    /// first time a table is shown, and again only when the number of rows
    /// changes; every later show updates them in place.</para>
    /// <para>The note follows the last result shown: Loading and a failure
    /// leave it as it was.</para>
    /// </remarks>
    public sealed class LeaderboardScreen : MonoBehaviour
    {
        [Tooltip("The list's Scroll Rect; its own rect's foot is moved to make room for the fixed row.")]
        [SerializeField] private ScrollRect scrollRect;

        [Tooltip("The line saying the table is demo players; shown while the result is simulated (D73).")]
        [SerializeField] private TMP_Text noteLabel;

        [Tooltip("'Loading…' or the failure line; hidden while a table shows.")]
        [SerializeField] private TMP_Text statusLabel;

        [Tooltip("Shown only after a failed fetch.")]
        [SerializeField] private Button retryButton;

        [SerializeField] private TMP_Text retryLabel;

        [Tooltip("The scroll view's content, with the column the rows are created under.")]
        [SerializeField] private RectTransform rows;

        [Tooltip("The Leaderboard Row prefab asset.")]
        [SerializeField] private LeaderboardRow rowPrefab;

        [Tooltip("The first three, above the tray.")]
        [SerializeField] private LeaderboardPodium podium;

        [Tooltip("The player's own row, fixed at the tray's foot, outside the list.")]
        [SerializeField] private LeaderboardRow playerRow;

        [Tooltip("The list's foot above the tray's bottom while the fixed row shows, in canvas units; written by the UI builder.")]
        [SerializeField] private float listFootWithPlayer;

        [Tooltip("The list's foot above the tray's bottom when the table has no player, in canvas units; written by the UI builder.")]
        [SerializeField] private float listFootAlone;

        private readonly List<LeaderboardRow> shownRows = new List<LeaderboardRow>();
        private readonly List<LeaderboardEntry> listed = new List<LeaderboardEntry>();

        /// <summary>Raised when Retry is pressed.</summary>
        public event Action RetryRequested;

        /// <summary>Shows "Loading…" alone, with the podium, the list and Retry hidden.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="config"/> is null.</exception>
        public void ShowLoading(UiConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            ShowStatus(config.LeaderboardLoadingText, false, config);
        }

        /// <summary>
        /// Shows <paramref name="result"/>: a loaded table as the podium, the
        /// list from the fourth without the player, and the player's fixed
        /// row, avatars from <paramref name="catalog"/>, the player named
        /// "You" while <paramref name="isDefaultName"/>; a failed one as the
        /// failure line and Retry. Rows created now wear
        /// <paramref name="theme"/>, the screen's. The note shows exactly
        /// while the result is simulated.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="result"/>, <paramref name="config"/> or <paramref name="catalog"/> is null.</exception>
        public void Show(LeaderboardResult result, UiConfig config, AvatarCatalog catalog, bool isDefaultName, Theme theme)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            noteLabel.text = config.LeaderboardSimulatedNote;
            noteLabel.gameObject.SetActive(result.IsSimulated);
            if (!result.IsLoaded)
            {
                ShowStatus(config.LeaderboardFailedText, true, config);
                return;
            }

            statusLabel.gameObject.SetActive(false);
            retryButton.gameObject.SetActive(false);
            scrollRect.gameObject.SetActive(true);
            podium.gameObject.SetActive(true);

            var entries = result.Entries;
            var player = ListWithoutPlayer(entries, listed);
            var playerName = player.HasValue ? LeaderboardTexts.PlayerName(player.Value.Name, isDefaultName, config) : null;
            podium.Show(entries, playerName, catalog, config);

            if (shownRows.Count != listed.Count)
            {
                UiParts.Respawn(shownRows, listed.Count, rowPrefab, rows, config, theme);
            }

            for (var i = 0; i < shownRows.Count; i++)
            {
                var entry = listed[i];
                shownRows[i].Show(entry, entry.Name, catalog.IconOf(entry.AvatarId), config);
            }

            playerRow.gameObject.SetActive(player.HasValue);
            if (player.HasValue)
            {
                playerRow.Show(player.Value, playerName, catalog.IconOf(player.Value.AvatarId), config);
            }

            var scroll = (RectTransform)scrollRect.transform;
            scroll.offsetMin = new Vector2(scroll.offsetMin.x, player.HasValue ? listFootWithPlayer : listFootAlone);
            ScrollToTop();
        }

        /// <summary>
        /// Fills <paramref name="list"/> with the entries of
        /// <paramref name="entries"/> the list shows — every one past the
        /// podium's places but the player's — and returns the player's entry,
        /// wherever it ranks; null for a table without the player.
        /// </summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static LeaderboardEntry? ListWithoutPlayer(IReadOnlyList<LeaderboardEntry> entries, List<LeaderboardEntry> list)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            list.Clear();
            LeaderboardEntry? player = null;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry.IsPlayer)
                {
                    player = entry;
                }
                else if (i >= LeaderboardPodium.PlaceCount)
                {
                    list.Add(entry);
                }
            }

            return player;
        }

        /// <summary>Adds each unassigned part, the row prefab's, the podium's and the fixed row's own included, to <paramref name="missing"/>.</summary>
        public void AddMissing(List<string> missing)
        {
            UiParts.AddIfMissing(missing, scrollRect, nameof(LeaderboardScreen), nameof(scrollRect));
            UiParts.AddIfMissing(missing, noteLabel, nameof(LeaderboardScreen), nameof(noteLabel));
            UiParts.AddIfMissing(missing, statusLabel, nameof(LeaderboardScreen), nameof(statusLabel));
            UiParts.AddIfMissing(missing, retryButton, nameof(LeaderboardScreen), nameof(retryButton));
            UiParts.AddIfMissing(missing, retryLabel, nameof(LeaderboardScreen), nameof(retryLabel));
            UiParts.AddIfMissing(missing, rows, nameof(LeaderboardScreen), nameof(rows));
            UiParts.AddIfMissing(missing, rowPrefab, nameof(LeaderboardScreen), nameof(rowPrefab));
            UiParts.AddIfMissing(missing, podium, nameof(LeaderboardScreen), nameof(podium));
            UiParts.AddIfMissing(missing, playerRow, nameof(LeaderboardScreen), nameof(playerRow));

            if (scrollRect != null && scrollRect.content == null)
            {
                missing.Add($"{nameof(LeaderboardScreen)}.{nameof(scrollRect)}.content");
            }

            if (scrollRect != null && scrollRect.viewport == null)
            {
                missing.Add($"{nameof(LeaderboardScreen)}.{nameof(scrollRect)}.viewport");
            }

            if (rowPrefab != null)
            {
                rowPrefab.AddMissing(missing);
                UiParts.AddMissingTints(missing, rowPrefab);
            }

            if (podium != null)
            {
                podium.AddMissing(missing);
            }

            if (playerRow != null)
            {
                playerRow.AddMissing(missing);
            }
        }

        /// <summary><paramref name="text"/> alone in place of the podium and the list, with Retry when <paramref name="hasRetry"/>.</summary>
        private void ShowStatus(string text, bool hasRetry, UiConfig config)
        {
            scrollRect.gameObject.SetActive(false);
            podium.gameObject.SetActive(false);
            playerRow.gameObject.SetActive(false);
            statusLabel.text = text;
            statusLabel.gameObject.SetActive(true);
            retryLabel.text = config.LeaderboardRetryLabel;
            retryButton.gameObject.SetActive(hasRetry);
        }

        /// <summary>Opens the list at its top.</summary>
        private void ScrollToTop()
        {
            scrollRect.StopMovement();

            // The content is anchored and pivoted at the viewport's top, so
            // zero is its top.
            var content = scrollRect.content;
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, 0f);
        }

        private void OnEnable()
        {
            UiParts.Listen(retryButton, OnRetryClicked);
        }

        private void OnDisable()
        {
            UiParts.Unlisten(retryButton, OnRetryClicked);
        }

        private void OnDestroy()
        {
            UiParts.DestroyAll(shownRows);
        }

        private void OnRetryClicked() => RetryRequested?.Invoke();
    }
}
