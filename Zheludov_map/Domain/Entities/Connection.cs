namespace Zheludov_map.Domain.Entities;

public enum ConnectionType
{
    Corridor = 0,
    Stairs = 1,
    Elevator = 2,
    Outdoor = 3
}

public class Connection
{
    public int Id { get; set; }

    public int FromNodeId { get; set; }
    public Node? FromNode { get; set; }

    public int ToNodeId { get; set; }
    public Node? ToNode { get; set; }

    public ConnectionType Type { get; set; }

    public double Cost { get; set; } = 1;
    public bool Bidirectional { get; set; } = true;

    public double EffectiveCost() =>
        Type == ConnectionType.Stairs ? Cost * 1.2 : Cost;
}
