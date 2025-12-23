using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zheludov_map.Data;
using Zheludov_map.Domain.Entities;

namespace Zheludov_map.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class NodesController : ControllerBase
{
    private readonly AppDbContext _db;
    public NodesController(AppDbContext db) => _db = db;

    // GET /api/nodes?buildingId=1&floor=2&type=RoomDoor&q=203
    [HttpGet]
    public async Task<ActionResult<List<NodeListDto>>> GetAll(
        [FromQuery] int? buildingId,
        [FromQuery] int? floor,
        [FromQuery] NodeType? type,
        [FromQuery] string? q)
    {
        var query = _db.Nodes.AsNoTracking();

        if (buildingId is not null)
            query = query.Where(n => n.BuildingId == buildingId.Value);

        if (floor is not null)
            query = query.Where(n => n.Floor == floor.Value);

        if (type is not null)
            query = query.Where(n => n.Type == type.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            // label contains (case-insensitive for SQLite via Like)
            query = query.Where(n => n.Label != null && EF.Functions.Like(n.Label, $"%{term}%"));
        }

        var items = await query
            .OrderBy(n => n.BuildingId).ThenBy(n => n.Floor).ThenBy(n => n.Id)
            .Select(n => new NodeListDto(
                n.Id,
                n.BuildingId,
                n.Building!.Name,
                n.Floor,
                n.LocalX,
                n.LocalY,
                n.Type,
                n.Label
            ))
            .ToListAsync();

        return Ok(items);
    }

    // GET /api/nodes/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<NodeDetailsDto>> GetById(int id)
    {
        var node = await _db.Nodes.AsNoTracking()
            .Where(n => n.Id == id)
            .Select(n => new NodeDetailsDto(
                n.Id,
                n.BuildingId,
                n.Building!.Name,
                n.Floor,
                n.LocalX,
                n.LocalY,
                n.Type,
                n.Label
            ))
            .SingleOrDefaultAsync();

        return node is null ? NotFound() : Ok(node);
    }

    // POST /api/nodes
    [HttpPost]
    public async Task<ActionResult<NodeDetailsDto>> Create([FromBody] NodeUpsertDto dto)
    {
        var (ok, error) = await Validate(dto);
        if (!ok) return BadRequest(new { message = error });

        var node = new Node
        {
            BuildingId = dto.BuildingId,
            Floor = dto.Floor,
            LocalX = dto.LocalX,
            LocalY = dto.LocalY,
            Type = dto.Type,
            Label = string.IsNullOrWhiteSpace(dto.Label) ? null : dto.Label.Trim()
        };

        _db.Nodes.Add(node);
        await _db.SaveChangesAsync();

        var result = await _db.Nodes.AsNoTracking()
            .Where(n => n.Id == node.Id)
            .Select(n => new NodeDetailsDto(
                n.Id,
                n.BuildingId,
                n.Building!.Name,
                n.Floor,
                n.LocalX,
                n.LocalY,
                n.Type,
                n.Label
            ))
            .SingleAsync();

        return CreatedAtAction(nameof(GetById), new { id = node.Id }, result);
    }

    // PUT /api/nodes/5
    [HttpPut("{id:int}")]
    public async Task<ActionResult<NodeDetailsDto>> Update(int id, [FromBody] NodeUpsertDto dto)
    {
        var node = await _db.Nodes.SingleOrDefaultAsync(n => n.Id == id);
        if (node is null) return NotFound();

        var (ok, error) = await Validate(dto);
        if (!ok) return BadRequest(new { message = error });

        node.BuildingId = dto.BuildingId;
        node.Floor = dto.Floor;
        node.LocalX = dto.LocalX;
        node.LocalY = dto.LocalY;
        node.Type = dto.Type;
        node.Label = string.IsNullOrWhiteSpace(dto.Label) ? null : dto.Label.Trim();

        await _db.SaveChangesAsync();

        var result = await _db.Nodes.AsNoTracking()
            .Where(n => n.Id == id)
            .Select(n => new NodeDetailsDto(
                n.Id,
                n.BuildingId,
                n.Building!.Name,
                n.Floor,
                n.LocalX,
                n.LocalY,
                n.Type,
                n.Label
            ))
            .SingleAsync();

        return Ok(result);
    }

    // DELETE /api/nodes/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var node = await _db.Nodes.SingleOrDefaultAsync(n => n.Id == id);
        if (node is null) return NotFound();

        // Узел нельзя удалить, если на него ссылаются комнаты/соединения (у тебя Restrict в EF)
        var usedByRoom = await _db.Rooms.AsNoTracking().AnyAsync(r => r.EntranceNodeId == id);
        if (usedByRoom)
            return Conflict(new { message = "Нельзя удалить узел: на него ссылается Room.EntranceNodeId." });

        var usedByConn = await _db.Connections.AsNoTracking()
            .AnyAsync(c => c.FromNodeId == id || c.ToNodeId == id);
        if (usedByConn)
            return Conflict(new { message = "Нельзя удалить узел: на него ссылаются Connections (From/To)." });

        _db.Nodes.Remove(node);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<(bool ok, string? error)> Validate(NodeUpsertDto dto)
    {
        if (dto is null) return (false, "Тело запроса пустое.");

        if (dto.BuildingId <= 0) return (false, "BuildingId должен быть > 0.");
        if (dto.Floor <= 0) return (false, "Floor должен быть > 0.");

        var buildingExists = await _db.Buildings.AsNoTracking().AnyAsync(b => b.Id == dto.BuildingId);
        if (!buildingExists) return (false, $"Корпус (BuildingId={dto.BuildingId}) не найден.");

        // Координаты можно оставить любыми, но часто полезно хотя бы проверять NaN/Infinity:
        if (double.IsNaN(dto.LocalX) || double.IsInfinity(dto.LocalX) ||
            double.IsNaN(dto.LocalY) || double.IsInfinity(dto.LocalY))
            return (false, "LocalX/LocalY не должны быть NaN/Infinity.");

        return (true, null);
    }
}

public record NodeUpsertDto(
    int BuildingId,
    int Floor,
    double LocalX,
    double LocalY,
    NodeType Type,
    string? Label);

public record NodeListDto(
    int Id,
    int BuildingId,
    string BuildingName,
    int Floor,
    double LocalX,
    double LocalY,
    NodeType Type,
    string? Label);

public record NodeDetailsDto(
    int Id,
    int BuildingId,
    string BuildingName,
    int Floor,
    double LocalX,
    double LocalY,
    NodeType Type,
    string? Label);
