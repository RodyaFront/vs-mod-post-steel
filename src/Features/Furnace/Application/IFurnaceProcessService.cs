using PostSteel.Features.Furnace.Domain;

namespace PostSteel.Features.Furnace.Application;

public interface IFurnaceProcessService
{
    FurnaceState CurrentState { get; }

    void Tick(FurnaceMetrics metrics, double dtSeconds, FurnaceThermalInputs inputs);

    void Reset(FurnaceMetrics metrics);
}
