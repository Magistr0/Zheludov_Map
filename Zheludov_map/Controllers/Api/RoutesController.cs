using Microsoft.AspNetCore.Mvc;
using Zheludov_map.Data;
using Zheludov_map.Domain.Entities;
using Zheludov_map.Service;

namespace Zheludov_map.Controllers.Api;

[ApiController]
[Route("api/[controller]")]
public class RoutesController : ControllerBase
{
    private readonly RouteService _routeService;
    private readonly AppDbContext _db;

    public RoutesController(RouteService routeService, AppDbContext db)
    {
        _routeService = routeService;
        _db = db;
    }

    // GET /api/routes/path?from=203&to=1207
    [HttpGet("path")]
    public async Task<IActionResult> GetPath([FromQuery] string from, [FromQuery] string to)
    {
        var normFrom = Room.Normalize(from);
        var normTo = Room.Normalize(to);

        try
        {
            
            var result = await _routeService.FindPathByCodes(normFrom, normTo);

            
            var log = new RouteQuery
            {
                FromCode = normFrom,
                ToCode = normTo,
                RequestedAtUtc = DateTime.UtcNow
            };
            log.MarkSuccess(result.Path, result.TotalCost);

            _db.RouteQueries.Add(log);
            await _db.SaveChangesAsync();

            
            return Ok(result);
        }
        catch (Exception ex)
        {
            
            return BadRequest(new { message = ex.Message });
        }
    }
}

