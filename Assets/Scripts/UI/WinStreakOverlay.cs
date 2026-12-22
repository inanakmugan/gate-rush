using System;
using System.Collections.Generic;
using GateRush.Meta;
using GateRush.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// The Win Streak overlay (Module 37, D61), opened by the streak bar: the
    /// current and best streaks, the ladder with one row per reward of the
    /// table and its state, the rule in one line, and the red close button.
    /// </summary>
    /// <remarks>
    /// The rows are created from <c>rowPrefab</c> under <c>rows</c> the first
    /// time the table is shown, and again only when its length changes; every
    /// later show updates them in place. Nothing in the prefab fixes how many
    /// there are. The ladder's slot is as tall as its rows, so the popup's
    /// panel follows them (Module 50), up to <c>maxLadderHeight</c>; a longer
    /// ladder scrolls inside it.
    /// </remarks>
    public sealed class WinStreakOverlay : MonoBehaviour
    {
        [Tooltip("The red close button in the panel's corner.")]
        [SerializeField] private Button closeButton;

        [Tooltip("'Streak 4'.")]
        [SerializeField] private TMP_Text streakLabel;

        [Tooltip("'Best 7'.")]
        [SerializeField] private TMP_Text bestLabel;

        [Tooltip("The scroll view's content, with the column the ladder rows are created under.")]
        [SerializeField] private RectTransform rows;

        [Tooltip("The Streak Ladder Row prefab asset.")]
        [SerializeField] private StreakLadderRow rowPrefab;

        [Tooltip("The rule at the bottom.")]
        [SerializeField] private TMP_Text ruleLabel;

        [Tooltip("The ladder's slot in the panel: its preferred height is the ladder's, up to Max Ladder Height.")]
        [SerializeField] private LayoutElement ladderSlot;

        [Tooltip("The ladder's tallest height, in canvas units, so the panel stays within its tallest; a longer ladder scrolls. Written by the UI builder.")]
        [SerializeField] private float maxLadderHeight;

        private readonly List<StreakLadderRow> shownRows = new List<StreakLadderRow>();

        /// <summary>Raised when the close button is pressed.</summary>
        public event Action CloseRequested;

        /// <summary>Shows the streaks and the ladder of <paramref name="state"/>, the rows' icons from <paramref name="icons"/>.</summary>
        public void Show(FrontEndState state, UiConfig config, JokerIcons icons)
        {
            var rewards = state.StreakRewards ?? Array.Empty<StreakReward>();
            var progress = StreakProgress.Of(state.Streak, rewards);
            streakLabel.text = StreakTexts.CurrentStreak(state.Streak, config);
            bestLabel.text = StreakTexts.BestStreak(state.BestStreak, config);
            ruleLabel.text = config.StreakRuleText;

            if (shownRows.Count != rewards.Count)
            {
                UiParts.Respawn(shownRows, rewards.Count, rowPrefab, rows, config);
                var rowHeight = rowPrefab.GetComponent<LayoutElement>().preferredHeight;
                var spacing = rows.GetComponent<VerticalLayoutGroup>().spacing;
                ladderSlot.preferredHeight = LadderHeight(rewards.Count, rowHeight, spacing, maxLadderHeight);
            }

            for (var i = 0; i < shownRows.Count; i++)
            {
                var reward = rewards[i];
                shownRows[i].Show(
                    icons.IconOf(reward.Joker),
                    StreakTexts.LadderWins(reward.Wins, config),
                    StreakTexts.LadderReward(reward, config),
                    StreakTexts.LadderState(progress.States[i], config),
                    progress.States[i] == StreakRewardState.Next);
            }
        }

        /// <summary>
        /// The ladder's height: <paramref name="count"/> rows of
        /// <paramref name="rowHeight"/>, <paramref name="spacing"/> apart, at
        /// most <paramref name="max"/>; nothing with no rows.
        /// </summary>
        public static float LadderHeight(int count, float rowHeight, float spacing, float max)
        {
            if (count <= 0)
            {
                return 0f;
            }

            return Mathf.Min(count * rowHeight + (count - 1) * spacing, max);
        }

        /// <summary>Adds each unassigned part, the row prefab's own included, to <paramref name="missing"/>.</summary>
        public void AddMissing(List<string> missing)
        {
            UiParts.AddIfMissing(missing, closeButton, nameof(WinStreakOverlay), nameof(closeButton));
            UiParts.AddIfMissing(missing, streakLabel, nameof(WinStreakOverlay), nameof(streakLabel));
            UiParts.AddIfMissing(missing, bestLabel, nameof(WinStreakOverlay), nameof(bestLabel));
            UiParts.AddIfMissing(missing, rows, nameof(WinStreakOverlay), nameof(rows));
            UiParts.AddIfMissing(missing, rowPrefab, nameof(WinStreakOverlay), nameof(rowPrefab));
            UiParts.AddIfMissing(missing, ruleLabel, nameof(WinStreakOverlay), nameof(ruleLabel));
            UiParts.AddIfMissing(missing, ladderSlot, nameof(WinStreakOverlay), nameof(ladderSlot));
            if (!(maxLadderHeight > 0f))
            {
                missing.Add($"{nameof(WinStreakOverlay)}.{nameof(maxLadderHeight)}");
            }

            if (rowPrefab != null)
            {
                if (rowPrefab.GetComponent<LayoutElement>() == null)
                {
                    missing.Add($"{nameof(WinStreakOverlay)}.{nameof(rowPrefab)}'s LayoutElement");
                }

                if (rows != null && rows.GetComponent<VerticalLayoutGroup>() == null)
                {
                    missing.Add($"{nameof(WinStreakOverlay)}.{nameof(rows)}'s VerticalLayoutGroup");
                }

                rowPrefab.AddMissing(missing);
                UiParts.AddMissingTints(missing, rowPrefab);
            }
        }

        private void OnEnable()
        {
            UiParts.Listen(closeButton, OnCloseClicked);
        }

        private void OnDisable()
        {
            UiParts.Unlisten(closeButton, OnCloseClicked);
        }

        private void OnDestroy()
        {
            UiParts.DestroyAll(shownRows);
        }

        private void OnCloseClicked() => CloseRequested?.Invoke();
    }
}
