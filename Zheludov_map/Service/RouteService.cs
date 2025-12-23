using Microsoft.EntityFrameworkCore;
using Zheludov_map.Data;
using Zheludov_map.Domain.Entities;


namespace Zheludov_map.Service;

public class RouteService
{
    private readonly AppDbContext _db;
    public RouteService(AppDbContext db) => _db = db;

    public async Task<RouteResult> FindPathByCodes(string fromCodeRaw, string toCodeRaw)
    {
        var fromCode = Room.Normalize(fromCodeRaw);
        var toCode = Room.Normalize(toCodeRaw);

        var rooms = await _db.Rooms
            .Include(r => r.Building)
            .Include(r => r.EntranceNode)
                .ThenInclude(n => n.Building)
            .ToListAsync();

        var nodes = await _db.Nodes
            .Include(n => n.Building)
            .ToListAsync();

        var conns = await _db.Connections.ToListAsync();


        var from = rooms.SingleOrDefault(r => r.Code == fromCode)
            ?? throw new ArgumentException($"Не найдена аудитория: {fromCode}");
        var to = rooms.SingleOrDefault(r => r.Code == toCode)
            ?? throw new ArgumentException($"Не найдена аудитория: {toCode}");

        // граф: id -> список (toId, cost)
        var adj = new Dictionary<int, List<(int toId, double cost)>>();

        void AddEdge(int a, int b, double cost)
        {
            if (!adj.TryGetValue(a, out var list))
                adj[a] = list = new List<(int, double)>();
            list.Add((b, cost));
        }

        foreach (var c in conns)
        {
            var cost = c.EffectiveCost();
            AddEdge(c.FromNodeId, c.ToNodeId, cost);
            if (c.Bidirectional)
                AddEdge(c.ToNodeId, c.FromNodeId, cost);
        }


        var nodeById = nodes.ToDictionary(n => n.Id);

        double Heuristic(int aId, int bId)
        {
            var ra = nodeById[aId].GetWorldPoint();
            var rb = nodeById[bId].GetWorldPoint();
            var dx = ra.x - rb.x;
            var dy = ra.y - rb.y;
            var dz = ra.z - rb.z;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }


        var start = from.EntranceNodeId;
        var goal = to.EntranceNodeId;


        var open = new PriorityQueue<int, double>();
        open.Enqueue(start, 0);

        var cameFrom = new Dictionary<int, int>();
        var gScore = new Dictionary<int, double> { [start] = 0 };
        var fScore = new Dictionary<int, double> { [start] = Heuristic(start, goal) };

        while (open.Count > 0)
        {
            var current = open.Dequeue();

            if (current == goal)
            {
                var pathIds = Reconstruct(cameFrom, current);
                var pathLabels = pathIds
                    .Select(id => nodeById[id].Label ?? $"Node {id}")
                    .ToList();

                return new RouteResult(pathLabels, gScore[goal]);
            }


            if (!adj.TryGetValue(current, out var neighbors))
                continue;

            foreach (var (next, stepCost) in neighbors)
            {
                var tentative = gScore[current] + stepCost;

                if (!gScore.TryGetValue(next, out var old) || tentative < old)
                {
                    cameFrom[next] = current;
                    gScore[next] = tentative;

                    var f = tentative + Heuristic(next, goal);
                    fScore[next] = f;

                    open.Enqueue(next, f);
                }
            }
        }

        throw new InvalidOperationException("Маршрут не найден (нет связности графа).");
    }

    private static List<int> Reconstruct(Dictionary<int, int> cameFrom, int current)
    {
        var path = new List<int> { current };
        while (cameFrom.TryGetValue(current, out var prev))
        {
            current = prev;
            path.Add(current);
        }
        path.Reverse();
        return path;
    }
}

public record RouteResult(List<string> Path, double TotalCost);
