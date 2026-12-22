namespace GateRush.UI
{
    /// <summary>
    /// Which <see cref="UiConfig"/> colour a <see cref="UiTint"/> gives its
    /// graphic: the theme's colours set from code (D69). Colours that never
    /// change and are not part of the theme stay on the prefabs.
    /// </summary>
    /// <remarks>
    /// The values are saved in prefabs, so each keeps its number. The coin,
    /// heart and joker badge roles (3, 4 and 7) went with Module 45: those
    /// sprites are drawn in their own colours and are not tinted. A tint
    /// still holding one is reported by <see cref="UiTint.AddMissing"/>. The
    /// scrim role takes 8, so no old badge tint can be read as a scrim. The
    /// roles from 9 (Module 50) are the theme's colours: a view applies them
    /// with the theme of its screen (<see cref="UiTint.IsThemeRole"/>).
    /// </remarks>
    public enum UiColorRole
    {
        /// <summary>The flat colour behind every tab (<see cref="UiConfig.BackgroundColor"/>).</summary>
        Background = 0,

        /// <summary>A white icon on a button or a selected tab (<see cref="UiConfig.IconColor"/>).</summary>
        Icon = 1,

        /// <summary>A tab's icon and name while another tab is selected (<see cref="UiConfig.IdleTabIconColor"/>).</summary>
        IdleTabIcon = 2,

        /// <summary>The highlight behind the next reward's marker on the streak bar (<see cref="UiConfig.StreakColor"/>).</summary>
        Streak = 5,

        /// <summary>The ring around the selected joker's button in a level (<see cref="UiConfig.JokerSelectedColor"/>).</summary>
        JokerSelected = 6,

        /// <summary>The dim behind every overlay's panel (<see cref="UiConfig.ScrimColor"/>).</summary>
        Scrim = 8,

        /// <summary>The theme's deep: pills, lips and slots (Module 50; <see cref="GateRush.Runtime.Theme.Deep"/>).</summary>
        Deep = 9,

        /// <summary>The theme's ink: dark text and badges (<see cref="GateRush.Runtime.Theme.Ink"/>).</summary>
        Ink = 10,

        /// <summary>The theme's floor (<see cref="GateRush.Runtime.Theme.Floor"/>).</summary>
        Floor = 11,

        /// <summary>The theme's cell (<see cref="GateRush.Runtime.Theme.Cell"/>).</summary>
        Cell = 12,

        /// <summary>The theme's body (<see cref="GateRush.Runtime.Theme.Body"/>).</summary>
        Body = 13,

        /// <summary>The theme's rim line (<see cref="GateRush.Runtime.Theme.Rim"/>).</summary>
        Rim = 14,

        /// <summary>The theme's high, the top of its gradients: the ring of a streak marker still ahead (<see cref="GateRush.Runtime.Theme.High"/>).</summary>
        High = 15
    }
}
