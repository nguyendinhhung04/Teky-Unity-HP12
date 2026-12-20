using System.Collections.Generic;
using UnityEngine;

// Tìm đường bằng thuật toán A* trên lưới ô 1x1 (trùng với Grid của Tilemap đặt tại gốc 0,0).
public static class Pathfinder
{
    static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    static Vector2Int ToCell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
    static Vector3 ToWorld(Vector2Int c) => new Vector3(c.x + 0.5f, c.y + 0.5f);
    static int Distance(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    // Trả về danh sách tâm các ô cần đi qua.
    // Danh sách rỗng = đã ở cùng ô với đích. null = không tìm được đường.
    public static List<Vector3> FindPath(Vector3 from, Vector3 to, LayerMask obstacle, int maxNodes = 600)
    {
        Vector2Int start = ToCell(from), goal = ToCell(to);
        var open = new List<Vector2Int> { start };
        var cost = new Dictionary<Vector2Int, int> { [start] = 0 };
        var parent = new Dictionary<Vector2Int, Vector2Int>();

        while (open.Count > 0 && cost.Count < maxNodes)
        {
            // Lấy ô có (quãng đường đã đi + ước lượng còn lại) nhỏ nhất
            int best = 0;
            for (int i = 1; i < open.Count; i++)
                if (cost[open[i]] + Distance(open[i], goal) < cost[open[best]] + Distance(open[best], goal))
                    best = i;

            Vector2Int current = open[best];
            open.RemoveAt(best);

            if (current == goal)
            {
                var path = new List<Vector3>();
                for (var c = goal; c != start; c = parent[c]) path.Add(ToWorld(c));
                path.Reverse();
                return path;
            }

            foreach (var dir in Dirs)
            {
                Vector2Int next = current + dir;
                int newCost = cost[current] + 1;
                if (cost.TryGetValue(next, out int old) && old <= newCost) continue;
                if (next != goal && Physics2D.OverlapBox(ToWorld(next), Vector2.one * 0.8f, 0f, obstacle)) continue;

                cost[next] = newCost;
                parent[next] = current;
                open.Add(next);
            }
        }
        return null;
    }
}
