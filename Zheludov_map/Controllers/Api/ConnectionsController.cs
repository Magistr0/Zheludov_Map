using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zheludov_map.Data;
using Zheludov_map.Domain.Entities;

namespace Zheludov_map.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class ConnectionsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ConnectionsController(AppDbContext db) => _db = db;

    // GET /api/connections?type=Outdoor&buildingId=1
    [HttpGet]
    public async Task<ActionResult<List<ConnectionListDto>>> GetAll(
        [FromQuery] ConnectionType? type,
        [FromQuery] int? buildingId)
    {
        var query = _db.Connections.AsNoTracking();

        if (type is not null)
            query = query.Where(c => c.Type == type.Value);

        if (buildingId is not null)
        {
            // фильтруем по корпусу через узлы (LINQ + подзапрос)
            var nodesInBuilding = _db.Nodes.AsNoTracking()
                .Where(n => n.BuildingId == buildingId.Value)
                .Select(n => n.Id);

            query = query.Where(c => nodesInBuilding.Contains(c.FromNodeId) || nodesInBuilding.Contains(c.ToNodeId));
        }

        var items = await query
            .OrderBy(c => c.Id)
            .Select(c => new ConnectionListDto(
                c.Id,
                c.FromNodeId,
                c.ToNodeId,
                c.Type,
                c.Cost,
                c.Bidirectional,
                c.Type == ConnectionType.Stairs ? c.Cost * 1.2 : c.Cost
            ))
            .ToListAsync();

        return Ok(items);
    }

    // GET /api/connections/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ConnectionDetailsDto>> GetById(int id)
    {
        var conn = await _db.Connections.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new ConnectionDetailsDto(
                c.Id,
                c.FromNodeId,
                c.ToNodeId,
                c.Type,
                c.Cost,
                c.Bidirectional,
                c.Type == ConnectionType.Stairs ? c.Cost * 1.2 : c.Cost
            ))
            .SingleOrDefaultAsync();

        return conn is null ? NotFound() : Ok(conn);
    }

    // POST /api/connections
    [HttpPost]
    public async Task<ActionResult<ConnectionDetailsDto>> Create([FromBody] ConnectionUpsertDto dto)
    {
        var (ok, error) = await Validate(dto);
        if (!ok)
            return BadRequest(new { message = error });

        var conn = new Connection
        {
            FromNodeId = dto.FromNodeId,
            ToNodeId = dto.ToNodeId,
            Type = dto.Type,
            Cost = dto.Cost,
            Bidirectional = dto.Bidirectional
        };

        _db.Connections.Add(conn);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = conn.Id }, new ConnectionDetailsDto(
            conn.Id,
            conn.FromNodeId,
            conn.ToNodeId,
            conn.Type,
            conn.Cost,
            conn.Bidirectional,
            conn.EffectiveCost()
        ));
    }

    // PUT /api/connections/5
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ConnectionDetailsDto>> Update(int id, [FromBody] ConnectionUpsertDto dto)
    {
        var conn = await _db.Connections.SingleOrDefaultAsync(c => c.Id == id);
        if (conn is null)
            return NotFound();

        var (ok, error) = await Validate(dto);
        if (!ok)
            return BadRequest(new { message = error });

        conn.FromNodeId = dto.FromNodeId;
        conn.ToNodeId = dto.ToNodeId;
        conn.Type = dto.Type;
        conn.Cost = dto.Cost;
        conn.Bidirectional = dto.Bidirectional;

        await _db.SaveChangesAsync();

        return Ok(new ConnectionDetailsDto(
            conn.Id,
            conn.FromNodeId,
            conn.ToNodeId,
            conn.Type,
            conn.Cost,
            conn.Bidirectional,
            conn.EffectiveCost()
        ));
    }

    // DELETE /api/connections/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var conn = await _db.Connections.SingleOrDefaultAsync(c => c.Id == id);
        if (conn is null)
            return NotFound();

        _db.Connections.Remove(conn);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<(bool ok, string? error)> Validate(ConnectionUpsertDto dto)
    {
        if (dto is null)
            return (false, "Тело запроса пустое.");

        if (dto.FromNodeId <= 0 || dto.ToNodeId <= 0)
            return (false, "FromNodeId и ToNodeId должны быть > 0.");

        if (dto.FromNodeId == dto.ToNodeId)
            return (false, "FromNodeId и ToNodeId не должны совпадать.");

        if (dto.Cost <= 0)
            return (false, "Cost должен быть > 0.");

        var fromExists = await _db.Nodes.AsNoTracking().AnyAsync(n => n.Id == dto.FromNodeId);
        var toExists = await _db.Nodes.AsNoTracking().AnyAsync(n => n.Id == dto.ToNodeId);

        if (!fromExists)
            return (false, $"Узел FromNodeId={dto.FromNodeId} не найден.");
        if (!toExists)
            return (false, $"Узел ToNodeId={dto.ToNodeId} не найден.");

        return (true, null);
    }
}

public record ConnectionUpsertDto(
    int FromNodeId,
    int ToNodeId,
    ConnectionType Type,
    double Cost,
    bool Bidirectional);

public record ConnectionListDto(
    int Id,
    int FromNodeId,
    int ToNodeId,
    ConnectionType Type,
    double Cost,
    bool Bidirectional,
    double EffectiveCost);

public record ConnectionDetailsDto(
    int Id,
    int FromNodeId,
    int ToNodeId,
    ConnectionType Type,
    double Cost,
    bool Bidirectional,
    double EffectiveCost);
