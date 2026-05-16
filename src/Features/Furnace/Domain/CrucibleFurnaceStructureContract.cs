using System.Collections.Generic;

namespace PostSteel.Features.Furnace.Domain;

public static class CrucibleFurnaceStructureContract
{
    public const int SizeX = 3;
    public const int SizeY = 8;
    public const int SizeZ = 3;

    public const int AnchorY = 2;
    public const int AnchorX = 1;
    public const int AnchorZ = 1;

    public static readonly IReadOnlyList<string> AllowedRefractoryCodes = new[]
    {
        "game:refractorybricks-good-tier1",
        "game:refractorybricks-good-tier2",
        "game:refractorybricks-good-tier3"
    };

    public static readonly IReadOnlyList<string> AllowedGratingCodes = new[]
    {
        "game:refractorybrickgrating-good-tier1",
        "game:refractorybrickgrating-good-tier2",
        "game:refractorybrickgrating-good-tier3"
    };
    // Risk note: this matcher accepts coke oven door variants via prefix.
    // If future game versions rename state codes, structure matching may fail until matcher is updated.
    public const string HatchDoorClosedPrefix = "game:cokeovendoor-closed";
    public const string HatchDoorOpenedPrefix = "game:cokeovendoor-opened";

    public static readonly IReadOnlyList<string[]> LayersBottomToTop = new[]
    {
        new[] { "BBB", "BBB", "BBB" }, // Y1
        new[] { "BBB", "BAB", "BHB" }, // Y2, anchor at center 'A', front side has hatch 'H'
        new[] { "BBB", "BGB", "BBB" }, // Y3
        new[] { "BBB", "BAB", "BAB" }, // Y4
        new[] { "BBB", "BAB", "BBB" }, // Y5
        new[] { "ABA", "BAB", "ABA" }, // Y6
        new[] { "ABA", "BAB", "ABA" }, // Y7
        new[] { "ABA", "BAB", "ABA" }  // Y8
    };
}
