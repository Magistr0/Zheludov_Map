using Zheludov_map.Domain.Entities;

namespace Zheludov_map.Domain.Entities;


public enum NodeType
{
    Corridor = 0,   // точка в коридоре
    RoomDoor = 1,   // точка перед входом в аудиторию
    Stairs = 2,     // лестница (на конкретном этаже)
    Elevator = 3,   // лифт (на конкретном этаже)
    Outdoor = 4,    // точка на улице
    Entrance = 5    // вход в корпус 
}

public class Node
{
    public int Id { get; set; }

    public int BuildingId { get; set; }
    public Building? Building { get; set; }

    public int Floor { get; set; }

    public double LocalX { get; set; }
    public double LocalY { get; set; }

    public NodeType Type { get; set; }
    public string? Label { get; set; }

    // бизнес-логика: мировые координаты для эвристики A*
    public (double x, double y, double z) GetWorldPoint()
    {
        var bx = Building?.CenterX ?? 0;
        var by = Building?.CenterY ?? 0;
        return (bx + LocalX, by + LocalY, Floor);
    }

    public double HeuristicTo(Node other)
    {
        var a = GetWorldPoint();
        var b = other.GetWorldPoint();
        var dx = a.x - b.x;
        var dy = a.y - b.y;
        var dz = a.z - b.z;
        return Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }
}
