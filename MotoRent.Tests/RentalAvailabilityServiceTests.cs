using MotoRent.Web.Services;
using Xunit;

namespace MotoRent.Tests;

public class RentalAvailabilityServiceTests
{
    private readonly RentalAvailabilityService service = new();

    [Fact]
    public void GetAvailability_WithoutBookings_ReturnsThirtyFreeDays()
    {
        var firstDay = new DateOnly(2026, 12, 1);

        var days = service.GetAvailability(
            firstDay, 30, Array.Empty<(DateOnly, DateOnly)>());

        Assert.Equal(30, days.Count);
        Assert.Equal(firstDay, days[0].Date);
        Assert.Equal(firstDay.AddDays(29), days[^1].Date);
        Assert.All(days, day => Assert.False(day.IsBooked));
    }

    [Fact]
    public void GetAvailability_IncludesBothBookingDates()
    {
        var firstDay = new DateOnly(2026, 12, 1);
        var bookings = new[] { (firstDay.AddDays(1), firstDay.AddDays(3)) };

        var days = service.GetAvailability(firstDay, 5, bookings);

        Assert.Collection(
            days,
            day => Assert.False(day.IsBooked),
            day => Assert.True(day.IsBooked),
            day => Assert.True(day.IsBooked),
            day => Assert.True(day.IsBooked),
            day => Assert.False(day.IsBooked));
    }

    [Fact]
    public void GetAvailability_WhenBookingStartsBeforeCalendar_MarksOverlappingDays()
    {
        var firstDay = new DateOnly(2026, 12, 1);
        var bookings = new[] { (firstDay.AddDays(-2), firstDay) };

        var days = service.GetAvailability(firstDay, 2, bookings);

        Assert.True(days[0].IsBooked);
        Assert.False(days[1].IsBooked);
    }
}