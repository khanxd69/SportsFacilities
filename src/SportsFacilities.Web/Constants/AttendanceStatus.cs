namespace SportsFacilities.Web.Constants;

// Staff self check-in (StaffController.CheckIn) always creates/leaves a row as the default
// Present — this only exists so Chiefs/S-O-Sports can additionally mark a staff member Absent,
// or correct a status, for a date that may have no check-in/check-out timestamp at all.
public enum AttendanceStatus
{
    Present,
    Absent
}
