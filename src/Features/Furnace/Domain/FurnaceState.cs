namespace PostSteel.Features.Furnace.Domain;

public enum FurnaceState
{
    Idle = 0,
    Heating = 1,
    Soaking = 2,
    Cooling = 3,
    Recoverable = 4
}
