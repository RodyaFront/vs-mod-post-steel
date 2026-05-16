using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Domain;

public static class FurnaceLayout
{
    /// <summary>0-based row in <see cref="CrucibleFurnaceStructureContract.LayersBottomToTop"/>; blueprint Y2, center <c>A</c> — та же колонна, что и <see cref="CrucibleFurnaceStructureContract.AnchorY"/> (мир. Y совпадает с якорем структуры).</summary>
    public const int LayerIndexAnchorY2 = CrucibleFurnaceStructureContract.AnchorY - 1;

    /// <summary>0-based row in <see cref="CrucibleFurnaceStructureContract.LayersBottomToTop"/>; blueprint label Y4.</summary>
    public const int LayerIndexHotAirY4 = 3;

    /// <summary>Top row; blueprint label Y8 (chimney / smoke).</summary>
    public const int LayerIndexSmokeY8 = CrucibleFurnaceStructureContract.SizeY - 1;

    public static int LayerWorldDy(int layerIndex0Based)
    {
        return layerIndex0Based - (CrucibleFurnaceStructureContract.AnchorY - 1);
    }

    public static BlockPos LayerColumnBlock(BlockPos structureAnchor, int layerIndex0Based)
    {
        int dy = LayerWorldDy(layerIndex0Based);
        return new BlockPos(structureAnchor.X, structureAnchor.Y + dy, structureAnchor.Z);
    }

    public static Vec3d LayerColumnCenterWorld(BlockPos structureAnchor, int layerIndex0Based)
    {
        int dy = LayerWorldDy(layerIndex0Based);
        return new Vec3d(structureAnchor.X + 0.5, structureAnchor.Y + dy + 0.5, structureAnchor.Z + 0.5);
    }

    public static BlockPos AnchorFromHatch(BlockPos hatchPos, BlockFacing structureFacing)
    {
        const int hatchDxFromAnchor = 0;
        const int hatchDzFromAnchor = 1;
        (int rx, int rz) = StructureRotation.Rotate(hatchDxFromAnchor, hatchDzFromAnchor, structureFacing);
        return new BlockPos(hatchPos.X - rx, hatchPos.Y, hatchPos.Z - rz);
    }

    public static BlockPos HatchFromAnchor(BlockPos anchorPos, BlockFacing structureFacing)
    {
        (int rx, int rz) = StructureRotation.Rotate(0, 1, structureFacing);
        return new BlockPos(anchorPos.X + rx, anchorPos.Y, anchorPos.Z + rz);
    }
}
