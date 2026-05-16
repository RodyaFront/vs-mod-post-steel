using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Domain;

public static class StructureRotation
{
    public static (int x, int z) Rotate(int dx, int dz, BlockFacing facing)
    {
        if (facing == BlockFacing.SOUTH)
        {
            return (dx, dz);
        }

        if (facing == BlockFacing.WEST)
        {
            return (-dz, dx);
        }

        if (facing == BlockFacing.NORTH)
        {
            return (-dx, -dz);
        }

        return (dz, -dx);
    }
}
