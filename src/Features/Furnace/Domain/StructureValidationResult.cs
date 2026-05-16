using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Domain;

public sealed class StructureValidationResult
{
    public static StructureValidationResult Valid(BlockFacing facing)
    {
        return new StructureValidationResult(true, facing, null);
    }

    public static StructureValidationResult Invalid(string? reason = null)
    {
        return new StructureValidationResult(false, null, reason);
    }

    private StructureValidationResult(bool isValid, BlockFacing? facing, string? reason)
    {
        IsValid = isValid;
        Facing = facing;
        Reason = reason;
    }

    public bool IsValid { get; }

    public BlockFacing? Facing { get; }

    public string? Reason { get; }
}
