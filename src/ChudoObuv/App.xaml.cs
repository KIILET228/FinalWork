using System.Windows;
using System.Windows.Threading;
using ChudoObuv.Services;

namespace ChudoObuv;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += App_DispatcherUnhandledException;

        var mainWindow = new MainWindow();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            MainWindow,
            "Произошла непредвиденная ошибка при работе приложения. Попробуйте повторить действие. " +
            "Если ошибка повторяется, проверьте подключение к базе данных и корректность запуска скрипта database/create_database.sql.\n\n" +
            $"Подробности: {e.Exception.Message}",
            "Ошибка",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
