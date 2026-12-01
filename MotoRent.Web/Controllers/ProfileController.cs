using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MotoRent.Web.Data;
using MotoRent.Web.Models;

namespace MotoRent.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ProfileController : Controller
{
    private readonly ApplicationDbContext dbContext;
    private readonly UserManager<IdentityUser> userManager;
    private readonly SignInManager<IdentityUser> signInManager;

    public ProfileController(
        ApplicationDbContext dbContext,
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
        this.signInManager = signInManager;
    }

    [HttpGet]
    public async Task<IActionResult> Contact()
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null)
        {
            return Forbid();
        }

        SetProfileViewData(user);

        var profile = dbContext.Entry(user);

        return View(new EditContactPhoneViewModel
        {
            FirstName = profile.Property<string?>(ApplicationDbContext.FirstNameProperty)
                .CurrentValue,
            LastName = profile.Property<string?>(ApplicationDbContext.LastNameProperty)
                .CurrentValue,
            PhoneNumber = await userManager.GetPhoneNumberAsync(user)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(EditContactPhoneViewModel input)
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null)
        {
            return Forbid();
        }

        SetProfileViewData(user);

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var profile = dbContext.Entry(user);

        profile.Property<string?>(ApplicationDbContext.FirstNameProperty).CurrentValue =
            string.IsNullOrWhiteSpace(input.FirstName) ? null : input.FirstName.Trim();

        profile.Property<string?>(ApplicationDbContext.LastNameProperty).CurrentValue =
            string.IsNullOrWhiteSpace(input.LastName) ? null : input.LastName.Trim();

        var phoneNumber = string.IsNullOrWhiteSpace(input.PhoneNumber)
            ? null
            : input.PhoneNumber.Trim();

        var currentPhoneNumber = await userManager.GetPhoneNumberAsync(user);
        var phoneChanged = !string.Equals(
            currentPhoneNumber, phoneNumber, StringComparison.Ordinal);

        var result = phoneChanged
            ? await userManager.SetPhoneNumberAsync(user, phoneNumber)
            : await userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                "Промените не бяха записани. Опитай отново.");

            return View(input);
        }

        if (phoneChanged)
        {
            await signInManager.RefreshSignInAsync(user);
        }

        TempData["SuccessMessage"] = "Промените в профила са запазени.";
        return RedirectToAction(nameof(Contact));
    }

    private void SetProfileViewData(IdentityUser user)
    {
        ViewData["Email"] = user.Email;

        var dateOfBirth = dbContext.Entry(user)
            .Property<DateOnly?>(ApplicationDbContext.DateOfBirthProperty)
            .CurrentValue;

        ViewData["DateOfBirth"] = dateOfBirth?.ToString("dd.MM.yyyy");
    }
}