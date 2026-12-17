using System;
using System.Collections.Generic;

namespace PushParameters.Logic
{
    /// <summary>
    /// Revit-free breadth-first walk over a connection graph.
    /// Kept generic so it can be unit-tested without Revit.
    /// </summary>
    public static class RunWalker
    {
        /// <summary>
        /// Returns every node reachable from <paramref name="start"/> by walking only through
        /// nodes accepted by <paramref name="include"/>. The start node itself is not returned.
        /// Nodes rejected by <paramref name="include"/> are neither returned nor walked through.
        /// </summary>
        public static List<T> Walk<T>(T start, Func<T, IEnumerable<T>> neighbours, Func<T, bool> include)
            where T : notnull
        {
            var visited = new HashSet<T> { start };
            var queue = new Queue<T>();
            queue.Enqueue(start);
            var result = new List<T>();

            while (queue.Count > 0)
            {
                T current = queue.Dequeue();
                foreach (T next in neighbours(current))
                {
                    if (!visited.Add(next)) continue;     // already seen (handles loops)
                    if (!include(next)) continue;         // stop at other categories
                    result.Add(next);
                    queue.Enqueue(next);
                }
            }
            return result;
        }
    }
}
