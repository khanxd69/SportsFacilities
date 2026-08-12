namespace SportsFacilities.Web.Constants;

// Dev-Docs §16 and the Booking Lifecycle state diagram (PlantUML #9).
public enum BookingStatus
{
    Available,
    BookingAttempt,
    Confirmed,
    CheckedIn,
    Completed,
    Cancelled,
    NoShow,
    Unavailable
}
