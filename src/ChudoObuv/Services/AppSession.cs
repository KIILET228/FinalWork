using ChudoObuv.Models;

namespace ChudoObuv.Services;

public static class AppSession
{
    public static User? CurrentUser { get; private set; }
    public static OrderDraft Cart { get; private set; } = new();

    public static bool IsAuthorized => CurrentUser != null;
    public static bool IsAdministrator => CurrentUser?.IsAdministrator == true;
    public static bool CanManageOrders => CurrentUser?.CanManageOrders == true;

    public static void SignIn(User user)
    {
        CurrentUser = user;
        Cart = new OrderDraft
        {
            CustomerId = user.UserId,
            OrderDate = DateTime.Today
        };
    }

    public static void SignOut()
    {
        CurrentUser = null;
        Cart = new OrderDraft();
    }
}
