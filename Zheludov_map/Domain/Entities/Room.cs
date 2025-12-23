using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Zheludov_map.Domain.Entities;

public class Room
{
    public int Id { get; set; }

    // исходный код аудитории: "203", "1203", "2935" и т.п.
    [MaxLength(10)]
    public string Code { get; set; } = "";
    public int EntranceNodeId { get; set; }
    public Node? EntranceNode { get; set; }

    public int BuildingId { get; set; }
    public Building? Building { get; set; }

    public int Floor { get; set; }

    // Локальные координаты внутри корпуса (пока тестовые)
    public double LocalX { get; set; }
    public double LocalY { get; set; }

    // -------- бизнес-логика --------

    public static (int buildingNumber, int floor) ParseCode(string codeRaw)
    {
        var code = Normalize(codeRaw);

        if (!Regex.IsMatch(code, @"^\d{3,6}$"))
            throw new ArgumentException("Код аудитории должен быть числом (3-6 цифр). Пример: 203, 1203, 2935");

        // 1 корпус: без префикса корпуса => 3 цифры (условно)
        // 2 корпус: начинается с '1'
        // 3 корпус: начинается с '2'
        if (code.Length == 3)
        {
            int floor = int.Parse(code.Substring(0, 1));
            return (1, floor);
        }
        else
        {
            int prefix = int.Parse(code.Substring(0, 1)); // 1 или 2
            int buildingNumber = prefix + 1;              // 1->2 корпус, 2->3 корпус
            int floor = int.Parse(code.Substring(1, 1));
            return (buildingNumber, floor);
        }
    }

    public static string Normalize(string code) =>
        (code ?? "").Trim().Replace(" ", "");

    public (double x, double y, double z) GetWorldPoint()
    {
        if (EntranceNode is not null)
            return EntranceNode.GetWorldPoint();

        var bx = Building?.CenterX ?? 0;
        var by = Building?.CenterY ?? 0;
        return (bx + LocalX, by + LocalY, Floor);
    }

}
