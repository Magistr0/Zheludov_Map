using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zheludov_map.Data;

namespace Zheludov_map.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class HistoryController : ControllerBase
{
    private readonly AppDbContext _db;
    public HistoryController(AppDbContext db) => _db = db;

    // GET /api/history?take=20
    [HttpGet]
    public async Task<ActionResult<List<RouteQueryDto>>> Get([FromQuery] int take = 20)
    {
        take = Math.Clamp(take, 1, 200);

        var items = await _db.RouteQueries.AsNoTracking()
            .OrderByDescending(x => x.RequestedAtUtc)
            .Take(take)
            .Select(x => new RouteQueryDto(
                x.Id,
                x.FromCode,
                x.ToCode,
                x.RequestedAtUtc,
                x.Success,
                x.TotalCost,
                x.PathText,
                x.ErrorMessage
            ))
            .ToListAsync();

        return Ok(items);
    }

    // DELETE /api/history/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.RouteQueries.SingleOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();

        _db.RouteQueries.Remove(item);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // DELETE /api/history/clear
    [HttpDelete("clear")]
    public async Task<IActionResult> Clear()
    {
        await _db.Database.ExecuteSqlRawAsync("DELETE FROM RouteQueries");
        return NoContent();
    }
}

public record RouteQueryDto(
    int Id,
    string FromCode,
    string ToCode,
    DateTime RequestedAtUtc,
    bool Success,
    double? TotalCost,
    string? PathText,
    string? ErrorMessage);
