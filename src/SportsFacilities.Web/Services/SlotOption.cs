namespace SportsFacilities.Web.Services;

public class SlotOption
{
    public required TimeOnly Start { get; init; }
    public required TimeOnly End { get; init; }
    public decimal? Price { get; init; }
    public int? RemainingCapacity { get; init; }
    public required bool IsPast { get; init; }

    public bool IsBookable => !IsPast && Price is not null && RemainingCapacity is not 0;
}
