namespace PostSteel.Features.Crucible.Domain;

public sealed class CrucibleCharge
{
    public int SteelUnits { get; set; }

    public int CarbonUnits { get; set; }

    public int FluxUnits { get; set; }

    public bool IsSealed { get; set; }
}
