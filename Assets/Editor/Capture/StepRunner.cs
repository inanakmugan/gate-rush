using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace GateRush.Capture.Editor
{
    /// <summary>What <see cref="StepRunner"/> runs: scenarios one after another, and what happens when one fails or the run ends.</summary>
    internal interface IStepScript
    {
        /// <summary>The next scenario's steps; null when there is none left, which ends the run.</summary>
        IEnumerator NextScenario();

        /// <summary>
        /// The running scenario cannot go on, for <paramref name="reason"/>.
        /// Its steps have been left already. The next one follows unless this
        /// ends the run (<see cref="StepRunner.Finish"/>).
        /// </summary>
        void ScenarioFailed(string reason);

        /// <summary>An editor update of the run, before its steps advance.</summary>
        void Updating();

        /// <summary>The run is over, called once: <paramref name="problem"/> says why it stopped early, or is null.</summary>
        void RunEnded(string problem);
    }

    /// <summary>A condition a run waits for, with the active time it gives up at.</summary>
    internal sealed class StepWait
    {
        private readonly Func<bool> isDone;

        /// <summary>A wait for <paramref name="isDone"/> until <paramref name="deadline"/>.</summary>
        public StepWait(string what, Func<bool> isDone, double deadline)
        {
            What = what;
            this.isDone = isDone;
            Deadline = deadline;
        }

        /// <summary>What is waited for, in messages.</summary>
        public string What { get; }

        /// <summary>The active time at which the wait gives up.</summary>
        public double Deadline { get; }

        /// <summary>Whether the wait is over.</summary>
        public bool IsDone() => isDone();
    }

    /// <summary>
    /// Advances a run in Play Mode one step per
    /// <see cref="EditorApplication.update"/>: nested routines that yield
    /// waits, scenario after scenario. Shared by Capture All Screens and
    /// Measure Performance.
    /// </summary>
    /// <remarks>
    /// Time counts toward a wait only while the Editor is the focused window
    /// (<see cref="EditorApplication.isFocused"/>) and not paused: the game
    /// may stop stepping when the Editor loses focus, and a wait must not
    /// time out because of it. Nothing of this exists in a build or during a
    /// normal Play: the object lives only from its update subscription.
    /// </remarks>
    internal sealed class StepRunner
    {
        private readonly IStepScript script;
        private readonly float timeoutSeconds;
        private readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();

        private StepWait wait;
        private bool isDone;

        // Seconds counted while the Editor is in front and not paused, and
        // the editor time of the last tick.
        private double activeSeconds;
        private double lastTickTime;

        /// <summary>A runner of <paramref name="script"/> that waits for a state for at most <paramref name="timeoutSeconds"/>.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="script"/> is null.</exception>
        public StepRunner(IStepScript script, float timeoutSeconds)
        {
            this.script = script ?? throw new ArgumentNullException(nameof(script));
            this.timeoutSeconds = timeoutSeconds;
        }

        /// <summary>Starts stepping on every editor update until the run is done or Play Mode ends. False with the reason outside Play Mode.</summary>
        public bool TryBegin(out string refusal)
        {
            if (!EditorApplication.isPlaying)
            {
                refusal = "Play Mode is not running.";
                return false;
            }

            refusal = null;
            lastTickTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
            return true;
        }

        /// <summary>Ends the run once: stops stepping, leaves every running step and tells the script, with the reason when it stopped early.</summary>
        public void Finish(string problem)
        {
            if (isDone)
            {
                return;
            }

            isDone = true;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            Unwind();
            script.RunEnded(problem);
        }

        /// <summary>Waits for a state, for at most the timeout of time with the Editor in front.</summary>
        public StepWait Until(string what, Func<bool> isDone) => new StepWait(what, isDone, activeSeconds + timeoutSeconds);

        /// <summary>Waits seconds of time with the Editor in front.</summary>
        public StepWait Seconds(double seconds)
        {
            var end = activeSeconds + Math.Max(0.0, seconds);
            return new StepWait("time", () => activeSeconds >= end, double.MaxValue);
        }

        /// <summary>Waits rendered frames.</summary>
        public static StepWait Frames(int count)
        {
            var end = Time.frameCount + Math.Max(0, count);
            return new StepWait("frames", () => Time.frameCount >= end, double.MaxValue);
        }

        // The owner pressed Stop, or something else ended Play Mode: what was
        // done is kept.
        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                Finish("The run was stopped before it finished.");
            }
        }

        // Scripts recompiled during Play Mode: the run cannot outlive the
        // reload, but what it changed (an added input device lives on through
        // one) must be put back first.
        private void OnBeforeAssemblyReload() => Finish("The scripts were reloaded before the run finished.");

        private void Tick()
        {
            var now = EditorApplication.timeSinceStartup;
            if (EditorApplication.isFocused && !EditorApplication.isPaused)
            {
                activeSeconds += now - lastTickTime;
            }

            lastTickTime = now;
            if (!EditorApplication.isPlaying)
            {
                Finish("Play Mode ended before the run finished.");
                return;
            }

            if (EditorApplication.isPaused)
            {
                return;
            }

            try
            {
                script.Updating();
                while (!isDone)
                {
                    if (wait != null)
                    {
                        if (!wait.IsDone())
                        {
                            if (activeSeconds > wait.Deadline)
                            {
                                Fail($"timed out after {timeoutSeconds} s waiting for {wait.What}");
                            }

                            return;
                        }

                        wait = null;
                    }

                    if (stack.Count == 0)
                    {
                        var next = script.NextScenario();
                        if (next == null)
                        {
                            Finish(null);
                            return;
                        }

                        stack.Push(next);
                        continue;
                    }

                    var top = stack.Peek();
                    if (!top.MoveNext())
                    {
                        stack.Pop();
                        continue;
                    }

                    switch (top.Current)
                    {
                        case StepWait next:
                            wait = next;
                            break;
                        case IEnumerator routine:
                            stack.Push(routine);
                            break;
                    }
                }
            }
            catch (CaptureStopException stop)
            {
                Finish(stop.Message);
            }
            catch (CaptureSkipException skip)
            {
                Fail(skip.Message);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail($"{exception.GetType().Name}: {exception.Message}");
            }
        }

        private void Fail(string reason)
        {
            Unwind();
            script.ScenarioFailed(reason);
        }

        // Leaves every running step, innermost first, so their finally blocks
        // run.
        private void Unwind()
        {
            wait = null;
            while (stack.Count > 0)
            {
                (stack.Pop() as IDisposable)?.Dispose();
            }
        }
    }

    /// <summary>A reason the whole run stops at once.</summary>
    internal sealed class CaptureStopException : Exception
    {
        /// <summary>A stop with its reason.</summary>
        public CaptureStopException(string message) : base(message)
        {
        }
    }
}
