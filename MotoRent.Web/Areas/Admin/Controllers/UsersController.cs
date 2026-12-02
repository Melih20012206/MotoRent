using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MotoRent.Web.Data;
using MotoRent.Web.Models;

namespace MotoRent.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Administrator")]
[AutoValidateAntiforgeryToken]
public sealed class UsersController : Controller
{
    private readonly ApplicationDbContext dbContext;
    private readonly UserManager<IdentityUser> userManager;

    public UsersController(
        ApplicationDbContext dbContext,
        UserManager<IdentityUser> userManager)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var memberships =
            from membership in dbContext.UserRoles
            join role in dbContext.Roles on membership.RoleId equals role.Id
            select new { membership.UserId, role.NormalizedName };

        var users = await dbContext.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .ThenBy(user => user.Id)
            .Select(user => new AdminUserRowViewModel
            {
                Id = user.Id,
                Email = user.Email,
                UserName = user.UserName,
                IsPublishingBlocked = EF.Property<bool>(
                    user, ApplicationDbContext.PublishingBlockedProperty),
                IsAdministrator = memberships.Any(membership =>
                    membership.UserId == user.Id &&
                    membership.NormalizedName == "ADMINISTRATOR"),
                IsModerator = memberships.Any(membership =>
                    membership.UserId == user.Id &&
                    membership.NormalizedName == "MODERATOR")
            })
            .ToListAsync();

        return View(users);
    }

    [HttpPost]
    public async Task<IActionResult> SetPublishingBlocked(string id, bool? blocked)
    {
        if (string.IsNullOrWhiteSpace(id) || blocked is null)
        {
            return BadRequest();
        }

        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (await userManager.IsInRoleAsync(user, "Administrator"))
        {
            return Forbid();
        }

        var isBlocked = blocked.Value;
        var publishingBlocked = dbContext.Entry(user)
            .Property<bool>(ApplicationDbContext.PublishingBlockedProperty);

        if (publishingBlocked.CurrentValue != isBlocked)
        {
            publishingBlocked.CurrentValue = isBlocked;
            var result = await userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ",
                    result.Errors.Select(error => error.Description));

                return RedirectToAction(nameof(Index));
            }
        }

        TempData["SuccessMessage"] = isBlocked
            ? "Публикуването за профила е блокирано."
            : "Профилът отново може да публикува.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SetModerator(string id, bool? enabled)
    {
        if (string.IsNullOrWhiteSpace(id) || enabled is null)
        {
            return BadRequest();
        }

        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (await userManager.IsInRoleAsync(user, "Administrator"))
        {
            return Forbid();
        }

        var isModerator = await userManager.IsInRoleAsync(user, "Moderator");

        if (enabled.Value != isModerator)
        {
            var result = enabled.Value
                ? await userManager.AddToRoleAsync(user, "Moderator")
                : await userManager.RemoveFromRoleAsync(user, "Moderator");

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ",
                    result.Errors.Select(error => error.Description));

                return RedirectToAction(nameof(Index));
            }
        }

        TempData["SuccessMessage"] = enabled.Value
            ? "Ролята „Модератор“ е добавена."
            : "Ролята „Модератор“ е отнета.";

        return RedirectToAction(nameof(Index));
    }
}