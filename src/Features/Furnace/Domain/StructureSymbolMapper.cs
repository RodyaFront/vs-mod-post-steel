using System.Collections.Generic;
using Vintagestory.API.Common;

namespace PostSteel.Features.Furnace.Domain;

public static class StructureSymbolMapper
{
    public static IReadOnlyList<string> ExpectedCodes(char symbol)
    {
        return symbol switch
        {
            'B' => CrucibleFurnaceStructureContract.AllowedRefractoryCodes,
            'G' => CrucibleFurnaceStructureContract.AllowedGratingCodes,
            'H' => new[]
            {
                CrucibleFurnaceStructureContract.HatchDoorClosedPrefix + "-*",
                CrucibleFurnaceStructureContract.HatchDoorOpenedPrefix + "-*"
            },
            _ => new string[0]
        };
    }

    public static bool Matches(char symbol, Block block)
    {
        if (symbol == 'A')
        {
            return block.Id == 0;
        }

        string code = block.Code?.ToString() ?? string.Empty;
        if (symbol == 'H')
        {
            return code.StartsWith(CrucibleFurnaceStructureContract.HatchDoorClosedPrefix + "-", System.StringComparison.Ordinal)
                || code.StartsWith(CrucibleFurnaceStructureContract.HatchDoorOpenedPrefix + "-", System.StringComparison.Ordinal);
        }

        foreach (string expected in ExpectedCodes(symbol))
        {
            if (IsExactOrVariant(code, expected))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsExactOrVariant(string actualCode, string expectedBaseCode)
    {
        return actualCode == expectedBaseCode || actualCode.StartsWith(expectedBaseCode + "-", System.StringComparison.Ordinal);
    }
}
