using Zheludov_map.Domain.Entities;

namespace Zheludov_map.Data;

public static class DbInitializer
{
    public static void Seed(AppDbContext db)
    {
        if (db.Buildings.Any()) return;

        var b1 = new Building { Name = "Корпус 1 ", CenterX = 0, CenterY = 0 };
        var b2 = new Building { Name = "Корпус 2 ", CenterX = 100, CenterY = 0 };
        var b3 = new Building { Name = "Корпус 3 ", CenterX = -100, CenterY = 0 };

        db.Buildings.AddRange(b1, b2, b3);
        db.SaveChanges();

        // =========================
        // Nodes
        // =========================

        // --- К1 ---
        var nB1Entrance = new Node { BuildingId = b1.Id, Floor = 1, LocalX = 0, LocalY = 0, Type = NodeType.Entrance, Label = "Вход К1" };

        var nB1Stairs1 = new Node { BuildingId = b1.Id, Floor = 1, LocalX = 10, LocalY = 0, Type = NodeType.Stairs, Label = "Лестница К1 F1" };
        var nB1Stairs2 = new Node { BuildingId = b1.Id, Floor = 2, LocalX = 10, LocalY = 0, Type = NodeType.Stairs, Label = "Лестница К1 F2" };
        var nB1Stairs3 = new Node { BuildingId = b1.Id, Floor = 3, LocalX = 10, LocalY = 0, Type = NodeType.Stairs, Label = "Лестница К1 F3" };

        var nB1HallF1 = new Node { BuildingId = b1.Id, Floor = 1, LocalX = 18, LocalY = 0, Type = NodeType.Corridor, Label = "Холл К1 F1" };
        var nB1HallF3 = new Node { BuildingId = b1.Id, Floor = 3, LocalX = 18, LocalY = 0, Type = NodeType.Corridor, Label = "Холл К1 F3" };

        var nB1Door203 = new Node { BuildingId = b1.Id, Floor = 2, LocalX = 30, LocalY = 0, Type = NodeType.RoomDoor, Label = "Дверь 203" };

        var nB1Door120 = new Node { BuildingId = b1.Id, Floor = 1, LocalX = 35, LocalY = 0, Type = NodeType.RoomDoor, Label = "Дверь 120" };

        var nB1Door363 = new Node { BuildingId = b1.Id, Floor = 3, LocalX = 30, LocalY = 0, Type = NodeType.RoomDoor, Label = "Дверь 363" };

        // --- К2 ---
        var nB2Entrance = new Node { BuildingId = b2.Id, Floor = 1, LocalX = 0, LocalY = 0, Type = NodeType.Entrance, Label = "Вход К2" };

        var nB2Stairs1 = new Node { BuildingId = b2.Id, Floor = 1, LocalX = 10, LocalY = 0, Type = NodeType.Stairs, Label = "Лестница К2 F1" };
        var nB2Stairs2 = new Node { BuildingId = b2.Id, Floor = 2, LocalX = 10, LocalY = 0, Type = NodeType.Stairs, Label = "Лестница К2 F2" };
        var nB2Stairs3 = new Node { BuildingId = b2.Id, Floor = 3, LocalX = 10, LocalY = 0, Type = NodeType.Stairs, Label = "Лестница К2 F3" };
        var nB2Stairs4 = new Node { BuildingId = b2.Id, Floor = 4, LocalX = 10, LocalY = 0, Type = NodeType.Stairs, Label = "Лестница К2 F4" };

        var nB2HallF1 = new Node { BuildingId = b2.Id, Floor = 1, LocalX = 18, LocalY = 0, Type = NodeType.Corridor, Label = "Холл К2 F1" };
        var nB2HallF2 = new Node { BuildingId = b2.Id, Floor = 2, LocalX = 18, LocalY = 0, Type = NodeType.Corridor, Label = "Холл К2 F2" };
        var nB2HallF3 = new Node { BuildingId = b2.Id, Floor = 3, LocalX = 18, LocalY = 0, Type = NodeType.Corridor, Label = "Холл К2 F3" };
        var nB2HallF4 = new Node { BuildingId = b2.Id, Floor = 4, LocalX = 18, LocalY = 0, Type = NodeType.Corridor, Label = "Холл К2 F4" };

        var nB2PassFromB1F2 = new Node
        {
            BuildingId = b2.Id,
            Floor = 2,
            LocalX = 6,
            LocalY = 0,
            Type = NodeType.Corridor,
            Label = "Переход из К1 (в К2, F2)"
        };

        var nB2Door1203 = new Node { BuildingId = b2.Id, Floor = 2, LocalX = 30, LocalY = 0, Type = NodeType.RoomDoor, Label = "Дверь 1203" };
        var nB2Door1207 = new Node { BuildingId = b2.Id, Floor = 2, LocalX = 42, LocalY = 0, Type = NodeType.RoomDoor, Label = "Дверь 1207" };
        var nB2Door1212 = new Node { BuildingId = b2.Id, Floor = 2, LocalX = 60, LocalY = 0, Type = NodeType.RoomDoor, Label = "Дверь 1212" };

        var nB2Door1305 = new Node { BuildingId = b2.Id, Floor = 3, LocalX = 35, LocalY = 0, Type = NodeType.RoomDoor, Label = "Дверь 1305" };
        var nB2Door1404 = new Node { BuildingId = b2.Id, Floor = 4, LocalX = 35, LocalY = 0, Type = NodeType.RoomDoor, Label = "Дверь 1404" };

        var nB3Entrance = new Node { BuildingId = b3.Id, Floor = 1, LocalX = 0, LocalY = 0, Type = NodeType.Entrance, Label = "Вход К3" };

        db.Nodes.AddRange(
            // К1
            nB1Entrance, nB1Stairs1, nB1Stairs2, nB1Stairs3,
            nB1HallF1, nB1HallF3,
            nB1Door203, nB1Door120, nB1Door363,

            // К2
            nB2Entrance,
            nB2Stairs1, nB2Stairs2, nB2Stairs3, nB2Stairs4,
            nB2HallF1, nB2HallF2, nB2HallF3, nB2HallF4,
            nB2PassFromB1F2,
            nB2Door1203, nB2Door1207, nB2Door1212, nB2Door1305, nB2Door1404,

            // К3
            nB3Entrance
        );
        db.SaveChanges();

        // =========================
        // Rooms
        // =========================

        var r203 = new Room
        {
            Code = "203",
            BuildingId = b1.Id,
            Floor = 2,
            LocalX = 30,
            LocalY = 0,
            EntranceNodeId = nB1Door203.Id
        };
        var r120 = new Room
        {
            Code = "120",
            BuildingId = b1.Id,
            Floor = 1,
            LocalX = 35,
            LocalY = 0,
            EntranceNodeId = nB1Door120.Id
        };

        
        var r1203 = new Room
        {
            Code = "1203",
            BuildingId = b2.Id,
            Floor = 2,
            LocalX = 30,
            LocalY = 0,
            EntranceNodeId = nB2Door1203.Id
        };

        var r1207 = new Room
        {
            Code = "1207",
            BuildingId = b2.Id,
            Floor = 2,
            LocalX = 42,
            LocalY = 0,
            EntranceNodeId = nB2Door1207.Id
        };

        var r1212 = new Room
        {
            Code = "1212",
            BuildingId = b2.Id,
            Floor = 2,
            LocalX = 60,
            LocalY = 0,
            EntranceNodeId = nB2Door1212.Id
        };

        var r1305 = new Room
        {
            Code = "1305",
            BuildingId = b2.Id,
            Floor = 3,
            LocalX = 35,
            LocalY = 0,
            EntranceNodeId = nB2Door1305.Id
        };

        var r1404 = new Room
        {
            Code = "1404",
            BuildingId = b2.Id,
            Floor = 4,
            LocalX = 35,
            LocalY = 0,
            EntranceNodeId = nB2Door1404.Id
        };

        var r363 = new Room
        {
            Code = "363",
            BuildingId = b1.Id,
            Floor = 3,
            LocalX = 30,
            LocalY = 0,
            EntranceNodeId = nB1Door363.Id
        };

        db.Rooms.AddRange(r203, r120, r1203, r1207, r1212, r1305, r1404, r363);
        db.SaveChanges();

        // =========================
        // Connections
        // =========================

        var connections = new List<Connection>
        {
            
            new Connection { FromNodeId = nB1Entrance.Id, ToNodeId = nB1Stairs1.Id, Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },
            new Connection { FromNodeId = nB1Stairs1.Id,  ToNodeId = nB1Stairs2.Id, Type = ConnectionType.Stairs,   Cost = 2, Bidirectional = true },
            new Connection { FromNodeId = nB1Stairs2.Id,  ToNodeId = nB1Door203.Id, Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },

            new Connection { FromNodeId = nB1Stairs1.Id, ToNodeId = nB1HallF1.Id,  Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },
            new Connection { FromNodeId = nB1Entrance.Id, ToNodeId = nB1HallF1.Id,  Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },
            new Connection { FromNodeId = nB1HallF1.Id,   ToNodeId = nB1Door120.Id, Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },

            new Connection { FromNodeId = nB1Stairs2.Id, ToNodeId = nB1Stairs3.Id, Type = ConnectionType.Stairs,   Cost = 2, Bidirectional = true },
            new Connection { FromNodeId = nB1Stairs3.Id, ToNodeId = nB1HallF3.Id,  Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },
            new Connection { FromNodeId = nB1HallF3.Id,  ToNodeId = nB1Door363.Id, Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },

            new Connection { FromNodeId = nB2Entrance.Id, ToNodeId = nB2Stairs1.Id, Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },
            new Connection { FromNodeId = nB2Stairs1.Id,  ToNodeId = nB2HallF1.Id,  Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },

            new Connection { FromNodeId = nB2Stairs1.Id, ToNodeId = nB2Stairs2.Id, Type = ConnectionType.Stairs, Cost = 2, Bidirectional = true },
            new Connection { FromNodeId = nB2Stairs2.Id, ToNodeId = nB2Stairs3.Id, Type = ConnectionType.Stairs, Cost = 2, Bidirectional = true },
            new Connection { FromNodeId = nB2Stairs3.Id, ToNodeId = nB2Stairs4.Id, Type = ConnectionType.Stairs, Cost = 2, Bidirectional = true },

            new Connection { FromNodeId = nB2Stairs2.Id,  ToNodeId = nB2HallF2.Id,    Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },
            new Connection { FromNodeId = nB2HallF2.Id,   ToNodeId = nB2Door1203.Id,  Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },
            new Connection { FromNodeId = nB2Door1203.Id, ToNodeId = nB2Door1207.Id,  Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },
            new Connection { FromNodeId = nB2Door1207.Id, ToNodeId = nB2Door1212.Id,  Type = ConnectionType.Corridor, Cost = 2, Bidirectional = true },

            new Connection { FromNodeId = nB2Stairs3.Id, ToNodeId = nB2HallF3.Id,    Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },
            new Connection { FromNodeId = nB2HallF3.Id,  ToNodeId = nB2Door1305.Id, Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },

            new Connection { FromNodeId = nB2Stairs4.Id, ToNodeId = nB2HallF4.Id,    Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },
            new Connection { FromNodeId = nB2HallF4.Id,  ToNodeId = nB2Door1404.Id, Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true },

            new Connection { FromNodeId = nB1Entrance.Id, ToNodeId = nB2Entrance.Id, Type = ConnectionType.Outdoor, Cost = 6, Bidirectional = true },
            new Connection { FromNodeId = nB1Entrance.Id, ToNodeId = nB3Entrance.Id, Type = ConnectionType.Outdoor, Cost = 4, Bidirectional = true },

            new Connection { FromNodeId = nB1Entrance.Id,     ToNodeId = nB2PassFromB1F2.Id, Type = ConnectionType.Outdoor,  Cost = 2, Bidirectional = true },
            new Connection { FromNodeId = nB2PassFromB1F2.Id, ToNodeId = nB2HallF2.Id,       Type = ConnectionType.Corridor, Cost = 1, Bidirectional = true }
        };

        db.Connections.AddRange(connections);
        db.SaveChanges();
    }
}
