using System;
using System.Collections.Generic;
using DG.Tweening;
using GateRush.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// The result panel over a level (Module 41, Module 50): the title on the
    /// popup's body, and in its light panel the gold a campaign win paid,
    /// under the coin and its rays, the closing message after the last
    /// campaign level, the trophy after a win with neither, and after a loss a
    /// large hourglass with, when the loss cost a life, a heart with "-1"
    /// beside it in the same row and "You lost a life" under them. Under the
    /// panel, the buttons the <see cref="LevelResult"/> offers: Next (green),
    /// Restart (the theme's secondary after a free-play win, green after a
    /// loss) and the small home button, or the wide green Home alone when
    /// nothing else is offered. It has no close button: the buttons are the
    /// way out, and Back does nothing here.
    /// </summary>
    /// <remarks>
    /// <para>It holds no rules: which buttons show is the bootstrap's,
    /// decided in the result it is given.</para>
    /// <para><b>Size.</b> The popup's body and panel are laid out from what
    /// shows: a hidden part takes no room, so the panel is as tall as its
    /// content and what shows stays centred in it. The buttons stand in two
    /// rows: Next in the first, the Restarts in the second. The home button
    /// sits beside Restart when a Restart shows, and beside Next otherwise;
    /// Next is as wide as the panel when it stands alone and narrower when the
    /// home button is beside it. A row with nothing in it is hidden.</para>
    /// <para><b>Open and closed.</b> It opens and closes with every overlay's
    /// motion (<see cref="OverlayMotion"/>, Module 47): <see cref="Show"/> pops
    /// it in, <see cref="Hide"/> closes it with the short reverse, taking no
    /// input from the start, and <see cref="HideNow"/> closes it at once. A
    /// win's own pops carry this view as their id; a hide, a disable and a
    /// destroy stop them at rest.</para>
    /// </remarks>
    public sealed class ResultOverlay : MonoBehaviour
    {
        [Tooltip("On the overlay's root: its shared open and close (Module 47).")]
        [SerializeField] private OverlayMotion motion;

        [SerializeField] private TMP_Text titleLabel;

        [Tooltip("The rays, the coin and the gold earned: shown after a campaign win that paid.")]
        [SerializeField] private GameObject goldRow;

        [SerializeField] private TMP_Text goldLabel;

        [Tooltip("The large coin: spins in on a win, and is where a campaign win's coins fly from (Module 47).")]
        [SerializeField] private RectTransform goldCoin;

        [Tooltip("The closing message: shown after the last campaign level.")]
        [SerializeField] private TMP_Text messageLabel;

        [Tooltip("The trophy: shown after a win with no gold and no closing message, so the panel is never empty.")]
        [SerializeField] private GameObject trophy;

        [Tooltip("The row of the large hourglass, and the heart beside it: shown after a loss.")]
        [SerializeField] private GameObject lossArt;

        [Tooltip("The heart with '-1', beside the hourglass in its row: shown after a loss that cost a life, in the campaign (D57).")]
        [SerializeField] private GameObject lifeLost;

        [Tooltip("The '-1' beside the heart.")]
        [SerializeField] private TMP_Text lifeLostLabel;

        [Tooltip("The row of 'You lost a life', under the hourglass: shown with the heart.")]
        [SerializeField] private GameObject lifeLostLine;

        [Tooltip("'You lost a life', under the hourglass and the heart.")]
        [SerializeField] private TMP_Text lifeLostLineLabel;

        [Tooltip("The first row of buttons: Next, and the home button when no Restart shows.")]
        [SerializeField] private RectTransform firstRow;

        [Tooltip("The second row of buttons: the Restarts, and the home button beside them.")]
        [SerializeField] private RectTransform secondRow;

        [Tooltip("The green Next: shown when a level follows.")]
        [SerializeField] private Button nextButton;

        [SerializeField] private TMP_Text nextLabel;

        [Tooltip("Next's width alone in its row, in canvas units; written by the UI builder.")]
        [SerializeField] private float nextWideWidth;

        [Tooltip("Next's width with the home button beside it, in canvas units; written by the UI builder.")]
        [SerializeField] private float nextNarrowWidth;

        [Tooltip("The theme's secondary button: Restart after a free-play win.")]
        [SerializeField] private Button winRestartButton;

        [SerializeField] private TMP_Text winRestartLabel;

        [Tooltip("The green button: Restart after a loss.")]
        [SerializeField] private Button lossRestartButton;

        [SerializeField] private TMP_Text lossRestartLabel;

        [Tooltip("The small home button: shown beside Next or a Restart, in the row the result's buttons leave it.")]
        [SerializeField] private Button menuButton;

        [Tooltip("The green Home, as wide as the panel: shown in place of the small home button when it would stand alone, after the campaign's last level.")]
        [SerializeField] private Button homeButton;

        [SerializeField] private TMP_Text homeLabel;

        /// <summary>Raised when Next is pressed.</summary>
        public event Action NextRequested;

        /// <summary>Raised when either Restart is pressed.</summary>
        public event Action RestartRequested;

        /// <summary>Raised when the small home button or the wide Home is pressed.</summary>
        public event Action MenuRequested;

        /// <summary>True from <see cref="Show"/> until <see cref="Hide"/> or <see cref="HideNow"/>; false from the start of a close.</summary>
        public bool IsOpen => motion != null && motion.IsOpen;

        /// <summary>The large coin: where a campaign win's coins fly from.</summary>
        public RectTransform GoldCoin => goldCoin;

        /// <summary>Opens the panel showing <paramref name="result"/>, with the pop.</summary>
        public void Show(LevelResult result, UiConfig config)
        {
            titleLabel.text = LevelPanelTexts.ResultTitle(result, config);

            goldRow.SetActive(result.GoldEarned.HasValue);
            if (result.GoldEarned.HasValue)
            {
                goldLabel.text = LevelPanelTexts.GoldEarned(result.GoldEarned.Value, config);
            }

            messageLabel.text = config.ClosingMessage;
            messageLabel.gameObject.SetActive(result.HasClosingMessage);
            trophy.SetActive(ResultPanelShapes.ShapeOf(result) == ResultPanelShape.Compact);

            lossArt.SetActive(!result.IsWin);
            lifeLostLabel.text = config.LifeLostLabel;
            lifeLostLineLabel.text = config.LifeLostLine;
            lifeLost.SetActive(result.LostLife);
            lifeLostLine.SetActive(result.LostLife);

            nextLabel.text = config.NextButtonLabel;
            homeLabel.text = config.ResultHomeLabel;
            winRestartLabel.text = config.RestartButtonLabel;
            lossRestartLabel.text = config.RestartButtonLabel;
            var showsWinRestart = result.IsWin && result.HasRestart;
            var showsLossRestart = !result.IsWin && result.HasRestart;
            nextButton.gameObject.SetActive(result.HasNext);
            winRestartButton.gameObject.SetActive(showsWinRestart);
            lossRestartButton.gameObject.SetActive(showsLossRestart);
            PlaceButtons(result.HasNext, showsWinRestart || showsLossRestart);

            StopWinPops();
            motion.Open(config);
            if (result.IsWin)
            {
                PlayWinPops(result.GoldEarned.HasValue, config);
            }
        }

        /// <summary>Closes the panel with the overlays' short close, stopping its pops. Does nothing when it is not open.</summary>
        public void Hide(UiConfig config)
        {
            if (!IsOpen)
            {
                return;
            }

            StopWinPops();
            motion.Close(config);
        }

        /// <summary>Closes the panel at once, stopping its pops: the level's interface is being shown afresh or hidden.</summary>
        public void HideNow()
        {
            StopWinPops();
            motion.ShowAt(false);
        }

        /// <summary>
        /// Puts the home button beside the Restart that shows, or beside Next
        /// when none does; shows the wide Home in its place when neither
        /// does, so no small button stands alone; gives Next its width for the
        /// room the home button leaves it, and hides a row with nothing in it.
        /// </summary>
        private void PlaceButtons(bool hasNext, bool hasRestart)
        {
            var isHomeAlone = !hasNext && !hasRestart;
            homeButton.gameObject.SetActive(isHomeAlone);
            menuButton.gameObject.SetActive(!isHomeAlone);

            var homeRow = hasRestart ? secondRow : firstRow;
            var home = (RectTransform)menuButton.transform;
            if (home.parent != homeRow)
            {
                home.SetParent(homeRow, false);
            }

            home.SetAsLastSibling();

            var next = (RectTransform)nextButton.transform;
            var nextWidth = hasRestart ? nextWideWidth : nextNarrowWidth;
            next.sizeDelta = new Vector2(nextWidth, next.sizeDelta.y);

            firstRow.gameObject.SetActive(hasNext || !hasRestart);
            secondRow.gameObject.SetActive(hasRestart);
        }

        /// <summary>Stops a win's pops and leaves the title and the coin at rest.</summary>
        private void StopWinPops()
        {
            DOTween.Kill(this);
            RestWinPops();
        }

        /// <summary>
        /// A win's pops once the panel's own has played (Module 47): the title
        /// grows and shrinks back once, and, when the gold row shows, its coin
        /// spins in from nothing. On unscaled time, carrying this view as its
        /// id, so <see cref="Hide"/>, a disable and a destroy stop them.
        /// </summary>
        private void PlayWinPops(bool hasGold, UiConfig config)
        {
            var title = titleLabel.rectTransform;
            var grow = config.ResultTitlePopScale - 1f;
            var after = config.OverlayPopSeconds;
            DOVirtual.Float(0f, 1f, config.ResultTitlePopSeconds, t =>
                {
                    var scale = 1f + grow * Mathf.Sin(Mathf.PI * t);
                    title.localScale = new Vector3(scale, scale, 1f);
                })
                .SetDelay(after)
                .SetEase(Ease.Linear)
                .SetUpdate(true)
                .SetId(this);

            if (!hasGold)
            {
                return;
            }

            var coin = goldCoin;
            var turn = config.ResultCoinSpinDegrees;
            coin.localScale = Vector3.zero;
            DOVirtual.Float(0f, 1f, config.ResultCoinSpinSeconds, t =>
                {
                    coin.localScale = new Vector3(t, t, 1f);
                    coin.localRotation = Quaternion.Euler(0f, 0f, turn * (1f - t));
                })
                .SetDelay(after)
                .SetEase(config.ResultCoinSpinEase)
                .SetUpdate(true)
                .SetId(this);
        }

        /// <summary>Leaves the title and the coin at rest. Either may be missing during teardown.</summary>
        private void RestWinPops()
        {
            if (titleLabel != null)
            {
                titleLabel.rectTransform.localScale = Vector3.one;
            }

            if (goldCoin != null)
            {
                goldCoin.localScale = Vector3.one;
                goldCoin.localRotation = Quaternion.identity;
            }
        }

        /// <summary>Adds each unassigned part, and each width the builder has not written, to <paramref name="missing"/>.</summary>
        public void AddMissing(List<string> missing)
        {
            UiParts.AddIfMissing(missing, motion, nameof(ResultOverlay), nameof(motion));
            if (motion != null)
            {
                motion.AddMissing(missing);
            }

            UiParts.AddIfMissing(missing, titleLabel, nameof(ResultOverlay), nameof(titleLabel));
            UiParts.AddIfMissing(missing, goldRow, nameof(ResultOverlay), nameof(goldRow));
            UiParts.AddIfMissing(missing, goldLabel, nameof(ResultOverlay), nameof(goldLabel));
            UiParts.AddIfMissing(missing, goldCoin, nameof(ResultOverlay), nameof(goldCoin));
            UiParts.AddIfMissing(missing, messageLabel, nameof(ResultOverlay), nameof(messageLabel));
            UiParts.AddIfMissing(missing, trophy, nameof(ResultOverlay), nameof(trophy));
            UiParts.AddIfMissing(missing, lossArt, nameof(ResultOverlay), nameof(lossArt));
            UiParts.AddIfMissing(missing, lifeLost, nameof(ResultOverlay), nameof(lifeLost));
            UiParts.AddIfMissing(missing, lifeLostLabel, nameof(ResultOverlay), nameof(lifeLostLabel));
            UiParts.AddIfMissing(missing, lifeLostLine, nameof(ResultOverlay), nameof(lifeLostLine));
            UiParts.AddIfMissing(missing, lifeLostLineLabel, nameof(ResultOverlay), nameof(lifeLostLineLabel));
            UiParts.AddIfMissing(missing, firstRow, nameof(ResultOverlay), nameof(firstRow));
            UiParts.AddIfMissing(missing, secondRow, nameof(ResultOverlay), nameof(secondRow));
            UiParts.AddIfMissing(missing, nextButton, nameof(ResultOverlay), nameof(nextButton));
            UiParts.AddIfMissing(missing, nextLabel, nameof(ResultOverlay), nameof(nextLabel));
            UiParts.AddIfMissing(missing, winRestartButton, nameof(ResultOverlay), nameof(winRestartButton));
            UiParts.AddIfMissing(missing, winRestartLabel, nameof(ResultOverlay), nameof(winRestartLabel));
            UiParts.AddIfMissing(missing, lossRestartButton, nameof(ResultOverlay), nameof(lossRestartButton));
            UiParts.AddIfMissing(missing, lossRestartLabel, nameof(ResultOverlay), nameof(lossRestartLabel));
            UiParts.AddIfMissing(missing, menuButton, nameof(ResultOverlay), nameof(menuButton));
            UiParts.AddIfMissing(missing, homeButton, nameof(ResultOverlay), nameof(homeButton));
            UiParts.AddIfMissing(missing, homeLabel, nameof(ResultOverlay), nameof(homeLabel));

            // A width the builder has not written yet: a prefab built before
            // the widths existed would otherwise draw Next with no width.
            if (!(nextWideWidth > 0f && nextNarrowWidth > 0f))
            {
                missing.Add($"{nameof(ResultOverlay)}.{nameof(nextWideWidth)} and {nameof(nextNarrowWidth)}");
            }
        }

        private void OnEnable()
        {
            UiParts.Listen(nextButton, OnNextClicked);
            UiParts.Listen(winRestartButton, OnRestartClicked);
            UiParts.Listen(lossRestartButton, OnRestartClicked);
            UiParts.Listen(menuButton, OnMenuClicked);
            UiParts.Listen(homeButton, OnMenuClicked);
        }

        private void OnDisable()
        {
            StopWinPops();
            UiParts.Unlisten(nextButton, OnNextClicked);
            UiParts.Unlisten(winRestartButton, OnRestartClicked);
            UiParts.Unlisten(lossRestartButton, OnRestartClicked);
            UiParts.Unlisten(menuButton, OnMenuClicked);
            UiParts.Unlisten(homeButton, OnMenuClicked);
        }

        private void OnDestroy()
        {
            DOTween.Kill(this);
        }

        private void OnNextClicked() => NextRequested?.Invoke();

        private void OnRestartClicked() => RestartRequested?.Invoke();

        private void OnMenuClicked() => MenuRequested?.Invoke();
    }
}
