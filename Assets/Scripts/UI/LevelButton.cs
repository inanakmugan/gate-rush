using System;
using System.Collections.Generic;
using GateRush.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.UI
{
    /// <summary>
    /// One level in the level grid (Module 35, Module 50): its number in
    /// white on the square button's shape, in the theme's face, and in green
    /// when it is completed. Every level is pressable, completed or not (D50,
    /// D58). Created by <see cref="LevelsOverlay"/> from a prefab.
    /// </summary>
    /// <remarks>
    /// The button keeps a third look, the theme's deep with no lip, for a
    /// level that cannot be played (<see cref="ShowLocked"/>). The game never
    /// locks a level; the look is kept so the grid can show it, and only the
    /// capture's picture of the grid does.
    /// </remarks>
    public sealed class LevelButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text numberLabel;

        [Tooltip("The green face, drawn over the theme's: shown only for a completed level.")]
        [SerializeField] private GameObject completedMark;

        [Tooltip("The theme's deep face with no lip, drawn over the others: shown only for a level that cannot be played.")]
        [SerializeField] private GameObject lockedLook;

        /// <summary>Raised with this button when it is pressed.</summary>
        public event Action<LevelButton> Pressed;

        /// <summary>Shows <paramref name="entry"/>'s number and its completed look.</summary>
        public void Show(LevelEntry entry, UiConfig config)
        {
            numberLabel.text = HomeTexts.LevelNumber(entry.Number, config);
            completedMark.SetActive(entry.IsCompleted);
        }

        /// <summary>
        /// Shows the locked look and takes no press while
        /// <paramref name="isLocked"/>, or the button as <see cref="Show"/>
        /// left it otherwise.
        /// </summary>
        public void ShowLocked(bool isLocked)
        {
            lockedLook.SetActive(isLocked);
            button.interactable = !isLocked;
        }

        /// <summary>Adds each unassigned part to <paramref name="missing"/>.</summary>
        public void AddMissing(List<string> missing)
        {
            UiParts.AddIfMissing(missing, button, nameof(LevelButton), nameof(button));
            UiParts.AddIfMissing(missing, numberLabel, nameof(LevelButton), nameof(numberLabel));
            UiParts.AddIfMissing(missing, completedMark, nameof(LevelButton), nameof(completedMark));
            UiParts.AddIfMissing(missing, lockedLook, nameof(LevelButton), nameof(lockedLook));
        }

        private void OnEnable()
        {
            UiParts.Listen(button, OnClicked);
        }

        private void OnDisable()
        {
            UiParts.Unlisten(button, OnClicked);
        }

        private void OnClicked() => Pressed?.Invoke(this);
    }
}
