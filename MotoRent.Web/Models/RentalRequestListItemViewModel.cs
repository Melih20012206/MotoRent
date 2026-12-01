namespace MotoRent.Web.Models;

public class RentalRequestListItemViewModel
{
    public int Id { get; init; }
    public int RentalListingId { get; init; }
    public string Make { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public TimeOnly? PickupTime { get; init; }
    public RentalRequestStatus Status { get; init; }
    public string? ContactPhoneNumber { get; init; }
}