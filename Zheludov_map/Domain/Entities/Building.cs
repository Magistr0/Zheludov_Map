using System.ComponentModel.DataAnnotations;

namespace Zheludov_map.Domain.Entities;

public class Building
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = "";

    // Для эвристики A*: центр корпуса на условной плоскости
    public double CenterX { get; set; }
    public double CenterY { get; set; }

    public List<Room> Rooms { get; set; } = new();

    // бизнес-логика: получить комнаты по этажу
    public IEnumerable<Room> RoomsOnFloor(int floor) =>
        Rooms.Where(r => r.Floor == floor);

    public Room AddRoom(Room room)
    {
        Rooms.Add(room);
        return room;
    }
}
