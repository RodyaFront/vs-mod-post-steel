namespace PostSteel.Features.Furnace.Domain;

public static class FurnaceTemperatureContract
{
    public const double TargetMinCelsius = 1300;
    public const double TargetMaxCelsius = 1500;

    public const double OverheatStage1Seconds = 20;
    public const double OverheatStage2Seconds = 45;

    public const double RequiredSoakSeconds = 90;
    public const double AbandonTimeoutSeconds = 30;
}
