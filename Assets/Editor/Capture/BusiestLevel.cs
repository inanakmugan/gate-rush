using System;
using System.Collections.Generic;
using GateRush.Core;
using GateRush.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GateRush.Capture.Editor
{
    /// <summary>
    /// Finds the level whose board starts with the most drawn parts (Module
    /// 52), the one Measure Performance plays. Counted on the board as the
    /// game's own <see cref="BoardView"/> draws it, so nothing has to be kept
    /// in step with how a mechanic looks.
    /// </summary>
    public static class BusiestLevel
    {
        /// <summary>The 1-based number of the level with the most parts; the earlier one of two that are level.</summary>
        /// <param name="partCounts">The parts of each level, in level order.</param>
        /// <exception cref="ArgumentException">There is no level.</exception>
        public static int Choose(IReadOnlyList<int> partCounts)
        {
            if (partCounts == null || partCounts.Count == 0)
            {
                throw new ArgumentException("There is no level to choose from.", nameof(partCounts));
            }

            var busiest = 0;
            for (var i = 1; i < partCounts.Count; i++)
            {
                if (partCounts[i] > partCounts[busiest])
                {
                    busiest = i;
                }
            }

            return busiest + 1;
        }

        /// <summary>
        /// How many renderers are active on the board of
        /// <paramref name="ctx"/> at its start. Draws it on a view of its own,
        /// away before the frame is.
        /// </summary>
        public static int CountParts(RuntimeConfig config, LevelContext ctx, int levelNumber)
        {
            var holder = new GameObject("Busiest level count");
            try
            {
                var view = holder.AddComponent<BoardView>();
                var machine = config.CreateGeneratorMachine();
                var layout = Layout(config, ctx);
                view.Initialize(config, ctx, layout, new VisibilityLayer(ctx), machine, config.ThemeConfig.ForLevel(levelNumber));
                view.Rebuild(BoardState.CreateInitial(ctx));
                var count = 0;
                foreach (var renderer in holder.GetComponentsInChildren<Renderer>())
                {
                    if (renderer.enabled)
                    {
                        count++;
                    }
                }

                view.Clear();
                return count;
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        /// <summary>Where the game puts the cells of <paramref name="ctx"/>, as the bootstrap lays them out.</summary>
        public static BoardLayout Layout(RuntimeConfig config, LevelContext ctx) =>
            new BoardLayout(
                ctx.Width, ctx.Height, config.CellSize, config.FrameThicknessCells, config.CreateGeneratorMachine().Reach(ctx));
    }
}
