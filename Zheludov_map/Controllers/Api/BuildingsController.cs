using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zheludov_map.Data;
using Zheludov_map.Domain.Entities;

namespace Zheludov_map.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class BuildingsController : ControllerBase
{
    private readonly AppDbContext _db;
    public BuildingsController(AppDbContext db) => _db = db;

    // GET /api/buildings
    [HttpGet]
    public async Task<ActionResult<List<BuildingDto>>> GetAll()
    {
        var items = await _db.Buildings.AsNoTracking()
            .OrderBy(b => b.Id)
            .Select(b => new BuildingDto(b.Id, b.Name, b.CenterX, b.CenterY))
            .ToListAsync();

        return Ok(items);
    }

    // GET /api/buildings/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<BuildingDto>> GetById(int id)
    {
        var item = await _db.Buildings.AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new BuildingDto(b.Id, b.Name, b.CenterX, b.CenterY))
            .SingleOrDefaultAsync();

        return item is null ? NotFound() : Ok(item);
    }

    // POST /api/buildings
    [HttpPost]
    public async Task<ActionResult<BuildingDto>> Create([FromBody] BuildingUpsertDto dto)
    {
        if (dto is null)
            return BadRequest(new { message = "Тело запроса пустое." });

        var name = (dto.Name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { message = "Name обязателен." });

        var exists = await _db.Buildings.AsNoTracking().AnyAsync(b => b.Name == name);
        if (exists)
            return Conflict(new { message = $"Корпус с именем '{name}' уже существует." });

        var entity = new Building { Name = name, CenterX = dto.CenterX, CenterY = dto.CenterY };
        _db.Buildings.Add(entity);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, new BuildingDto(entity.Id, entity.Name, entity.CenterX, entity.CenterY));
    }

    // PUT /api/buildings/5
    [HttpPut("{id:int}")]
    public async Task<ActionResult<BuildingDto>> Update(int id, [FromBody] BuildingUpsertDto dto)
    {
        var entity = await _db.Buildings.SingleOrDefaultAsync(b => b.Id == id);
        if (entity is null)
            return NotFound();

        if (dto is null)
            return BadRequest(new { message = "Тело запроса пустое." });

        var name = (dto.Name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { message = "Name обязателен." });

        var exists = await _db.Buildings.AsNoTracking().AnyAsync(b => b.Name == name && b.Id != id);
        if (exists)
            return Conflict(new { message = $"Корпус с именем '{name}' уже существует." });

        entity.Name = name;
        entity.CenterX = dto.CenterX;
        entity.CenterY = dto.CenterY;
        await _db.SaveChangesAsync();

        return Ok(new BuildingDto(entity.Id, entity.Name, entity.CenterX, entity.CenterY));
    }

    // DELETE /api/buildings/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _db.Buildings.SingleOrDefaultAsync(b => b.Id == id);
        if (entity is null)
            return NotFound();

        _db.Buildings.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

public record BuildingUpsertDto(string Name, double CenterX, double CenterY);

public record BuildingDto(int Id, string Name, double CenterX, double CenterY);
