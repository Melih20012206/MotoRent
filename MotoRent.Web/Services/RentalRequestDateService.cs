namespace MotoRent.Web.Services;

public class RentalRequestDateService
{
    public bool IsStartInPast(DateOnly? startDate, DateOnly today)
    {
        return startDate is DateOnly start && start < today;
    }

    public bool IsEndBeforeStart(DateOnly? startDate, DateOnly? endDate)
    {
        return startDate is DateOnly start &&
            endDate is DateOnly end &&
            end < start;
    }
}