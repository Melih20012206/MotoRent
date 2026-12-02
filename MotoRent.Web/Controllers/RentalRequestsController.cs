using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MotoRent.Web.Data;
using MotoRent.Web.Models;
using MotoRent.Web.Services;

namespace MotoRent.Web.Controllers;

[Authorize]
public class RentalRequestsController : Controller
{
    private static readonly TimeZoneInfo BulgariaTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");

    private readonly ApplicationDbContext dbContext;
    private readonly UserManager<IdentityUser> userManager;
    private readonly RentalRequestDateService dateService;

    public RentalRequestsController(
        ApplicationDbContext dbContext,
        UserManager<IdentityUser> userManager,
        RentalRequestDateService dateService)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
        this.dateService = dateService;
    }

    [HttpGet]
    public async Task<IActionResult> Create(
     int id,
     DateOnly? startDate,
     DateOnly? endDate)
    {
        var renterId = userManager.GetUserId(User);

        if (renterId is null)
        {
            return Forbid();
        }

        var listing = await dbContext.RentalListings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id);

        if (listing is null)
        {
            return NotFound();
        }

        if (listing.OwnerId == renterId)
        {
            return Forbid();
        }

        return ShowCreateForm(listing, new CreateRentalRequestViewModel
        {
            StartDate = startDate,
            EndDate = endDate
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int id, CreateRentalRequestViewModel input)
    {
        var renterId = userManager.GetUserId(User);

        if (renterId is null)
        {
            return Forbid();
        }

        var listing = await dbContext.RentalListings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id);

        if (listing is null)
        {
            return NotFound();
        }

        if (listing.OwnerId == renterId)
        {
            return Forbid();
        }

        var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BulgariaTimeZone);
        var today = DateOnly.FromDateTime(now);
        var currentTime = TimeOnly.FromDateTime(now);

        if (dateService.IsStartInPast(input.StartDate, today))
        {
            ModelState.AddModelError(
                nameof(input.StartDate),
                "Началната дата трябва да е днес или по-късно.");
        }

        if (dateService.IsEndBeforeStart(input.StartDate, input.EndDate))
        {
            ModelState.AddModelError(
                nameof(input.EndDate),
                "Крайната дата трябва да е на или след началната.");
        }

        if (input.StartDate == today &&
       input.PickupTime is TimeOnly selectedTime &&
       selectedTime <= currentTime)
        {
            ModelState.AddModelError(
                nameof(input.PickupTime),
                "Избери час за вземане, който още не е минал.");
        }

        if (!ModelState.IsValid ||
            input.StartDate is not DateOnly startDate ||
            input.EndDate is not DateOnly endDate ||
            input.PickupTime is not TimeOnly pickupTime)
        {
            return ShowCreateForm(listing, input);
        }

        var datesAreBooked = await dbContext.RentalRequests.AnyAsync(request =>
            request.RentalListingId == listing.Id &&
            request.Status == RentalRequestStatus.Accepted &&
            request.StartDate <= endDate &&
            request.EndDate >= startDate);

        if (datesAreBooked)
        {
            ModelState.AddModelError(
                nameof(input.StartDate),
                "Моторът вече е резервиран за част от избрания период.");

            return ShowCreateForm(listing, input);
        }

        dbContext.RentalRequests.Add(new RentalRequest
        {
            RentalListingId = listing.Id,
            RenterId = renterId,
            StartDate = startDate,
            EndDate = endDate,
            PickupTime = pickupTime,
            Status = RentalRequestStatus.Pending
        });

        await dbContext.SaveChangesAsync();

        TempData["SuccessMessage"] = "Заявката за наем е изпратена.";

        return RedirectToAction("Details", "RentalListings", new { id = listing.Id });
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Incoming()
    {
        var ownerId = userManager.GetUserId(User);

        if (ownerId is null)
        {
            return Forbid();
        }

        var requests = await dbContext.RentalRequests
            .AsNoTracking()
            .Where(request => request.RentalListing.OwnerId == ownerId)
            .OrderByDescending(request => request.Id)
            .Select(request => new RentalRequestListItemViewModel
            {
                Id = request.Id,
                RentalListingId = request.RentalListingId,
                Make = request.RentalListing.Make,
                Model = request.RentalListing.Model,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                PickupTime = request.PickupTime,
                Status = request.Status,
                ContactPhoneNumber = request.Status == RentalRequestStatus.Accepted
                    ? request.Renter.PhoneNumber
                    : null
            })
            .ToListAsync();

        ViewData["LocalNow"] =
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BulgariaTimeZone);

        return View(requests);
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Outgoing()
    {
        var renterId = userManager.GetUserId(User);

        if (renterId is null)
        {
            return Forbid();
        }

        var requests = await dbContext.RentalRequests
            .AsNoTracking()
            .Where(request => request.RenterId == renterId)
            .OrderByDescending(request => request.Id)
            .Select(request => new RentalRequestListItemViewModel
            {
                Id = request.Id,
                RentalListingId = request.RentalListingId,
                Make = request.RentalListing.Make,
                Model = request.RentalListing.Model,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                PickupTime = request.PickupTime,
                Status = request.Status,
                ContactPhoneNumber = request.Status == RentalRequestStatus.Accepted
                    ? request.RentalListing.Owner.PhoneNumber
                    : null
            })
            .ToListAsync();

        return View(requests);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var renterId = userManager.GetUserId(User);

        if (renterId is null)
        {
            return Forbid();
        }

        var updatedCount = await dbContext.RentalRequests
            .Where(request =>
                request.Id == id &&
                request.RenterId == renterId &&
                request.Status == RentalRequestStatus.Pending)
            .ExecuteUpdateAsync(setters => setters.SetProperty(
                request => request.Status,
                RentalRequestStatus.Cancelled));

        if (updatedCount == 0)
        {
            TempData["ErrorMessage"] = "Заявката вече не може да бъде оттеглена.";
        }
        else
        {
            TempData["SuccessMessage"] = "Заявката е оттеглена.";
        }

        return RedirectToAction(nameof(Outgoing));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Accept(int id)
    {
        return UpdateStatusAsync(id, RentalRequestStatus.Accepted);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reject(int id)
    {
        return UpdateStatusAsync(id, RentalRequestStatus.Rejected);
    }

    private async Task<IActionResult> UpdateStatusAsync(
        int id,
        RentalRequestStatus newStatus)
    {
        var ownerId = userManager.GetUserId(User);

        if (ownerId is null)
        {
            return Forbid();
        }

        var pendingRequest = dbContext.RentalRequests.Where(request =>
            request.Id == id &&
            request.RentalListing.OwnerId == ownerId &&
            request.Status == RentalRequestStatus.Pending);

        var updatedCount = 0;

        try
        {
            if (newStatus == RentalRequestStatus.Accepted)
            {
                var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BulgariaTimeZone);
                var today = DateOnly.FromDateTime(now);
                var currentTime = TimeOnly.FromDateTime(now);

                await using var transaction = await dbContext.Database
                    .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

                updatedCount = await pendingRequest
                        .Where(request =>
                        request.StartDate > today ||
                        (request.StartDate == today &&
                        (!request.PickupTime.HasValue || request.PickupTime.Value > currentTime)))
                    .Where(request => !dbContext.RentalRequests.Any(other =>
                        other.RentalListingId == request.RentalListingId &&
                        other.Status == RentalRequestStatus.Accepted &&
                        other.StartDate <= request.EndDate &&
                        other.EndDate >= request.StartDate))
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(request => request.Status, newStatus));

                await transaction.CommitAsync();
            }
            else
            {
                updatedCount = await pendingRequest.ExecuteUpdateAsync(setters =>
                    setters.SetProperty(request => request.Status, newStatus));
            }
        }
        catch (Microsoft.Data.SqlClient.SqlException exception) when (exception.Number == 1205)
        {
            TempData["ErrorMessage"] = "Има едновременна промяна. Опитай отново.";
            return RedirectToAction(nameof(Incoming));
        }

        if (updatedCount == 0)
        {
            TempData["ErrorMessage"] = newStatus == RentalRequestStatus.Accepted
                ? "Заявката вече не чака отговор, не е за твоя обява, датите са заети или срокът за приемане е минал."
                : "Заявката вече не чака отговор или не е за твоя обява.";
        }
        else
        {
            TempData["SuccessMessage"] = newStatus == RentalRequestStatus.Accepted
                ? "Заявката е приета."
                : "Заявката е отказана.";
        }

        return RedirectToAction(nameof(Incoming));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Complete(int id)
    {
        return CloseAcceptedRequestAsync(id, RentalRequestStatus.Completed);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> MarkNoShow(int id)
    {
        return CloseAcceptedRequestAsync(id, RentalRequestStatus.NoShow);
    }

    private async Task<IActionResult> CloseAcceptedRequestAsync(
        int id,
        RentalRequestStatus newStatus)
    {
        var ownerId = userManager.GetUserId(User);

        if (ownerId is null)
        {
            return Forbid();
        }

        var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BulgariaTimeZone);
        var today = DateOnly.FromDateTime(now);
        var currentTime = TimeOnly.FromDateTime(now);

        var acceptedRequest = dbContext.RentalRequests.Where(request =>
            request.Id == id &&
            request.RentalListing.OwnerId == ownerId &&
            request.Status == RentalRequestStatus.Accepted);

        var eligibleRequest = newStatus == RentalRequestStatus.Completed
            ? acceptedRequest.Where(request => request.EndDate < today)
            : acceptedRequest.Where(request =>
                request.PickupTime.HasValue &&
                (request.StartDate < today ||
                 (request.StartDate == today && request.PickupTime.Value < currentTime)));

        var updatedCount = await eligibleRequest.ExecuteUpdateAsync(setters =>
            setters.SetProperty(request => request.Status, newStatus));

        if (updatedCount == 0)
        {
            TempData["ErrorMessage"] =
                "Заявката вече е обработена или действието още не е достъпно.";
        }
        else
        {
            TempData["SuccessMessage"] = newStatus == RentalRequestStatus.Completed
                ? "Наемът е отбелязан като приключил."
                : "Неявяването е отбелязано. Датите са освободени.";
        }

        return RedirectToAction(nameof(Incoming));
    }

    private IActionResult ShowCreateForm(
        RentalListing listing,
        CreateRentalRequestViewModel input)
    {
        ViewData["ListingId"] = listing.Id;
        ViewData["ListingTitle"] = $"{listing.Make} {listing.Model}";

        return View(nameof(Create), input);
    }
}