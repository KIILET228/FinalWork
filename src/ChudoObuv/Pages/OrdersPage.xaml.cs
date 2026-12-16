using System.Windows;
using System.Windows.Controls;
using ChudoObuv.Data;
using ChudoObuv.Models;
using ChudoObuv.Services;

namespace ChudoObuv.Pages;

public partial class OrdersPage : UserControl, INavigablePage
{
    private readonly MainWindow _host;
    private readonly AppRepository _repository = new();

    public string PageTitle => "Управление заказами";

    public Visibility EditButtonVisibility =>
        AppSession.IsAdministrator ? Visibility.Visible : Visibility.Collapsed;

    public OrdersPage(MainWindow host)
    {
        _host = host;
        InitializeComponent();
        DataContext = this;
    }

    public void OnNavigatedTo()
    {
        LoadOrders();
    }

    private void LoadOrders()
    {
        try
        {
            var orders = _repository.GetOrders();
            OrdersGrid.ItemsSource = orders;
            OrdersCountText.Text = $"Всего заказов: {orders.Count}. " +
                                   "Менеджер может добавлять, просматривать и удалять заказы; администратор также может редактировать заказы.";
        }
        catch (Exception ex)
        {
            OrdersGrid.ItemsSource = null;
            OrdersCountText.Text = "Не удалось загрузить список заказов.";
            MessageService.ShowError(
                _host,
                "Не удалось загрузить список заказов. Проверьте подключение к базе данных и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
        }
    }

    private void AddOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.CanManageOrders)
        {
            MessageService.ShowWarning(
                _host,
                "Добавление заказов доступно только менеджеру и администратору. Войдите под учётной записью с соответствующей ролью.");
            return;
        }

        _host.Navigate(new OrderDraftPage(_host), "Добавление заказа");
    }

    private void ViewOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: OrderSummary order })
        {
            _host.Navigate(new OrderDetailsPage(_host, order.OrderId), "Состав заказа");
        }
    }

    private void EditOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.IsAdministrator)
        {
            MessageService.ShowWarning(
                _host,
                "Редактирование заказов доступно только администратору. Войдите под учётной записью администратора.");
            return;
        }

        if (sender is Button { DataContext: OrderSummary order })
        {
            _host.Navigate(new EditOrderPage(_host, order.OrderId), "Редактирование заказа");
        }
    }

    private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.CanManageOrders)
        {
            MessageService.ShowWarning(
                _host,
                "Удаление заказов доступно только менеджеру и администратору.");
            return;
        }

        if (sender is not Button { DataContext: OrderSummary order })
        {
            return;
        }

        var confirmed = MessageService.ConfirmWarning(
            _host,
            $"Удалить заказ №{order.OrderId} от {order.OrderDateDisplay} клиента {order.CustomerFullName} на сумму {order.TotalSumDisplay}? " +
            "Все товарные позиции заказа будут удалены, а количество доступных для заказа товаров на складе будет восстановлено. " +
            "Это действие нельзя отменить.");
        if (!confirmed)
        {
            return;
        }

        try
        {
            _repository.DeleteOrder(order.OrderId);
            MessageService.ShowInfo(
                _host,
                $"Заказ №{order.OrderId} удалён. Доступное количество товаров на складе пересчитано.");
            LoadOrders();
        }
        catch (OrderValidationException ex)
        {
            MessageService.ShowError(_host, ex.Message);
            LoadOrders();
        }
        catch (Exception ex)
        {
            MessageService.ShowError(
                _host,
                "Не удалось удалить заказ. Проверьте подключение к базе данных и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
        }
    }
}
