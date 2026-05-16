using PostSteel.Features.Furnace.Domain;
using Vintagestory.API.MathTools;

namespace PostSteel.Features.Furnace.Application;

public sealed class FurnaceProcessService : IFurnaceProcessService
{
    private const double AmbientC = 20;
    private const double MaxC = 1800;
    private const double EffectiveHeatCapacity = 165;
    private const double LossU = 0.18;
    private const double DoorOpenLossMultiplier = 2.35;
    private const double BurningPowerClosed = 285;

    public FurnaceState CurrentState { get; private set; } = FurnaceState.Idle;

    public void Tick(FurnaceMetrics metrics, double dtSeconds, FurnaceThermalInputs inputs)
    {
        if (dtSeconds <= 0)
        {
            return;
        }

        if (!inputs.StructureValid)
        {
            Reset(metrics);
            return;
        }

        CurrentState = FurnaceState.Heating;

        double qIn = 0;
        if (inputs.IsFuelBurning)
        {
            qIn = inputs.DoorOpened ? BurningPowerClosed * 0.52 : BurningPowerClosed;
        }

        double doorMult = inputs.DoorOpened ? DoorOpenLossMultiplier : 1;
        double qLoss = LossU * doorMult * (metrics.TemperatureCelsius - AmbientC);

        metrics.HeatInput = qIn;
        metrics.HeatLoss = qLoss;
        metrics.IsFuelBurning = inputs.IsFuelBurning;
        metrics.DoorOpened = inputs.DoorOpened;

        double dT = (qIn - qLoss) / EffectiveHeatCapacity * dtSeconds;
        metrics.TemperatureCelsius = GameMath.Clamp(metrics.TemperatureCelsius + dT, AmbientC, MaxC);
    }

    public void Reset(FurnaceMetrics metrics)
    {
        CurrentState = FurnaceState.Idle;
        metrics.TemperatureCelsius = AmbientC;
        metrics.TempInRangeSeconds = 0;
        metrics.OverheatSeconds = 0;
        metrics.StabilityPenalty = 0;
        metrics.AbandonSeconds = 0;
        metrics.HeatInput = 0;
        metrics.HeatLoss = 0;
        metrics.IsFuelBurning = false;
        metrics.DoorOpened = false;
        metrics.LastTickGameHours = 0;
    }
}
