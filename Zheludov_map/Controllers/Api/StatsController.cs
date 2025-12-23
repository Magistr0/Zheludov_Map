using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zheludov_map.Data;
using Zheludov_map.Domain.Entities;

namespace Zheludov_map.Controllers.Api;

//LINQ
[ApiController]
[Route("api/[controller]")]
public class StatsController : ControllerBase
{
    private readonly AppDbContext _db;
    public StatsController(AppDbContext db) => _db = db;
    // GET /api/stats/rooms-with-buildings?buildingId=1
    [HttpGet("rooms-with-buildings")]
    public async Task<ActionResult<List<RoomWithBuildingDto>>> RoomsWithBuildings([FromQuery] int? buildingId)
    {
        var query = _db.Rooms.AsNoTracking();

        if (buildingId is not null)
            query = query.Where(r => r.BuildingId == buildingId.Value);

        var items = await query
            .OrderBy(r => r.Code)
            .Select(r => new RoomWithBuildingDto(
                r.Id,
                r.Code,
                r.Floor,
                r.BuildingId,
                r.Building!.Name,
                r.EntranceNodeId,
                r.EntranceNode!.Label,
                r.EntranceNode!.Type
            ))
            .ToListAsync();

        return Ok(items);
    }

    // 2) Building + Room + Node + Connection (агрегации)
    // GET /api/stats/buildings-summary
    [HttpGet("buildings-summary")]
    public async Task<ActionResult<List<BuildingSummaryDto>>> BuildingsSummary()
    {
        var roomsAgg = _db.Rooms.AsNoTracking()
            .GroupBy(r => r.BuildingId)
            .Select(g => new
            {
                BuildingId = g.Key,
                RoomsCount = g.Count(),
                FloorsCount = g.Select(x => x.Floor).Distinct().Count()
            });

        var nodesAgg = _db.Nodes.AsNoTracking()
            .GroupBy(n => n.BuildingId)
            .Select(g => new { BuildingId = g.Key, NodesCount = g.Count() });

        var connFrom = from c in _db.Connections.AsNoTracking()
                       join n in _db.Nodes.AsNoTracking() on c.FromNodeId equals n.Id
                       select new { BuildingId = n.BuildingId, ConnectionId = c.Id };

        var connTo = from c in _db.Connections.AsNoTracking()
                     join n in _db.Nodes.AsNoTracking() on c.ToNodeId equals n.Id
                     select new { BuildingId = n.BuildingId, ConnectionId = c.Id };

        var connsAgg = connFrom
            .Union(connTo)
            .GroupBy(x => x.BuildingId)
            .Select(g => new { BuildingId = g.Key, ConnectionsCount = g.Select(x => x.ConnectionId).Distinct().Count() });

        var items = await _db.Buildings.AsNoTracking()
            .OrderBy(b => b.Id)
            .Select(b => new BuildingSummaryDto(
                b.Id,
                b.Name,
                roomsAgg.Where(x => x.BuildingId == b.Id).Select(x => (int?)x.RoomsCount).FirstOrDefault() ?? 0,
                nodesAgg.Where(x => x.BuildingId == b.Id).Select(x => (int?)x.NodesCount).FirstOrDefault() ?? 0,
                connsAgg.Where(x => x.BuildingId == b.Id).Select(x => (int?)x.ConnectionsCount).FirstOrDefault() ?? 0,
                roomsAgg.Where(x => x.BuildingId == b.Id).Select(x => (int?)x.FloorsCount).FirstOrDefault() ?? 0
            ))
            .ToListAsync();

        return Ok(items);
    }

    // 3) Connection + Node + Building (только Outdoor, между корпусами)
    // GET /api/stats/outdoor-connections
    [HttpGet("outdoor-connections")]
    public async Task<ActionResult<List<OutdoorConnectionDto>>> OutdoorConnections()
    {
        var items = await (
            from c in _db.Connections.AsNoTracking()
            where c.Type == ConnectionType.Outdoor
            join nf in _db.Nodes.AsNoTracking() on c.FromNodeId equals nf.Id
            join nt in _db.Nodes.AsNoTracking() on c.ToNodeId equals nt.Id
            join bf in _db.Buildings.AsNoTracking() on nf.BuildingId equals bf.Id
            join bt in _db.Buildings.AsNoTracking() on nt.BuildingId equals bt.Id
            orderby c.Id
            select new OutdoorConnectionDto(
                c.Id,
                c.FromNodeId,
                c.ToNodeId,
                bf.Name,
                bt.Name,
                c.Cost,
                c.Bidirectional
            )
        ).ToListAsync();

        return Ok(items);
    }

    // 4) Room + Connection (степень двери = сколько ребер у EntranceNode)
    // GET /api/stats/rooms-on-floor?buildingId=1&floor=2
    [HttpGet("rooms-on-floor")]
    public async Task<ActionResult<List<RoomOnFloorDto>>> RoomsOnFloor([FromQuery] int buildingId, [FromQuery] int floor)
    {
        if (buildingId <= 0 || floor <= 0)
            return BadRequest(new { message = "buildingId и floor должны быть > 0." });

        var items = await _db.Rooms.AsNoTracking()
            .Where(r => r.BuildingId == buildingId && r.Floor == floor)
            .OrderBy(r => r.Code)
            .Select(r => new RoomOnFloorDto(
                r.Id,
                r.Code,
                r.EntranceNodeId,
                _db.Connections.AsNoTracking().Count(c => c.FromNodeId == r.EntranceNodeId || c.ToNodeId == r.EntranceNodeId)
            ))
            .ToListAsync();

        return Ok(items);
    }
}

public record RoomWithBuildingDto(
    int RoomId,
    string Code,
    int Floor,
    int BuildingId,
    string BuildingName,
    int EntranceNodeId,
    string? EntranceNodeLabel,
    NodeType EntranceNodeType);

public record BuildingSummaryDto(
    int BuildingId,
    string BuildingName,
    int RoomsCount,
    int NodesCount,
    int ConnectionsCount,
    int FloorsCount);

public record OutdoorConnectionDto(
    int ConnectionId,
    int FromNodeId,
    int ToNodeId,
    string FromBuilding,
    string ToBuilding,
    double Cost,
    bool Bidirectional);

public record RoomOnFloorDto(
    int RoomId,
    string Code,
    int EntranceNodeId,
    int ConnectionDegree);
