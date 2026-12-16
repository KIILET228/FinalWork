using System.Windows;
using System.Windows.Controls;
using ChudoObuv.Data;
using ChudoObuv.Services;

namespace ChudoObuv.Pages;

public partial class OrderDetailsPage : UserControl, INavigablePage
{
    private readonly MainWindow _host;
    private readonly AppRepository _repository = new();
    private readonly int _orderId;

    public string PageTitle => "Состав заказа";

    public OrderDetailsPage(MainWindow host, int orderId)
    {
        _host = host;
        _orderId = orderId;
        InitializeComponent();
    }

    public void OnNavigatedTo()
    {
        LoadDetails();
    }

    private void LoadDetails()
    {
        try
        {
            var details = _repository.GetOrderDetails(_orderId);
            if (details == null)
            {
                ItemsGrid.ItemsSource = null;
                OrderNumberText.Text = $"Заказ №{_orderId}";
                OrderDateText.Text = string.Empty;
                CustomerText.Text = string.Empty;
                TotalText.Text = string.Empty;
                SummaryText.Text = string.Empty;
                EditOrderButton.Visibility = Visibility.Collapsed;
                MessageService.ShowError(
                    _host,
                    $"Заказ №{_orderId} не найден. Возможно, он был удалён другим пользователем. Вернитесь к списку заказов и обновите данные.");
                return;
            }

            OrderNumberText.Text = $"Заказ №{details.OrderId}";
            OrderDateText.Text = $"Дата заказа: {details.OrderDateDisplay}";
            CustomerText.Text = $"ФИО клиента: {details.CustomerFullName}";
            TotalText.Text = details.TotalSumDisplay;
            ItemsGrid.ItemsSource = details.Items;
            SummaryText.Text = $"Итого по заказу: {details.TotalSumDisplay} ({details.Items.Count} поз., {details.TotalQuantity} пар)";
            EditOrderButton.Visibility = AppSession.IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            MessageService.ShowError(
                _host,
                "Не удалось загрузить состав заказа. Проверьте подключение к базе данных и повторите попытку.\n\n" +
                $"Подробности: {ex.Message}");
        }
    }

    private void EditOrderButton_Click(object sender, RoutedEventArgs e)
    {
        if (!AppSession.IsAdministrator)
        {
            MessageService.ShowWarning(_host, "Редактирование заказов доступно только администратору.");
            return;
        }

        _host.Navigate(new EditOrderPage(_host, _orderId), "Редактирование заказа");
    }

    private void BackToOrdersButton_Click(object sender, RoutedEventArgs e)
    {
        _host.GoBack();
    }
}
