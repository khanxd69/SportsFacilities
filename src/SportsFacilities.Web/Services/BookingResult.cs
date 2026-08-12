using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Services;

public record BookingResult(bool Success, string? Error, Booking? Booking, Payment? Payment = null);
