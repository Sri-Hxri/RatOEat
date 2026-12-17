using System.Collections.Generic;
using UnityEngine;

namespace RatOEat
{
    /// <summary>Walkability grid + A* used by cats and for picking spawn spots.</summary>
    public class NavGrid
    {
        public readonly int W, H;
        public readonly float Cell;
        public readonly Vector2 Origin;
        readonly bool[] walk;
        public readonly List<Vector2> FreeCells = new List<Vector2>();

        public NavGrid(Vector2 min, Vector2 size, float cell, float clearance, int blockMask)
        {
            Cell = cell; Origin = min;
            W = Mathf.CeilToInt(size.x / cell); H = Mathf.CeilToInt(size.y / cell);
            walk = new bool[W * H];
            Physics2D.SyncTransforms();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var c = CellCenter(x, y);
                    bool ok = Physics2D.OverlapCircle(c, clearance, blockMask) == null;
                    walk[y * W + x] = ok;
                    if (ok) FreeCells.Add(c);
                }
        }

        public Vector2 CellCenter(int x, int y) => Origin + new Vector2((x + 0.5f) * Cell, (y + 0.5f) * Cell);
        public Vector2Int ToCell(Vector2 p) => new Vector2Int(Mathf.Clamp((int)((p.x - Origin.x) / Cell), 0, W - 1), Mathf.Clamp((int)((p.y - Origin.y) / Cell), 0, H - 1));
        public bool Walkable(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && walk[y * W + x];
        public bool Walkable(Vector2 p) { var c = ToCell(p); return Walkable(c.x, c.y); }

        public Vector2Int Nearest(Vector2 p)
        {
            var c = ToCell(p);
            if (Walkable(c.x, c.y)) return c;
            for (int r = 1; r < 12; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                        if ((Mathf.Abs(dx) == r || Mathf.Abs(dy) == r) && Walkable(c.x + dx, c.y + dy)) return new Vector2Int(c.x + dx, c.y + dy);
            return c;
        }

        public Vector2 RandomFree(System.Func<Vector2, bool> accept, int tries = 200)
        {
            if (FreeCells.Count == 0) return Vector2.zero;
            for (int i = 0; i < tries; i++)
            {
                var p = FreeCells[Random.Range(0, FreeCells.Count)];
                if (accept == null || accept(p)) return p + Random.insideUnitCircle * Cell * 0.3f;
            }
            return FreeCells[Random.Range(0, FreeCells.Count)];
        }

        public bool TryRandomFree(System.Func<Vector2, bool> accept, int tries, out Vector2 result)
        {
            result = Vector2.zero;
            if (FreeCells.Count == 0) return false;
            for (int i = 0; i < tries; i++)
            {
                var p = FreeCells[Random.Range(0, FreeCells.Count)];
                if (accept(p)) { result = p + Random.insideUnitCircle * Cell * 0.3f; return true; }
            }
            return false;
        }

        // ------------------------------------------------------------------ A*
        float[] g; int[] parent; int[] stamp; int stampId;
        readonly List<int> heap = new List<int>();
        float[] f;

        public bool FindPath(Vector2 from, Vector2 to, List<Vector2> result, float smoothRadius, int losMask)
        {
            result.Clear();
            int n = W * H;
            if (g == null) { g = new float[n]; f = new float[n]; parent = new int[n]; stamp = new int[n]; }
            stampId++;
            var s = Nearest(from); var t = Nearest(to);
            int si = s.y * W + s.x, ti = t.y * W + t.x;
            heap.Clear();
            g[si] = 0; f[si] = H2(s, t); parent[si] = -1; stamp[si] = stampId; Push(si);
            var closed = new HashSet<int>();
            int found = -1, iter = 0;
            while (heap.Count > 0 && iter++ < 20000)
            {
                int cur = Pop();
                if (cur == ti) { found = cur; break; }
                if (!closed.Add(cur)) continue;
                int cx = cur % W, cy = cur / W;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx, ny = cy + dy;
                        if (!Walkable(nx, ny)) continue;
                        if (dx != 0 && dy != 0 && (!Walkable(cx + dx, cy) || !Walkable(cx, cy + dy))) continue;
                        int ni = ny * W + nx;
                        if (closed.Contains(ni)) continue;
                        float ng = g[cur] + ((dx != 0 && dy != 0) ? 1.4142f : 1f);
                        if (stamp[ni] != stampId || ng < g[ni])
                        {
                            stamp[ni] = stampId; g[ni] = ng; parent[ni] = cur; f[ni] = ng + H2(new Vector2Int(nx, ny), t);
                            Push(ni);
                        }
                    }
            }
            if (found < 0) return false;
            var raw = new List<Vector2>();
            for (int c = found; c >= 0; c = parent[c]) raw.Add(CellCenter(c % W, c / W));
            raw.Reverse();
            if (raw.Count > 0) raw[raw.Count - 1] = to;
            // string pulling
            Vector2 anchor = from; int k = 0;
            while (k < raw.Count)
            {
                int far = k;
                for (int j = raw.Count - 1; j > k; j--)
                    if (!Physics2D.CircleCast(anchor, smoothRadius, raw[j] - anchor, Vector2.Distance(anchor, raw[j]), losMask)) { far = j; break; }
                result.Add(raw[far]); anchor = raw[far]; k = far + 1;
            }
            return true;
        }

        static float H2(Vector2Int a, Vector2Int b) { int dx = Mathf.Abs(a.x - b.x), dy = Mathf.Abs(a.y - b.y); return (dx + dy) + (1.4142f - 2f) * Mathf.Min(dx, dy); }

        void Push(int i)
        {
            heap.Add(i); int c = heap.Count - 1;
            while (c > 0) { int p = (c - 1) / 2; if (f[heap[p]] <= f[heap[c]]) break; (heap[p], heap[c]) = (heap[c], heap[p]); c = p; }
        }
        int Pop()
        {
            int top = heap[0]; int last = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1);
            if (heap.Count > 0)
            {
                heap[0] = last; int c = 0;
                while (true)
                {
                    int l = 2 * c + 1, r = l + 1, m = c;
                    if (l < heap.Count && f[heap[l]] < f[heap[m]]) m = l;
                    if (r < heap.Count && f[heap[r]] < f[heap[m]]) m = r;
                    if (m == c) break; (heap[m], heap[c]) = (heap[c], heap[m]); c = m;
                }
            }
            return top;
        }
    }
}
