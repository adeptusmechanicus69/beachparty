using System;
using System.Collections.Generic;

namespace Polymorph
{
    /// <summary>
    /// Undirected graph stored as an ADJACENCY LIST (List of neighbour lists).
    /// Used by the SUMMER TREE skill web: nodes are skills, edges are the lines between them.
    ///  - Neighbors(i)            O(deg)   which skills touch skill i
    ///  - ShortestPath(...)       O(V + E) breadth-first search from every owned skill at once
    /// </summary>
    public class Graph<T>
    {
        readonly List<T> nodes = new List<T>();
        readonly List<List<int>> adj = new List<List<int>>();

        public int Count => nodes.Count;
        public T this[int i] => nodes[i];
        public IReadOnlyList<int> Neighbors(int i) => adj[i];

        public int AddNode(T value)
        {
            nodes.Add(value);
            adj.Add(new List<int>());
            return nodes.Count - 1;
        }

        public void AddEdge(int a, int b)
        {
            if (a == b || adj[a].Contains(b)) return;
            adj[a].Add(b);
            adj[b].Add(a);
        }

        public bool HasEdge(int a, int b) => adj[a].Contains(b);

        /// <summary>
        /// Multi-source BFS: shortest chain of edges from ANY node in <paramref name="sources"/>
        /// to <paramref name="target"/>. Returns the nodes to walk through (excluding the source,
        /// including the target), or null if unreachable. BFS on an unweighted graph always finds
        /// the path with the fewest nodes = the fewest skills you must buy.
        /// </summary>
        public List<int> ShortestPath(ICollection<int> sources, int target)
        {
            if (sources.Contains(target)) return new List<int>();
            var prev = new int[nodes.Count];
            for (int i = 0; i < prev.Length; i++) prev[i] = -2;           // -2 = not visited
            var queue = new Queue<int>();
            foreach (var s in sources) { prev[s] = -1; queue.Enqueue(s); }  // -1 = start
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                foreach (int nb in adj[cur])
                {
                    if (prev[nb] != -2) continue;
                    prev[nb] = cur;
                    if (nb == target)
                    {
                        // walk back to a source, then reverse
                        var path = new List<int>();
                        for (int n = target; prev[n] != -1; n = prev[n]) path.Add(n);
                        path.Reverse();
                        return path;
                    }
                    queue.Enqueue(nb);
                }
            }
            return null;
        }

        /// <summary>BFS layer count from a start node (used to grow costs outward from the centre).</summary>
        public int[] Distances(int start)
        {
            var dist = new int[nodes.Count];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            var q = new Queue<int>();
            dist[start] = 0; q.Enqueue(start);
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                foreach (int nb in adj[c]) if (dist[nb] < 0) { dist[nb] = dist[c] + 1; q.Enqueue(nb); }
            }
            return dist;
        }
    }
}
