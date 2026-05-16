namespace PostSteel.Features.Furnace.Domain;

public readonly struct FurnaceThermalInputs
{
    public bool StructureValid { get; init; }

    public bool IsFuelBurning { get; init; }

    public bool DoorOpened { get; init; }
}
