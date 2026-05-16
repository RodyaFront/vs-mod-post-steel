using PostSteel.Core.Logging;
using Vintagestory.API.Common;

namespace PostSteel.Features.Furnace.Infrastructure;

public sealed class BlockEntityCrucibleFurnace : BlockEntity
{
    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        PostSteelLog.Debug(
            "Crucible furnace BE initialized at {0} (reserved; thermal simulation runs from anchor registry).",
            PostSteelLog.Pos(Pos));
    }
}
