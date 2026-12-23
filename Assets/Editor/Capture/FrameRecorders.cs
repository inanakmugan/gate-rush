using System;
using System.Collections.Generic;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;

namespace GateRush.Capture.Editor
{
    /// <summary>The columns of a <see cref="FrameSeries"/> filled by <see cref="FrameRecorders"/>.</summary>
    public enum FrameColumn
    {
        /// <summary>The player loop's milliseconds, the wait for the screen left out.</summary>
        FrameTime,

        /// <summary>The milliseconds of <see cref="FrameTime"/>'s loop spent waiting, which were left out.</summary>
        Wait,

        /// <summary>The main thread's milliseconds as Unity counts them.</summary>
        MainThread,

        /// <summary>Bytes of managed garbage.</summary>
        Garbage,

        /// <summary>Draw calls.</summary>
        DrawCalls,

        /// <summary>SetPass calls.</summary>
        SetPassCalls
    }

    /// <summary>
    /// Reads Unity's own profiler counters for the frame that ended last
    /// (Module 52), with nothing allocated per frame. A counter this Unity
    /// does not have reads as not a number, and the report says "not
    /// available".
    /// </summary>
    /// <remarks>
    /// <para><b>The wait.</b> With vSync or a target frame rate, Unity waits
    /// inside the player loop, in the step
    /// <c>TimeUpdate.WaitForLastPresentationAndUpdateTime</c>. That step does
    /// nothing but wait, so its time is taken off the loop's.</para>
    /// <para><b>The marked frame.</b> <see cref="Mark"/>, called while the game
    /// does the work of interest, puts a sample of the run's own into the
    /// frame being recorded. Reading it back with the counters tells which
    /// values belong to that frame, whatever the delay between a frame and
    /// its values is.</para>
    /// </remarks>
    internal sealed class FrameRecorders : IDisposable
    {
        /// <summary>The number of columns.</summary>
        public const int ColumnCount = (int)FrameColumn.SetPassCalls + 1;

        /// <summary>The profiler's name for the player loop.</summary>
        public const string PlayerLoopName = "PlayerLoop";

        /// <summary>The profiler's name for the wait inside the player loop.</summary>
        public const string WaitName = "TimeUpdate.WaitForLastPresentationAndUpdateTime";

        private const string MainThreadName = "CPU Main Thread Frame Time";
        private const string GarbageName = "GC Allocated In Frame";
        private const string DrawCallsName = "Draw Calls Count";
        private const string SetPassCallsName = "SetPass Calls Count";
        private const string ProbeName = "GateRush.MeasurePerformance.MarkedFrame";

        // The recorders keep the last frame only: each is read every frame.
        private const int OneFrame = 1;
        private const double MillisecondsPerNanosecond = 1e-6;

        private readonly ProfilerMarker probe = new ProfilerMarker(ProbeName);

        private ProfilerRecorder playerLoop;
        private ProfilerRecorder wait;
        private ProfilerRecorder mainThread;
        private ProfilerRecorder garbage;
        private ProfilerRecorder drawCalls;
        private ProfilerRecorder setPassCalls;
        private ProfilerRecorder probeRecorder;

        /// <summary>Starts recording. The game must have run a frame, so its markers exist.</summary>
        public FrameRecorders()
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            playerLoop = Start(handles, PlayerLoopName);
            wait = Start(handles, WaitName);
            mainThread = Start(handles, MainThreadName);
            garbage = Start(handles, GarbageName);
            drawCalls = Start(handles, DrawCallsName);
            setPassCalls = Start(handles, SetPassCallsName);
            probeRecorder = new ProfilerRecorder(probe, OneFrame);
            probeRecorder.Start();
        }

        /// <summary>Whether the player loop itself is recorded; without it nothing can be measured.</summary>
        public bool HasPlayerLoop => playerLoop.Valid;

        /// <summary>Whether the wait is recorded, and so left out of the frame time.</summary>
        public bool HasWait => wait.Valid;

        /// <summary>Marks the frame being played as the one the work of interest is in.</summary>
        public void Mark()
        {
            probe.Begin();
            probe.End();
        }

        /// <summary>
        /// The counters of the frame that ended last, into
        /// <paramref name="values"/>, one per <see cref="FrameColumn"/>. False
        /// when the game played no frame in it.
        /// </summary>
        public bool TryRead(double[] values, out bool isMarked)
        {
            var loop = playerLoop.LastValue;
            var waited = wait.Valid ? wait.LastValue : 0L;
            values[(int)FrameColumn.FrameTime] = Math.Max(0L, loop - waited) * MillisecondsPerNanosecond;
            values[(int)FrameColumn.Wait] = Value(wait) * MillisecondsPerNanosecond;
            values[(int)FrameColumn.MainThread] = Value(mainThread) * MillisecondsPerNanosecond;
            values[(int)FrameColumn.Garbage] = Value(garbage);
            values[(int)FrameColumn.DrawCalls] = Value(drawCalls);
            values[(int)FrameColumn.SetPassCalls] = Value(setPassCalls);
            isMarked = probeRecorder.Count > 0 && probeRecorder.GetSample(probeRecorder.Count - 1).Count > 0;
            return loop > 0L;
        }

        /// <summary>Stops recording.</summary>
        public void Dispose()
        {
            playerLoop.Dispose();
            wait.Dispose();
            mainThread.Dispose();
            garbage.Dispose();
            drawCalls.Dispose();
            setPassCalls.Dispose();
            probeRecorder.Dispose();
        }

        private static double Value(ProfilerRecorder recorder) => recorder.Valid ? recorder.LastValue : double.NaN;

        private static ProfilerRecorder Start(List<ProfilerRecorderHandle> handles, string name)
        {
            foreach (var handle in handles)
            {
                if (ProfilerRecorderHandle.GetDescription(handle).Name == name)
                {
                    var recorder = new ProfilerRecorder(handle, OneFrame);
                    recorder.Start();
                    return recorder;
                }
            }

            return default;
        }
    }
}
