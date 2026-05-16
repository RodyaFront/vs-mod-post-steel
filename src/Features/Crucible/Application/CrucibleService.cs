using PostSteel.Features.Crucible.Domain;

namespace PostSteel.Features.Crucible.Application;

public sealed class CrucibleService
{
    public bool CanStartProcess(CrucibleCharge charge)
    {
        return charge.IsSealed && charge.SteelUnits > 0 && charge.CarbonUnits > 0;
    }
}
