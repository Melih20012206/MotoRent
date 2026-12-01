using MotoRent.Web.Models;

namespace MotoRent.Web.Services;

public class RentalAvailabilityService
{
    public IReadOnlyList<RentalAvailabilityDay> GetAvailability(
        DateOnly firstDay,
        int numberOfDays,
        IReadOnlyList<(DateOnly StartDate, DateOnly EndDate)> bookings)
    {
        var availability = new List<RentalAvailabilityDay>(numberOfDays);

        for (var offset = 0; offset < numberOfDays; offset++)
        {
            var date = firstDay.AddDays(offset);
            var isBooked = bookings.Any(booking =>
                booking.StartDate <= date && date <= booking.EndDate);

            availability.Add(new RentalAvailabilityDay(date, isBooked));
        }

        return availability;
    }
}