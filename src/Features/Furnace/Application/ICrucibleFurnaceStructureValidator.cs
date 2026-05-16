using PostSteel.Features.Furnace.Domain;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Application;

public interface ICrucibleFurnaceStructureValidator
{
    StructureValidationResult Validate(IBlockAccessor blockAccessor, BlockPos anchorPos);

    StructureDiagnosticReport Diagnose(IBlockAccessor blockAccessor, BlockPos anchorPos, BlockFacing facing);
}
