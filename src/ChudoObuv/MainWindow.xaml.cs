using System.Windows;
using System.Windows.Controls;
using ChudoObuv.Pages;
using ChudoObuv.Services;

namespace ChudoObuv;

public partial class MainWindow : Window
{
    private readonly Stack<(UserControl Page, string Title)> _backStack = new();
    private UserControl? _currentPage;
    private string _currentTitle = "Каталог обуви";

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        Navigate(new CatalogPage(this), "Каталог обуви", clearHistory: true);
    }

    public void Navigate(UserControl page, string title, bool clearHistory = false)
    {
        if (clearHistory)
        {
            _backStack.Clear();
        }
        else if (_currentPage != null)
        {
            _backStack.Push((_currentPage, _currentTitle));
        }

        _currentPage = page;
        _currentTitle = title;
        PageHost.Content = page;
        UpdateHeader();
        if (page is INavigablePage navigable)
        {
            navigable.OnNavigatedTo();
        }
    }

    public void GoBack()
    {
        if (_backStack.Count == 0)
        {
            return;
        }

        var previous = _backStack.Pop();
        _currentPage = previous.Page;
        _currentTitle = previous.Title;
        PageHost.Content = _currentPage;
        UpdateHeader();
        if (_currentPage is INavigablePage navigable)
        {
            navigable.OnNavigatedTo();
        }
    }

    public void GoBackTo(UserControl targetPage)
    {
        var guard = 0;
        while (!ReferenceEquals(_currentPage, targetPage) && _backStack.Count > 0 && guard++ < 100)
        {
            var previous = _backStack.Pop();
            _currentPage = previous.Page;
            _currentTitle = previous.Title;
        }

        if (_currentPage == null)
        {
            return;
        }

        PageHost.Content = _currentPage;
        UpdateHeader();
        if (_currentPage is INavigablePage navigable)
        {
            navigable.OnNavigatedTo();
        }
    }

    public void UpdateHeader()
    {
        PageTitleText.Text = _currentTitle;
        Title = $"Чудо Обувь — {_currentTitle}";
        BackButton.Visibility = _backStack.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateUserPanel();
    }

    public void UpdateUserPanel()
    {
        var user = AppSession.CurrentUser;
        if (user != null)
        {
            UserInfoPanel.Visibility = Visibility.Visible;
            UserFullNameText.Text = user.FullName;
            UserRoleText.Text = user.RoleName;
            LoginButton.Visibility = Visibility.Collapsed;
            LogoutButton.Visibility = Visibility.Visible;
            OrdersButton.Visibility = user.CanManageOrders ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            UserInfoPanel.Visibility = Visibility.Collapsed;
            LoginButton.Visibility = Visibility.Visible;
            LogoutButton.Visibility = Visibility.Collapsed;
            OrdersButton.Visibility = Visibility.Collapsed;
        }
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPage is IBackAwarePage backAware && !backAware.ConfirmLeave())
        {
            return;
        }

        GoBack();
    }

    private void OrdersButton_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.CanManageOrders)
        {
            return;
        }

        if (_currentPage is OrdersPage)
        {
            return;
        }

        Navigate(new OrdersPage(this), "Управление заказами");
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPage is LoginPage)
        {
            return;
        }

        Navigate(new LoginPage(this), "Вход в систему");
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        if (AppSession.CurrentUser == null)
        {
            return;
        }

        var confirmed = MessageService.ConfirmWarning(
            this,
            "Вы действительно хотите выйти из учётной записи? Неподтверждённый заказ будет отменён, а несохранённые данные будут потеряны.");
        if (!confirmed)
        {
            return;
        }

        AppSession.SignOut();
        Navigate(new CatalogPage(this), "Каталог обуви", clearHistory: true);
    }
}
