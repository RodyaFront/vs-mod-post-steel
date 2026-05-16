namespace PostSteel.Features.Furnace.Domain;

public sealed class FurnaceMetrics
{
    public double TemperatureCelsius { get; set; }

    public double TempInRangeSeconds { get; set; }

    public double OverheatSeconds { get; set; }

    public double StabilityPenalty { get; set; }

    public double AbandonSeconds { get; set; }

    public double HeatInput { get; set; }

    public double HeatLoss { get; set; }

    public bool IsFuelBurning { get; set; }

    public bool DoorOpened { get; set; }

    public double LastTickGameHours { get; set; }
}
