using System.Collections.Generic;
using ProtoBuf;

namespace PostSteel.Features.Furnace.Infrastructure;

[ProtoContract]
public sealed class FurnaceThermalSaveBlob
{
    [ProtoMember(1)]
    public List<FurnaceThermalEntry> Entries { get; set; } = new();
}

[ProtoContract]
public sealed class FurnaceThermalEntry
{
    [ProtoMember(1)]
    public int X { get; set; }

    [ProtoMember(2)]
    public int Y { get; set; }

    [ProtoMember(3)]
    public int Z { get; set; }

    [ProtoMember(4)]
    public double TemperatureC { get; set; }
}

[ProtoContract]
public sealed class FurnaceSubscribePacket
{
    [ProtoMember(1)]
    public int X { get; set; }

    [ProtoMember(2)]
    public int Y { get; set; }

    [ProtoMember(3)]
    public int Z { get; set; }

    [ProtoMember(4)]
    public bool Active { get; set; }
}

[ProtoContract]
public sealed class FurnaceTempSnapshotPacket
{
    [ProtoMember(1)]
    public int X { get; set; }

    [ProtoMember(2)]
    public int Y { get; set; }

    [ProtoMember(3)]
    public int Z { get; set; }

    [ProtoMember(4)]
    public double TemperatureC { get; set; }

    [ProtoMember(5)]
    public double HeatInput { get; set; }

    [ProtoMember(6)]
    public double HeatLoss { get; set; }

    [ProtoMember(7)]
    public bool IsFuelBurning { get; set; }

    [ProtoMember(8)]
    public bool DoorOpened { get; set; }
}
