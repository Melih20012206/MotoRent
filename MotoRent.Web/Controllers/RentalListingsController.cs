using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using MotoRent.Web.Data;
using MotoRent.Web.Models;
using MotoRent.Web.Services;

namespace MotoRent.Web.Controllers;

[Authorize]
public class RentalListingsController : Controller
{
    private const int MinimumPublisherAge = 18;
    private const int MaxImageBytes = 5 * 1024 * 1024;

    private const string PublishingBlockedMessage =
        "Публикуването на нови обяви за профила ти е блокирано.";

    private static readonly TimeZoneInfo BulgariaTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");

    private readonly ApplicationDbContext dbContext;
    private readonly UserManager<IdentityUser> userManager;
    private readonly RentalAvailabilityService availabilityService;

    public RentalListingsController(
        ApplicationDbContext dbContext,
        UserManager<IdentityUser> userManager,
        RentalAvailabilityService availabilityService)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
        this.availabilityService = availabilityService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(
        string? search,
        string? sort,
        MotorcycleCategory? category,
        int page = 1)
    {
        const int pageSize = 9;

        var query = dbContext.RentalListings.AsNoTracking();
        var term = search?.Trim();

        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(listing =>
                listing.Make.Contains(term) ||
                listing.Model.Contains(term) ||
                (listing.Make + " " + listing.Model).Contains(term) ||
                listing.City.Contains(term));
        }

        if (category is MotorcycleCategory selectedCategory &&
            Enum.IsDefined(selectedCategory))
        {
            query = query.Where(listing => listing.Category == selectedCategory);
            ViewData["Category"] = selectedCategory;
        }

        var selectedSort = sort switch
        {
            "price-asc" => "price-asc",
            "price-desc" => "price-desc",
            _ => "newest"
        };

        var orderedQuery = selectedSort switch
        {
            "price-asc" => query
                .OrderBy(listing => listing.DailyPrice)
                .ThenByDescending(listing => listing.Id),
            "price-desc" => query
                .OrderByDescending(listing => listing.DailyPrice)
                .ThenByDescending(listing => listing.Id),
            _ => query.OrderByDescending(listing => listing.Id)
        };

        var totalListings = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalListings / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        ViewData["Search"] = term;
        ViewData["Sort"] = selectedSort;
        ViewData["Page"] = page;
        ViewData["TotalPages"] = totalPages;

        var listings = await orderedQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(listing => new RentalListingCardViewModel
            {
                Id = listing.Id,
                Make = listing.Make,
                Model = listing.Model,
                City = listing.City,
                DailyPrice = listing.DailyPrice,
                CoverImageId = dbContext.RentalListingImages
                    .Where(image => image.RentalListingId == listing.Id)
                    .OrderByDescending(image => (int?)image.Id == listing.CoverImageId)
                    .ThenBy(image => image.Id)
                    .Select(image => (int?)image.Id)
                    .FirstOrDefault()
            })
            .ToListAsync();

        return View(listings);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var listing = await dbContext.RentalListings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id);

        if (listing is null)
        {
            return NotFound();
        }

        const int numberOfDays = 30;

        var today = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BulgariaTimeZone));
        var lastDay = today.AddDays(numberOfDays - 1);

        var bookings = await dbContext.RentalRequests
            .Where(request =>
                request.RentalListingId == id &&
                request.Status == RentalRequestStatus.Accepted &&
                request.StartDate <= lastDay &&
                request.EndDate >= today)
            .Select(request => new { request.StartDate, request.EndDate })
            .ToListAsync();

        var availability = availabilityService.GetAvailability(
            today,
            numberOfDays,
            bookings.Select(booking => (booking.StartDate, booking.EndDate)).ToArray());

        var userId = userManager.GetUserId(User);

        ViewData["CanModeratePhotos"] = userId is not null &&
            await CanModeratePhotosAsync(userId);

        ViewData["IsFavorite"] = userId is not null &&
            await dbContext.FavoriteListings.AnyAsync(favorite =>
                favorite.UserId == userId && favorite.RentalListingId == id);

        var imageIds = await dbContext.RentalListingImages
            .Where(image => image.RentalListingId == id)
            .OrderByDescending(image => (int?)image.Id == listing.CoverImageId)
            .ThenBy(image => image.Id)
            .Select(image => image.Id)
            .ToListAsync();

        return View(new RentalListingDetailsViewModel
        {
            Listing = listing,
            Availability = availability,
            ImageIds = imageIds
        });
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Image(int id)
    {
        var image = await dbContext.RentalListingImages
            .Where(item => item.Id == id)
            .Select(item => new { item.Content, item.ContentType })
            .SingleOrDefaultAsync();

        if (image is null)
        {
            return NotFound();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(image.Content, image.ContentType);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxImageBytes + 64 * 1024)]
    public async Task<IActionResult> AddImage(int id, IFormFile? photo)
    {
        var ownerId = userManager.GetUserId(User);

        if (ownerId is null)
        {
            return Forbid();
        }

        var ownsListing = await dbContext.RentalListings
            .AnyAsync(listing => listing.Id == id && listing.OwnerId == ownerId);

        if (!ownsListing)
        {
            return NotFound();
        }

        if (photo is null || photo.Length == 0 || photo.Length > MaxImageBytes)
        {
            TempData["ErrorMessage"] = "Избери снимка с размер до 5 MB.";
            return RedirectToAction(nameof(Details), new { id });
        }

        using var stream = new MemoryStream();
        await photo.CopyToAsync(stream, HttpContext.RequestAborted);

        var content = stream.ToArray();
        var contentType = GetImageContentType(content);

        if (contentType is null)
        {
            TempData["ErrorMessage"] = "Можеш да качваш само JPG или PNG снимки.";
            return RedirectToAction(nameof(Details), new { id });
        }

        dbContext.RentalListingImages.Add(new RentalListingImage
        {
            RentalListingId = id,
            ContentType = contentType,
            Content = content
        });

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 547 })
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Снимката е добавена.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCoverImage(int id, int imageId)
    {
        var userId = userManager.GetUserId(User);

        if (userId is null)
        {
            return Forbid();
        }

        var canModeratePhotos = await CanModeratePhotosAsync(userId);

        var updatedCount = await dbContext.RentalListings
            .Where(listing =>
                listing.Id == id &&
                (listing.OwnerId == userId || canModeratePhotos) &&
                dbContext.RentalListingImages.Any(image =>
                    image.Id == imageId && image.RentalListingId == listing.Id))
            .ExecuteUpdateAsync(update =>
                update.SetProperty(listing => listing.CoverImageId, (int?)imageId));

        if (updatedCount == 0)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Снимката е зададена като корица.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveImage(int id, int imageId)
    {
        var userId = userManager.GetUserId(User);

        if (userId is null)
        {
            return Forbid();
        }

        var canModeratePhotos = await CanModeratePhotosAsync(userId);

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var deletedCount = await dbContext.RentalListingImages
            .Where(image =>
                image.Id == imageId &&
                image.RentalListingId == id &&
                (image.RentalListing.OwnerId == userId || canModeratePhotos))
            .ExecuteDeleteAsync();

        if (deletedCount == 0)
        {
            return NotFound();
        }

        await dbContext.RentalListings
            .Where(listing => listing.Id == id && listing.CoverImageId == imageId)
            .ExecuteUpdateAsync(update =>
                update.SetProperty(listing => listing.CoverImageId, (int?)null));

        await transaction.CommitAsync();

        TempData["SuccessMessage"] = "Снимката е премахната.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Mine()
    {
        var ownerId = userManager.GetUserId(User);

        if (ownerId is null)
        {
            return Forbid();
        }

        var listings = await dbContext.RentalListings
            .AsNoTracking()
            .Where(listing => listing.OwnerId == ownerId)
            .OrderByDescending(listing => listing.Id)
            .ToListAsync();

        return View(listings);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> SearchSuggestions(
    string? term,
    CancellationToken cancellationToken)
    {
        var prefix = term?.Trim();

        if (string.IsNullOrEmpty(prefix) || prefix.Length > 80)
        {
            return Json(Array.Empty<string>());
        }

        var listings = dbContext.RentalListings.AsNoTracking();

        var motorcycles = listings
            .Where(listing =>
                listing.Make.StartsWith(prefix) ||
                listing.Model.StartsWith(prefix) ||
                (listing.Make + " " + listing.Model).StartsWith(prefix))
            .Select(listing => listing.Make + " " + listing.Model);

        var cities = listings
            .Where(listing => listing.City.StartsWith(prefix))
            .Select(listing => listing.City);

        var suggestions = await motorcycles
            .Union(cities)
            .OrderBy(suggestion => suggestion)
            .Take(12)
            .ToListAsync(cancellationToken);

        return Json(suggestions);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ownerId = userManager.GetUserId(User);

        if (ownerId is null)
        {
            return Forbid();
        }

        var listing = await dbContext.RentalListings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id && item.OwnerId == ownerId);

        if (listing is null)
        {
            return NotFound();
        }

        ViewData["ListingId"] = listing.Id;

        return View(new CreateRentalListingViewModel
        {
            Make = listing.Make,
            Model = listing.Model,
            Category = listing.Category,
            City = listing.City,
            DailyPrice = listing.DailyPrice,
            Description = listing.Description,
            Year = listing.Year,
            RequiredLicenseCategory = listing.RequiredLicenseCategory,
            EngineDisplacementCc = listing.EngineDisplacementCc,
            PowerHp = listing.PowerHp
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Category,Make,Model,City,DailyPrice,Description," +
              "Year,RequiredLicenseCategory,EngineDisplacementCc,PowerHp")]
        CreateRentalListingViewModel input)
    {
        var ownerId = userManager.GetUserId(User);

        if (ownerId is null)
        {
            return Forbid();
        }

        var listing = await dbContext.RentalListings
            .SingleOrDefaultAsync(item => item.Id == id && item.OwnerId == ownerId);

        if (listing is null)
        {
            return NotFound();
        }

        if (input.DailyPrice is decimal price && decimal.Round(price, 2) != price)
        {
            ModelState.AddModelError(
                nameof(input.DailyPrice),
                "Въведи цена с най-много два знака след десетичния разделител.");
        }

        if (!ModelState.IsValid || input.DailyPrice is not decimal dailyPrice)
        {
            ViewData["ListingId"] = id;
            return View(input);
        }

        listing.Make = input.Make.Trim();
        listing.Model = input.Model.Trim();
        listing.City = input.City.Trim();
        listing.DailyPrice = dailyPrice;
        listing.Description = input.Description.Trim();
        listing.Category = input.Category;
        listing.Year = input.Year;
        listing.RequiredLicenseCategory = input.RequiredLicenseCategory;
        listing.EngineDisplacementCc = input.EngineDisplacementCc;
        listing.PowerHp = input.PowerHp;

        await dbContext.SaveChangesAsync();

        TempData["SuccessMessage"] = "Промените по обявата са запазени.";
        return RedirectToAction(nameof(Mine));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var ownerId = userManager.GetUserId(User);

        if (ownerId is null)
        {
            return Forbid();
        }

        var listing = await dbContext.RentalListings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id && item.OwnerId == ownerId);

        if (listing is null)
        {
            return NotFound();
        }

        return View(listing);
    }

    [HttpPost]
    [ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var ownerId = userManager.GetUserId(User);

        if (ownerId is null)
        {
            return Forbid();
        }

        var ownedListing = dbContext.RentalListings
            .Where(listing => listing.Id == id && listing.OwnerId == ownerId);

        var deletedCount = await ownedListing
            .Where(listing => !dbContext.RentalRequests
                .Any(request => request.RentalListingId == listing.Id))
            .ExecuteDeleteAsync();

        if (deletedCount == 0)
        {
            if (!await ownedListing.AnyAsync())
            {
                return NotFound();
            }

            TempData["ErrorMessage"] =
                "Обявата има заявки за наем и не може да бъде изтрита.";

            return RedirectToAction(nameof(Mine));
        }

        TempData["SuccessMessage"] = "Обявата е изтрита успешно.";
        return RedirectToAction(nameof(Mine));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var owner = await userManager.GetUserAsync(User);

        if (owner is null)
        {
            return Forbid();
        }

        var ownerEntry = dbContext.Entry(owner);

        if (ownerEntry.Property<bool>(ApplicationDbContext.PublishingBlockedProperty)
            .CurrentValue)
        {
            TempData["ErrorMessage"] = PublishingBlockedMessage;
            return RedirectToAction(nameof(Index));
        }

        ViewData["NeedsDateOfBirth"] = ownerEntry
            .Property<DateOnly?>(ApplicationDbContext.DateOfBirthProperty)
            .CurrentValue is null;

        return View(new CreateRentalListingViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateRentalListingViewModel input)
    {
        var owner = await userManager.GetUserAsync(User);

        if (owner is null)
        {
            return Forbid();
        }

        var ownerEntry = dbContext.Entry(owner);

        if (ownerEntry.Property<bool>(ApplicationDbContext.PublishingBlockedProperty)
            .CurrentValue)
        {
            TempData["ErrorMessage"] = PublishingBlockedMessage;
            return RedirectToAction(nameof(Index));
        }

        var storedDate = ownerEntry
            .Property<DateOnly?>(ApplicationDbContext.DateOfBirthProperty);
        var needsDateOfBirth = storedDate.CurrentValue is null;
        ViewData["NeedsDateOfBirth"] = needsDateOfBirth;

        if (!needsDateOfBirth)
        {
            ModelState.Remove(nameof(input.DateOfBirth));
        }

        var dateOfBirth = storedDate.CurrentValue ?? input.DateOfBirth;
        var today = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BulgariaTimeZone));

        if (dateOfBirth is null)
        {
            if (ModelState.GetFieldValidationState(nameof(input.DateOfBirth)) !=
                ModelValidationState.Invalid)
            {
                ModelState.AddModelError(
                    nameof(input.DateOfBirth),
                    "Въведи дата на раждане.");
            }
        }
        else if (dateOfBirth.Value > today.AddYears(-MinimumPublisherAge))
        {
            var errorKey = needsDateOfBirth ? nameof(input.DateOfBirth) : string.Empty;
            var message = dateOfBirth.Value > today
                ? "Датата на раждане не може да е в бъдещето."
                : "За да публикуваш обява, трябва да имаш навършени 18 години.";

            ModelState.AddModelError(errorKey, message);
        }

        if (input.DailyPrice is decimal price && decimal.Round(price, 2) != price)
        {
            ModelState.AddModelError(
                nameof(input.DailyPrice),
                "Въведи цена с най-много два знака след десетичния разделител.");
        }

        if (!ModelState.IsValid || input.DailyPrice is not decimal dailyPrice)
        {
            return View(input);
        }

        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(IsolationLevel.RepeatableRead);

        var canPublish = await dbContext.Users.AnyAsync(user =>
            user.Id == owner.Id &&
            !EF.Property<bool>(user, ApplicationDbContext.PublishingBlockedProperty));

        if (!canPublish)
        {
            TempData["ErrorMessage"] = PublishingBlockedMessage;
            return RedirectToAction(nameof(Index));
        }

        if (needsDateOfBirth)
        {
            storedDate.CurrentValue = dateOfBirth;
        }

        var listing = new RentalListing
        {
            OwnerId = owner.Id,
            Make = input.Make.Trim(),
            Model = input.Model.Trim(),
            City = input.City.Trim(),
            DailyPrice = dailyPrice,
            Description = input.Description.Trim(),
            Category = input.Category,
            Year = input.Year,
            RequiredLicenseCategory = input.RequiredLicenseCategory,
            EngineDisplacementCc = input.EngineDisplacementCc,
            PowerHp = input.PowerHp
        };

        dbContext.RentalListings.Add(listing);

        try
        {
            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateConcurrencyException) when (needsDateOfBirth)
        {
            ModelState.AddModelError(
                string.Empty,
                "Профилът ти беше обновен междувременно. Опитай да публикуваш отново.");

            return View(input);
        }

        TempData["SuccessMessage"] = "Обявата е публикувана успешно.";
        return RedirectToAction(nameof(Create));
    }

    private Task<bool> CanModeratePhotosAsync(string userId)
    {
        return (
            from membership in dbContext.UserRoles
            join role in dbContext.Roles on membership.RoleId equals role.Id
            where membership.UserId == userId &&
                  (role.NormalizedName == "MODERATOR" ||
                   role.NormalizedName == "ADMINISTRATOR")
            select membership.UserId
        ).AnyAsync();
    }

    private static string? GetImageContentType(byte[] content)
    {
        ReadOnlySpan<byte> header = content;
        ReadOnlySpan<byte> pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        ReadOnlySpan<byte> jpegSignature = [0xFF, 0xD8, 0xFF];

        if (header.StartsWith(pngSignature))
        {
            return "image/png";
        }

        if (header.StartsWith(jpegSignature))
        {
            return "image/jpeg";
        }

        return null;
    }
}