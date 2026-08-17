namespace SportsFacilities.Web.Models.Admin;

// One row of SoSportsController.Reports()'s revenue trend table. Cash/Online and
// Booking/Membership are two different splits of the same completed-Payment total — a payment
// is both a Method (Cash or Online) and a ReferenceType (Booking or Membership) — so both pairs
// sum to the same Total independently; they're not meant to be added together.
public class RevenueMonth
{
    public required DateOnly Month { get; init; }
    public required decimal CashRevenue { get; init; }
    public required decimal OnlineRevenue { get; init; }
    public required decimal BookingRevenue { get; init; }
    public required decimal MembershipRevenue { get; init; }
    public decimal Total => CashRevenue + OnlineRevenue;
}
