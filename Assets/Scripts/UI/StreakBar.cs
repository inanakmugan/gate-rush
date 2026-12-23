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
    /// The streak panel on Home (Module 37, D61; Module 50): the fire with the
    /// current streak beside it, and a track with a marker per reward and its
    /// wins under it, the last at the markers' end, filled evenly from marker
    /// to marker up to the streak. The whole panel is one button, which opens
    /// the Win Streak overlay. It is nested in the Home Page by the UI
    /// builder, and is shown by <see cref="FrontEnd"/>.
    /// </summary>
    /// <remarks>
    /// The markers are created from <c>markerPrefab</c> under <c>markers</c>
    /// the first time the table is shown, and again only when its length
    /// changes; every later show updates them in place. Their places come
    /// from the markers' length and their number
    /// (<see cref="StreakProgress.Places"/>), so another table still fits
    /// with the markers apart; the fill reaches each at its wins
    /// (<see cref="StreakProgress.FillLength"/>).
    /// </remarks>
    public sealed class StreakBar : MonoBehaviour
    {
        [Tooltip("The panel's button: opens the Win Streak overlay.")]
        [SerializeField] private Button button;

        [Tooltip("The current streak, beside the fire.")]
        [SerializeField] private TMP_Text streakLabel;

        [Tooltip("The fill, a child of the fill area anchored at its left; its right anchor is set to the share of the area it covers.")]
        [SerializeField] private RectTransform fill;

        [Tooltip("Over the track from its start to the last marker's centre; the markers are created under it.")]
        [SerializeField] private RectTransform markers;

        [Tooltip("The Streak Marker prefab asset.")]
        [SerializeField] private StreakMarker markerPrefab;

        [Tooltip("The first marker's centre from the markers' start, while the track has room; written by the UI builder.")]
        [SerializeField] private float firstMarkerPlace;

        [Tooltip("The most room between two markers' centres before the last; written by the UI builder.")]
        [SerializeField] private float markerPitch;

        [Tooltip("The least room between two markers' centres, so their rings never touch; written by the UI builder.")]
        [SerializeField] private float markerClearance;

        private readonly List<StreakMarker> shownMarkers = new List<StreakMarker>();

        /// <summary>Raised when the bar is pressed.</summary>
        public event Action Pressed;

        /// <summary>
        /// Shows the streak and the reward table of <paramref name="state"/>,
        /// the markers' icons from <paramref name="icons"/>; markers created
        /// now wear <paramref name="theme"/>, the screen's.
        /// </summary>
        public void Show(FrontEndState state, UiConfig config, JokerIcons icons, Theme theme)
        {
            var rewards = state.StreakRewards ?? Array.Empty<StreakReward>();
            var progress = StreakProgress.Of(state.Streak, rewards);
            streakLabel.text = StreakTexts.StreakCount(state.Streak, config);

            var length = markers.rect.width;
            var places = StreakProgress.Places(rewards.Count, length, firstMarkerPlace, markerPitch, markerClearance);
            var filled = progress.FillLength(places);
            var share = length > 0f ? filled / length : 0f;
            fill.anchorMax = new Vector2(share, fill.anchorMax.y);
            fill.gameObject.SetActive(filled > 0f);

            if (shownMarkers.Count != rewards.Count)
            {
                UiParts.Respawn(shownMarkers, rewards.Count, markerPrefab, markers, config, theme);
            }

            for (var i = 0; i < shownMarkers.Count; i++)
            {
                var reward = rewards[i];
                var marker = shownMarkers[i];
                marker.Show(icons.IconOf(reward.Joker), StreakTexts.MarkerWins(reward.Wins, config), progress.States[i]);

                // Anchored at the markers' left, so only the horizontal place
                // moves; the prefab's own vertical anchor keeps the marker
                // centred on the track.
                var rect = (RectTransform)marker.transform;
                rect.anchorMin = new Vector2(0f, rect.anchorMin.y);
                rect.anchorMax = new Vector2(0f, rect.anchorMax.y);
                rect.anchoredPosition = new Vector2(places[i], rect.anchoredPosition.y);
            }
        }

        /// <summary>Adds each unassigned part, the marker prefab's own included, to <paramref name="missing"/>.</summary>
        public void AddMissing(List<string> missing)
        {
            UiParts.AddIfMissing(missing, button, nameof(StreakBar), nameof(button));
            UiParts.AddIfMissing(missing, streakLabel, nameof(StreakBar), nameof(streakLabel));
            UiParts.AddIfMissing(missing, fill, nameof(StreakBar), nameof(fill));
            UiParts.AddIfMissing(missing, markers, nameof(StreakBar), nameof(markers));
            UiParts.AddIfMissing(missing, markerPrefab, nameof(StreakBar), nameof(markerPrefab));
            if (markerPrefab != null)
            {
                markerPrefab.AddMissing(missing);
                UiParts.AddMissingTints(missing, markerPrefab);
            }
        }

        private void OnEnable()
        {
            UiParts.Listen(button, OnClicked);
        }

        private void OnDisable()
        {
            UiParts.Unlisten(button, OnClicked);
        }

        private void OnDestroy()
        {
            UiParts.DestroyAll(shownMarkers);
        }

        private void OnClicked() => Pressed?.Invoke();
    }
}
