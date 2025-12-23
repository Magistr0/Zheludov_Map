using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zheludov_map.Data;
using Zheludov_map.Domain.Entities;

namespace Zheludov_map.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class RoomsController : ControllerBase
{
    private readonly AppDbContext _db;
    public RoomsController(AppDbContext db) => _db = db;

    // GET /api/rooms?buildingId=1&floor=2&q=203
    [HttpGet]
    public async Task<ActionResult<List<RoomListDto>>> GetAll(
        [FromQuery] int? buildingId,
        [FromQuery] int? floor,
        [FromQuery] string? q)
    {
        var query = _db.Rooms.AsNoTracking();

        if (buildingId is not null)
            query = query.Where(r => r.BuildingId == buildingId.Value);

        if (floor is not null)
            query = query.Where(r => r.Floor == floor.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = Room.Normalize(q);
            query = query.Where(r => r.Code.Contains(term));
        }

        var items = await query
            .OrderBy(r => r.Code)
            .Select(r => new RoomListDto(
                r.Id,
                r.Code,
                r.BuildingId,
                r.Building!.Name,
                r.Floor,
                r.EntranceNodeId,
                r.EntranceNode!.Label,
                r.LocalX,
                r.LocalY
            ))
            .ToListAsync();

        return Ok(items);
    }

    // GET /api/rooms/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RoomDetailsDto>> GetById(int id)
    {
        var room = await _db.Rooms.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RoomDetailsDto(
                r.Id,
                r.Code,
                r.BuildingId,
                r.Building!.Name,
                r.Floor,
                r.EntranceNodeId,
                r.EntranceNode!.Label,
                r.LocalX,
                r.LocalY
            ))
            .SingleOrDefaultAsync();

        return room is null ? NotFound() : Ok(room);
    }

    // GET /api/rooms/by-code/203
    [HttpGet("by-code/{code}")]
    public async Task<ActionResult<RoomDetailsDto>> GetByCode(string code)
    {
        var norm = Room.Normalize(code);

        var room = await _db.Rooms.AsNoTracking()
            .Where(r => r.Code == norm)
            .Select(r => new RoomDetailsDto(
                r.Id,
                r.Code,
                r.BuildingId,
                r.Building!.Name,
                r.Floor,
                r.EntranceNodeId,
                r.EntranceNode!.Label,
                r.LocalX,
                r.LocalY
            ))
            .SingleOrDefaultAsync();

        return room is null ? NotFound() : Ok(room);
    }

    // POST /api/rooms
    [HttpPost]
    public async Task<ActionResult<RoomDetailsDto>> Create([FromBody] RoomUpsertDto dto)
    {
        var (isOk, error, normalizedCode, buildingId, floor) = await ValidateAndResolveRoomFields(dto);
        if (!isOk)
            return BadRequest(new { message = error });

        var exists = await _db.Rooms.AsNoTracking().AnyAsync(r => r.Code == normalizedCode);
        if (exists)
            return Conflict(new { message = $"Аудитория с кодом '{normalizedCode}' уже существует." });

        var room = new Room
        {
            Code = normalizedCode,
            BuildingId = buildingId,
            Floor = floor,
            EntranceNodeId = dto.EntranceNodeId,
            LocalX = dto.LocalX,
            LocalY = dto.LocalY
        };

        _db.Rooms.Add(room);
        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = room.Id },
            await _db.Rooms.AsNoTracking()
                .Where(r => r.Id == room.Id)
                .Select(r => new RoomDetailsDto(
                    r.Id,
                    r.Code,
                    r.BuildingId,
                    r.Building!.Name,
                    r.Floor,
                    r.EntranceNodeId,
                    r.EntranceNode!.Label,
                    r.LocalX,
                    r.LocalY
                ))
                .SingleAsync());
    }

    // PUT /api/rooms/5
    [HttpPut("{id:int}")]
    public async Task<ActionResult<RoomDetailsDto>> Update(int id, [FromBody] RoomUpsertDto dto)
    {
        var room = await _db.Rooms.SingleOrDefaultAsync(r => r.Id == id);
        if (room is null)
            return NotFound();

        var (isOk, error, normalizedCode, buildingId, floor) = await ValidateAndResolveRoomFields(dto);
        if (!isOk)
            return BadRequest(new { message = error });

        if (!string.Equals(room.Code, normalizedCode, StringComparison.Ordinal))
        {
            var exists = await _db.Rooms.AsNoTracking().AnyAsync(r => r.Code == normalizedCode && r.Id != id);
            if (exists)
                return Conflict(new { message = $"Аудитория с кодом '{normalizedCode}' уже существует." });
        }

        room.Code = normalizedCode;
        room.BuildingId = buildingId;
        room.Floor = floor;
        room.EntranceNodeId = dto.EntranceNodeId;
        room.LocalX = dto.LocalX;
        room.LocalY = dto.LocalY;

        await _db.SaveChangesAsync();

        var result = await _db.Rooms.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RoomDetailsDto(
                r.Id,
                r.Code,
                r.BuildingId,
                r.Building!.Name,
                r.Floor,
                r.EntranceNodeId,
                r.EntranceNode!.Label,
                r.LocalX,
                r.LocalY
            ))
            .SingleAsync();

        return Ok(result);
    }

    // DELETE /api/rooms/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await _db.Rooms.SingleOrDefaultAsync(r => r.Id == id);
        if (room is null)
            return NotFound();

        _db.Rooms.Remove(room);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<(bool ok, string? error, string normalizedCode, int buildingId, int floor)>
        ValidateAndResolveRoomFields(RoomUpsertDto dto)
    {
        if (dto is null)
            return (false, "Тело запроса пустое.", "", 0, 0);

        var code = Room.Normalize(dto.Code);
        if (string.IsNullOrWhiteSpace(code))
            return (false, "Code обязателен. Пример: 203, 1203.", "", 0, 0);

        int resolvedBuildingId = dto.BuildingId;
        int resolvedFloor = dto.Floor;

        // Если BuildingId/Floor не передали — пробуем восстановить из кода.
        if (resolvedBuildingId <= 0 || resolvedFloor <= 0)
        {
            try
            {
                var (buildingNumber, floor) = Room.ParseCode(code);
                if (resolvedFloor <= 0) resolvedFloor = floor;

                if (resolvedBuildingId <= 0)
                {
                    var b = await _db.Buildings.AsNoTracking()
                        .FirstOrDefaultAsync(x => EF.Functions.Like(x.Name, $"Корпус {buildingNumber}%")
                                              || x.Name.Contains($"Корпус {buildingNumber}"));
                    if (b is null)
                        return (false, $"Не найден корпус для кода '{code}'. Добавь BuildingId явно или создай корпус {buildingNumber}.", "", 0, 0);
                    resolvedBuildingId = b.Id;
                }
            }
            catch (Exception ex)
            {
                return (false, ex.Message, "", 0, 0);
            }
        }

        if (resolvedBuildingId <= 0)
            return (false, "BuildingId должен быть > 0.", "", 0, 0);

        if (resolvedFloor <= 0)
            return (false, "Floor должен быть > 0.", "", 0, 0);

        var buildingExists = await _db.Buildings.AsNoTracking().AnyAsync(b => b.Id == resolvedBuildingId);
        if (!buildingExists)
            return (false, $"Корпус (BuildingId={resolvedBuildingId}) не найден.", "", 0, 0);

        var node = await _db.Nodes.AsNoTracking().SingleOrDefaultAsync(n => n.Id == dto.EntranceNodeId);
        if (node is null)
            return (false, $"Узел входа (EntranceNodeId={dto.EntranceNodeId}) не найден.", "", 0, 0);

        if (node.BuildingId != resolvedBuildingId)
            return (false, "EntranceNodeId принадлежит другому корпусу. Должны совпадать BuildingId у комнаты и у узла.", "", 0, 0);

        if (node.Type is not (NodeType.RoomDoor or NodeType.Entrance))
            return (false, "EntranceNodeId должен указывать на узел типа RoomDoor или Entrance.", "", 0, 0);

        return (true, null, code, resolvedBuildingId, resolvedFloor);
    }
}

public record RoomUpsertDto(
    string Code,
    int EntranceNodeId,
    int BuildingId,
    int Floor,
    double LocalX,
    double LocalY);

public record RoomListDto(
    int Id,
    string Code,
    int BuildingId,
    string BuildingName,
    int Floor,
    int EntranceNodeId,
    string? EntranceNodeLabel,
    double LocalX,
    double LocalY);

public record RoomDetailsDto(
    int Id,
    string Code,
    int BuildingId,
    string BuildingName,
    int Floor,
    int EntranceNodeId,
    string? EntranceNodeLabel,
    double LocalX,
    double LocalY);
