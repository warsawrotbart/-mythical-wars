using System.Collections.Generic;
using UnityEngine;

namespace MythicalWars.Game
{
    // One world unit is a metre. The layout is traced from the 1536 by 576 plan.
    internal sealed class HamletPaths
    {
        const int W = 385, H = 193;
        readonly bool[] free = new bool[W * H];
        readonly int[] previous = new int[W * H];
        readonly float[] costs = new float[W * H];
        readonly SortedSet<(float score, int id)> open = new SortedSet<(float, int)>();
        static readonly int[] Steps = { -1, 1, W, -W, W+1, W-1, 1-W, -W-1 };
        internal static Vector3 At(float x, float y, float up = 0) => new Vector3(x / 20, up, -y / 12.32f);
        internal static float River(float y) => 1187 + 37 * Mathf.Sin((y - 314) / 78);
        static Vector3 Point(int i) => At(i % W * 4, i / W * 3);
        static int Index(Vector3 p) => Mathf.RoundToInt(p.x * 5) - W * Mathf.RoundToInt(p.z * 12.32f / 3);
        internal HamletPaths()
        {
            for (int i = 0; i < free.Length; i++)
            {
                int x = i % W * 4, y = i / W * 3;
                bool bridge = y >= 305 && y <= 343 && x >= 1080 && x <= 1296;
                bool dock = x >= 1060 && x <= 1156 && y >= 148 && y <= 164;
                free[i] = x > 14 && x < 1522 && y > 12 && y < 564 &&
                    (bridge || dock || Mathf.Abs(x - River(y)) > 76);
            }
        }

        internal void Block(float x, float y, float w, float h)
        {
            int left = Mathf.Max(0, Mathf.FloorToInt((x - w/2 - 5) / 4));
            int right = Mathf.Min(W-1, Mathf.CeilToInt((x + w/2 + 5) / 4));
            int top = Mathf.Max(0, Mathf.FloorToInt((y - h/2 - 3) / 3));
            int bottom = Mathf.Min(H-1, Mathf.CeilToInt((y + h/2 + 3) / 3));
            for (int j = top; j <= bottom; j++)
                for (int i = left; i <= right; i++) free[j*W+i] = false;
        }

        internal bool CanStand(Vector3 p)
        {
            int i = Index(p);
            return p.x >= 0 && p.x < 76.8f && i >= 0 && i < free.Length && free[i];
        }

        internal bool Clear(Vector3 a, Vector3 b)
        {
            int samples = Mathf.CeilToInt(Vector3.Distance(a,b) * 20);
            int last = Index(a);
            for (int j = 1; j <= samples; j++)
            {
                var point = Vector3.Lerp(a,b,(float)j/samples);
                if (!CanStand(point)) return false;
                int next = Index(point);
                if (last % W != next % W && last / W != next / W &&
                    (!free[last / W * W + next % W] || !free[next / W * W + last % W])) return false;
                last = next;
            }
            return true;
        }

        internal List<Vector3> Plan(Vector3 start, Vector3 target)
        {
            if (!CanStand(target) || !CanStand(start)) return null;
            int first = Index(start), end = Index(target);
            open.Clear();
            System.Array.Fill(costs, float.PositiveInfinity);
            costs[first] = 0;
            open.Add((0,first));
            while (open.Count != 0)
            {
                var entry = open.Min;
                open.Remove(entry);
                int a = entry.id;
                if (a == end)
                {
                    var path = new List<Vector3>();
                    for (int i = end; i != first; i = previous[i]) path.Add(Point(i));
                    path.Reverse();
                    var result = new List<Vector3>();
                    for (int i = 0; i < path.Count;)
                    {
                        int j = path.Count-1;
                        while (j > i && !Clear(start,path[j])) j--;
                        start = path[j];
                        result.Add(start);
                        i = j+1;
                    }
                    return result;
                }
                if (entry.score > costs[a] + Vector3.Distance(Point(a),Point(end)) + .0001f) continue;
                foreach (int d in Steps)
                {
                    int b = a+d;
                    if (!free[b]) continue;
                    if (a % W != b % W && a / W != b / W &&
                        (!free[a / W * W + b % W] || !free[b / W * W + a % W])) continue;
                    float g = costs[a] + Vector3.Distance(Point(a),Point(b));
                    if (g >= costs[b]) continue;
                    costs[b] = g;
                    previous[b] = a;
                    open.Add((g+Vector3.Distance(Point(b),Point(end)),b));
                }
            }
            return null;
        }
    }
}
