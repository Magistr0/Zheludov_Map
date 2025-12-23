using System.Text.Json;

namespace Zheludov_map.Domain.Entities;

public class RouteQuery
{
    public int Id { get; set; }

    public string FromCode { get; set; } = "";
    public string ToCode { get; set; } = "";

    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;

    public bool Success { get; set; }
    public double? TotalCost { get; set; }
    public string? PathText { get; set; }
    public string? PathJson { get; set; }

    public string? ErrorMessage { get; set; }
    public void MarkSuccess(IEnumerable<string> path, double totalCost)
    {
        Success = true;
        TotalCost = totalCost;
        ErrorMessage = null;

        var list = path.ToList();
        PathText = string.Join(" -> ", list);
        PathJson = JsonSerializer.Serialize(list);
    }

    public void MarkFailure(string error)
    {
        Success = false;
        TotalCost = null;
        PathText = null;
        PathJson = null;
        ErrorMessage = error;
    }
}
