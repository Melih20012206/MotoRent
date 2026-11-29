namespace MotoRent.Web.Models;

public class RentalListingCardViewModel
{
    public int Id { get; init; }

    public string Make { get; init; } = string.Empty;

    public string Model { get; init; } = string.Empty;

    public string City { get; init; } = string.Empty;

    public decimal DailyPrice { get; init; }

    public int? CoverImageId { get; init; }
}