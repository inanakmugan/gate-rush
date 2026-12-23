using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// A mouse of the run's own (Module 52), so a measured move goes the whole
    /// way a player's does: through the Input System, the input controller,
    /// the rules and the view. Added when made and taken away by
    /// <see cref="Dispose"/>, which hands the pointer back to the mouse that
    /// was in use before.
    /// </summary>
    internal sealed class VirtualPointer : IDisposable
    {
        private const string DeviceName = "GateRushMeasureMouse";

        private readonly Mouse mouse;
        private readonly Mouse previous;

        private Vector2 position;
        private bool isDown;

        /// <summary>Adds the mouse.</summary>
        public VirtualPointer()
        {
            previous = Mouse.current;
            mouse = InputSystem.AddDevice<Mouse>(DeviceName);
        }

        /// <summary>Moves to <paramref name="screen"/>, in the Game view's pixels, the button as it is.</summary>
        public void MoveTo(Vector2 screen)
        {
            position = screen;
            Queue();
        }

        /// <summary>
        /// Puts the button down where the pointer is. A hand on the real mouse
        /// may have made that one the game's pointer, so this one is made
        /// current first.
        /// </summary>
        public void Press()
        {
            mouse.MakeCurrent();
            isDown = true;
            Queue();
        }

        /// <summary>Lets the button go. Does nothing when it is up.</summary>
        public void Release()
        {
            if (isDown)
            {
                isDown = false;
                Queue();
            }
        }

        /// <summary>Takes the mouse away again.</summary>
        public void Dispose()
        {
            if (mouse.added)
            {
                InputSystem.RemoveDevice(mouse);
            }

            if (previous != null && previous.added)
            {
                previous.MakeCurrent();
            }
        }

        private void Queue() =>
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(MouseButton.Left, isDown));
    }
}
