namespace MotoRent.Web.Models;

public sealed class AdminUserRowViewModel
{
    public string Id { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? UserName { get; init; }
    public bool IsAdministrator { get; init; }
    public bool IsModerator { get; init; }
    public bool IsPublishingBlocked { get; init; }
}