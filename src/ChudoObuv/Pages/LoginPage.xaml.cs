using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ChudoObuv.Data;
using ChudoObuv.Services;

namespace ChudoObuv.Pages;

public partial class LoginPage : UserControl, INavigablePage
{
    private readonly MainWindow _host;
    private readonly AppRepository _repository = new();
    private readonly int? _returnProductId;

    public string PageTitle => "Вход в систему";

    public LoginPage(MainWindow host, int? returnProductId = null)
    {
        _host = host;
        _returnProductId = returnProductId;
        InitializeComponent();
    }

    public void OnNavigatedTo()
    {
        LoginTextBox.Focus();
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        TryLogin();
    }

    private void LoginTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            TryLogin();
        }
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        _host.GoBack();
    }

    private void TryLogin()
    {
        var login = LoginTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(login))
        {
            MessageService.ShowError(
                _host,
                "Поле «Логин» не заполнено. Введите логин пользователя, указанный в списке пользователей системы, и повторите попытку.");
            LoginTextBox.Focus();
            return;
        }

        try
        {
            var user = _repository.FindUserByLogin(login);
            if (user == null)
            {
                MessageService.ShowError(
                    _host,
                    $"Пользователь с логином «{login}» не найден. Проверьте правильность написания логина и повторите попытку. " +
                    "Пароль не требуется: вход выполняется только по логину из списка пользователей системы.");
                LoginTextBox.Focus();
                LoginTextBox.SelectAll();
                return;
            }

            AppSession.SignIn(user);
            MessageService.ShowInfo(
                _host,
                $"Вход выполнен. Добро пожаловать, {user.FullName}! Ваша роль: {user.RoleName}.");

            if (_returnProductId.HasValue)
            {
                _host.Navigate(new CatalogPage(_host), "Каталог обуви", clearHistory: true);
                _host.Navigate(new ProductDetailsPage(_host, _returnProductId.Value), "Просмотр товара");
            }
            else
            {
                _host.Navigate(new CatalogPage(_host), "Каталог обуви", clearHistory: true);
            }
        }
        catch (Exception ex)
        {
            MessageService.ShowError(
                _host,
                "Не удалось выполнить вход: нет связи с базой данных. Проверьте строку подключения в appsettings.json и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
        }
    }
}
