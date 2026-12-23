using System;
using System.Collections.Generic;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// The numbers of the counted frames of one repeat, one column per counter
    /// (Module 52). All its room is set aside when it is made, so adding a
    /// frame allocates nothing and does not show in the garbage it counts.
    /// </summary>
    public sealed class FrameSeries
    {
        private readonly double[][] columns;
        private readonly bool[] isMarked;

        /// <summary>Room for <paramref name="capacity"/> frames of <paramref name="columnCount"/> numbers each.</summary>
        /// <exception cref="ArgumentOutOfRangeException">Either is not above 0.</exception>
        public FrameSeries(int columnCount, int capacity)
        {
            if (columnCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(columnCount), columnCount, "A series needs a column.");
            }

            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "A series needs room for a frame.");
            }

            columns = new double[columnCount][];
            for (var i = 0; i < columnCount; i++)
            {
                columns[i] = new double[capacity];
            }

            isMarked = new bool[capacity];
        }

        /// <summary>How many frames are held.</summary>
        public int Count { get; private set; }

        /// <summary>Whether there is no room for another frame.</summary>
        public bool IsFull => Count == isMarked.Length;

        /// <summary>Starts over with no frame.</summary>
        public void Clear() => Count = 0;

        /// <summary>
        /// Adds a frame of <paramref name="values"/>, one per column, and
        /// whether it is the marked frame, the one the game did the work in. False, with nothing added, when
        /// the series is full.
        /// </summary>
        public bool TryAdd(double[] values, bool isMarkedFrame)
        {
            if (IsFull)
            {
                return false;
            }

            for (var i = 0; i < columns.Length; i++)
            {
                columns[i][Count] = values[i];
            }

            isMarked[Count] = isMarkedFrame;
            Count++;
            return true;
        }

        /// <summary>The values of column <paramref name="column"/>, of every frame or of the marked frames alone.</summary>
        public IReadOnlyList<double> Values(int column, bool markedOnly)
        {
            var values = new List<double>();
            for (var i = 0; i < Count; i++)
            {
                if (!markedOnly || isMarked[i])
                {
                    values.Add(columns[column][i]);
                }
            }

            return values;
        }
    }

    /// <summary>The median and the worst of a set of numbers.</summary>
    public static class FrameStatistics
    {
        /// <summary>The middle number, or the mean of the two middle ones; null when there is none.</summary>
        public static double? Median(IReadOnlyList<double> values)
        {
            if (values == null || values.Count == 0)
            {
                return null;
            }

            var sorted = new List<double>(values);
            sorted.Sort();
            var middle = sorted.Count / 2;
            return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
        }

        /// <summary>The largest number; null when there is none.</summary>
        public static double? Worst(IReadOnlyList<double> values)
        {
            if (values == null || values.Count == 0)
            {
                return null;
            }

            var worst = values[0];
            for (var i = 1; i < values.Count; i++)
            {
                worst = Math.Max(worst, values[i]);
            }

            return worst;
        }
    }
}
