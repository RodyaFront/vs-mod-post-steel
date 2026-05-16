namespace PostSteel.Features.Quality.Domain;

public enum OverheatStage
{
    None = 0,
    Stage1QualityDegradation = 1,
    Stage2CrucibleFailure = 2
}

public sealed class OverheatPolicy
{
    public double Stage1ThresholdSeconds { get; init; } = 20;

    public double Stage2ThresholdSeconds { get; init; } = 45;

    public OverheatStage Resolve(double overheatSeconds)
    {
        if (overheatSeconds >= Stage2ThresholdSeconds)
        {
            return OverheatStage.Stage2CrucibleFailure;
        }

        if (overheatSeconds >= Stage1ThresholdSeconds)
        {
            return OverheatStage.Stage1QualityDegradation;
        }

        return OverheatStage.None;
    }
}
