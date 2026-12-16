using System.Windows;

namespace ChudoObuv.Services;

public static class MessageService
{
    private const string InfoCaption = "Информация";
    private const string WarningCaption = "Предупреждение";
    private const string ErrorCaption = "Ошибка";
    private const string ConfirmCaption = "Подтверждение";

    public static void ShowInfo(Window? owner, string message) =>
        Show(owner, message, InfoCaption, MessageBoxButton.OK, MessageBoxImage.Information);

    public static void ShowWarning(Window? owner, string message) =>
        Show(owner, message, WarningCaption, MessageBoxButton.OK, MessageBoxImage.Warning);

    public static void ShowError(Window? owner, string message) =>
        Show(owner, message, ErrorCaption, MessageBoxButton.OK, MessageBoxImage.Error);

    public static bool ConfirmWarning(Window? owner, string message) =>
        Show(owner, message, ConfirmCaption, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

    public static bool ConfirmQuestion(Window? owner, string message) =>
        Show(owner, message, ConfirmCaption, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    private static MessageBoxResult Show(Window? owner, string message, string caption,
        MessageBoxButton buttons, MessageBoxImage image)
    {
        if (owner != null && owner.IsVisible)
        {
            return MessageBox.Show(owner, message, caption, buttons, image);
        }

        return MessageBox.Show(message, caption, buttons, image);
    }
}
