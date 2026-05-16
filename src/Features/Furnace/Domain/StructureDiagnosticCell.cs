using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Domain;

public sealed class StructureDiagnosticCell
{
    public required BlockPos Position { get; init; }

    public required char Symbol { get; init; }

    public required StructureCellStatus Status { get; init; }

    public string? ActualBlockCode { get; init; }
}
