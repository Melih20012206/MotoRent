using MotoRent.Web.Services;
using Xunit;

namespace MotoRent.Tests;

public class RentalRequestDateServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 1);
    private readonly RentalRequestDateService service = new();

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(null, false)]
    public void IsStartInPast_ChecksStartAgainstToday(int? offset, bool expected)
    {
        DateOnly? startDate = offset.HasValue ? Today.AddDays(offset.Value) : null;

        Assert.Equal(expected, service.IsStartInPast(startDate, Today));
    }

    [Theory]
    [InlineData(0, -1, true)]
    [InlineData(0, 0, false)]
    [InlineData(0, 1, false)]
    [InlineData(0, null, false)]
    [InlineData(null, 0, false)]
    public void IsEndBeforeStart_ChecksDateOrder(
        int? startOffset,
        int? endOffset,
        bool expected)
    {
        DateOnly? startDate = startOffset.HasValue
            ? Today.AddDays(startOffset.Value)
            : null;

        DateOnly? endDate = endOffset.HasValue
            ? Today.AddDays(endOffset.Value)
            : null;

        Assert.Equal(expected, service.IsEndBeforeStart(startDate, endDate));
    }
}