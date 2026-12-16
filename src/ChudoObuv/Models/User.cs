namespace ChudoObuv.Models;

public class User
{
    public int UserId { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string Login { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;

    public string FullName => string.Join(" ", new[] { LastName, FirstName, MiddleName }
        .Where(part => !string.IsNullOrWhiteSpace(part)));

    public bool IsAdministrator => string.Equals(RoleName, RoleNames.Administrator, StringComparison.OrdinalIgnoreCase);
    public bool IsManager => string.Equals(RoleName, RoleNames.Manager, StringComparison.OrdinalIgnoreCase);
    public bool CanManageOrders => IsAdministrator || IsManager;
}
