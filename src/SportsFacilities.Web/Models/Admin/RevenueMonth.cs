namespace SportsFacilities.Web.Models.Admin;

// One row of HeadOfSportsController.Reports()'s revenue trend table.
public class RevenueMonth
{
    public required DateOnly Month { get; init; }
    public required decimal CashRevenue { get; init; }
    public required decimal OnlineRevenue { get; init; }
    public decimal Total => CashRevenue + OnlineRevenue;
}
