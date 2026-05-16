using System;
using System.Reflection;
using PostSteel.Features.Furnace.Domain;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Infrastructure;

public static class FurnaceWorldProbe
{
    private const BindingFlags BurningPropertyFlags = BindingFlags.Public | BindingFlags.Instance;

    public static bool IsCokeHatchOpened(IBlockAccessor blockAccessor, BlockPos hatchPos)
    {
        Block hatchBlock = blockAccessor.GetBlock(hatchPos);
        string hatchPath = hatchBlock.Code?.Path ?? string.Empty;
        return hatchPath.StartsWith("cokeovendoor-opened-", StringComparison.Ordinal);
    }

    public static bool IsBurningFuelInCrucibleColumn(IBlockAccessor blockAccessor, BlockPos structureAnchor)
    {
        BlockPos y2Center = FurnaceLayout.LayerColumnBlock(structureAnchor, FurnaceLayout.LayerIndexAnchorY2);
        BlockPos y4Center = FurnaceLayout.LayerColumnBlock(structureAnchor, FurnaceLayout.LayerIndexHotAirY4);
        return IsBurningFuelAt(blockAccessor, y2Center) || IsBurningFuelAt(blockAccessor, y4Center);
    }

    public static bool IsBurningFuelAt(IBlockAccessor blockAccessor, BlockPos fuelPos)
    {
        BlockEntity? be = blockAccessor.GetBlockEntity(fuelPos);
        if (be == null)
        {
            return false;
        }

        if (!IsFuelLikeBlockEntity(be))
        {
            return false;
        }

        return TryReadIsBurning(be);
    }

    private static bool IsFuelLikeBlockEntity(BlockEntity be)
    {
        string typeName = be.GetType().Name;
        if (typeName is "BlockEntityCoalPile" or "BlockEntityGroundStorage")
        {
            return true;
        }

        if (typeName.Contains("CoalPile", StringComparison.OrdinalIgnoreCase)
            || typeName.Contains("CharcoalPile", StringComparison.OrdinalIgnoreCase)
            || typeName.Contains("GroundStorage", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private static bool TryReadIsBurning(BlockEntity be)
    {
        for (Type? t = be.GetType(); t != null && t != typeof(object); t = t.BaseType)
        {
            PropertyInfo? prop = t.GetProperty("IsBurning", BurningPropertyFlags);
            if (prop?.PropertyType == typeof(bool) && prop.CanRead)
            {
                object? value = prop.GetValue(be);
                return value is bool burning && burning;
            }
        }

        return false;
    }
}
