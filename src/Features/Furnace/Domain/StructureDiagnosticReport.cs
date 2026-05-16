using System.Collections.Generic;
using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Domain;

public sealed class StructureDiagnosticReport
{
    public required BlockPos AnchorPos { get; init; }

    public required BlockFacing Facing { get; init; }

    public required IReadOnlyList<StructureDiagnosticCell> Cells { get; init; }

    public bool IsValid { get; init; }
}
